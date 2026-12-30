using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Vogen.Generators;

// ReSharper disable NullableWarningSuppressionIsUsed
// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
// ReSharper disable RedundantSuppressNullableWarningExpression

namespace Vogen;

[Generator]
public class ValueObjectGenerator : IIncrementalGenerator
{
    
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<VogenKnownSymbols> knownSymbols = context.CompilationProvider
            .Select((compilation, _) => new VogenKnownSymbols(compilation));
        
        Found found = GetTargets(context.SyntaxProvider);
        
        IncrementalValueProvider<ImmutableArray<VoTarget>> collectedVos = found.Vos.Collect();
            
        var targetsAndConfig = collectedVos.Combine(found.GlobalConfig.Collect());
            
        var targetsConfigAndMarkers = targetsAndConfig.Combine(found.ConverterMarkerClasses.Collect());

        var compilationAndValues = context.CompilationProvider.Combine(targetsConfigAndMarkers);
        
        var everything = compilationAndValues.Combine(knownSymbols);

        IncrementalValueProvider<string?> rootNamespace = context.AnalyzerConfigOptionsProvider
            .Select(static (options, _) =>
            {
                options.GlobalOptions.TryGetValue("build_property.RootNamespace", out var ns);
                return ns;
            });

        var everythingWithNs = everything.Combine(rootNamespace);
            
        context.RegisterSourceOutput(everythingWithNs,
            static (spc, source) =>
            {
                var everything = source.Left;
                string? rootNs = source.Right;

                var left = everything.Left;
        
                // todo: break apart building the work items, as that only needs global config,
                // which will make the following less horrific!
                Compilation compilation = left.Left;
                var targets = left.Right.Left.Left;
                var globalConfig = left.Right.Left.Right;
                var ks = everything.Right;
                ImmutableArray<MarkerDiscovery?> markerClasses = left.Right.Right;
                
                Execute(
                    compilation,
                    ks,
                    targets,
                    globalConfig,
                    markerClasses,
                    spc,
                    rootNs);
            });
    }

    private static Found GetTargets(SyntaxValueProvider syntaxProvider)
    {
        IncrementalValuesProvider<VoTarget> targets = syntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => VoFilter.IsDeclaringATypeAndHasAtLeastOneAttribute(node),
                transform: static (ctx, _) => VoFilter.TryGetTarget(ctx))
            .Where(static m => m is not null)!;

        IncrementalValuesProvider<VogenConfigurationBuildResult> globalConfig = syntaxProvider.ForAttributeWithMetadataName(
                "Vogen.VogenDefaultsAttribute",
                predicate: (node, _) => node is CompilationUnitSyntax,
                transform: (ctx, _) => ManageAttributes.GetDefaultConfigFromGlobalAttribute(ctx))
            .Where(static m => m is not null)!;

        IncrementalValuesProvider<MarkerDiscovery?> markerClasses = syntaxProvider.CreateSyntaxProvider(
                predicate: (node, _) => VoFilter.IsDeclaringATypeAndHasAtLeastOneAttribute(node),
                transform: (ctx, _) => ConversionMarkers.TryDiscoverMarkerClassFromAttribute(ctx))
            .Where(static m => m is not null)!;

        return new Found(targets, globalConfig, markerClasses);
    }

    record struct Found(
        IncrementalValuesProvider<VoTarget> Vos,
        IncrementalValuesProvider<VogenConfigurationBuildResult> GlobalConfig,
        IncrementalValuesProvider<MarkerDiscovery?> ConverterMarkerClasses);
    
    private static void Execute(
        Compilation compilation,
        VogenKnownSymbols vogenKnownSymbols,
        ImmutableArray<VoTarget> targets,
        ImmutableArray<VogenConfigurationBuildResult> globalConfigBuildResult,
        ImmutableArray<MarkerDiscovery?> markerDiscoveries,
        SourceProductionContext spc,
        string? rootNamespace)
    {
        var csharpCompilation = compilation as CSharpCompilation;
        if (csharpCompilation is null)
        {
            return;
        }

        using var internalDiags = InternalDiagnostics.TryCreateIfSpecialClassIsPresent(compilation, spc, vogenKnownSymbols);
        internalDiags.IncrementGeneratedCount();

        internalDiags.RecordTargets(targets);

        var conversionMarkerErrors = markerDiscoveries.SelectMany(x => x?.Diagnostics ?? Enumerable.Empty<Diagnostic>());
        
        foreach (var diagnostic in conversionMarkerErrors)
        {
            spc.ReportDiagnostic(diagnostic);
        }

        var markerClasses = new MarkersCollection(markerDiscoveries);
        
        // if there are some, get the default global config
        VogenConfigurationBuildResult buildResult = globalConfigBuildResult.IsDefaultOrEmpty
            ? VogenConfigurationBuildResult.Null
            : globalConfigBuildResult.ElementAt(0);

        foreach (var diagnostic in buildResult.Diagnostics)
        {
            spc.ReportDiagnostic(diagnostic);
        }
            
        VogenConfiguration? globalConfig = buildResult.ResultingConfiguration;
            
        internalDiags.RecordGlobalConfig(globalConfig);

        // get all the ValueObject types found.
        List<VoWorkItem> workItems = GetWorkItems(targets, spc, globalConfig, csharpCompilation.LanguageVersion, vogenKnownSymbols, compilation).ToList();
            
        GenerateCodeForOpenApiSchemaCustomization.WriteIfNeeded(globalConfig, spc, workItems, vogenKnownSymbols, markerClasses, compilation, rootNamespace);

        GenerateCodeForEfCoreMarkers.Generate(spc, compilation, markerClasses);
        
        // the user can specify to create the MessagePack generated code as an attribute
        // or as a marker in another project.
        GenerateCodeForMessagePack.GenerateForApplicableValueObjects(spc, compilation, workItems);
        GenerateCodeForMessagePack.GenerateForMarkerClasses(spc, markerClasses);
        
        GenerateCodeForBsonSerializers.GenerateForApplicableValueObjects(spc, compilation, workItems, globalConfig?.Customizations, rootNamespace);
        GenerateCodeForBsonSerializers.GenerateForMarkerClasses(spc, markerClasses);

        GenerateCodeForNewtonsoftJsonConverters.GenerateForMarkerClasses(spc, compilation, markerClasses);
        
        GenerateCodeForOrleansSerializers.WriteIfNeeded(spc, workItems);

        if (workItems.Count > 0)
        {
            var mergedConfig = CombineConfigurations.CombineAndResolveAnyGlobalConfig(globalConfig);

            internalDiags.RecordResolvedGlobalConfig(mergedConfig);
                
            GenerateCodeForStaticAbstracts.WriteInterfacesAndMethodsIfNeeded(mergedConfig, spc, compilation);

            GenerateCodeForSystemTextJsonConverterFactories.WriteIfNeeded(mergedConfig, workItems, spc, compilation, vogenKnownSymbols, rootNamespace);

            foreach (var eachWorkItem in workItems)
            {
                var parameters = new GenerationParameters(eachWorkItem, spc, vogenKnownSymbols, compilation);
                WriteWorkItems.WriteVo(parameters);
            }
        }
    }
        
    private static IEnumerable<VoWorkItem> GetWorkItems(ImmutableArray<VoTarget> targets,
        SourceProductionContext context,
        VogenConfiguration? globalConfig,
        LanguageVersion languageVersion,
        VogenKnownSymbols vogenKnownSymbols,
        Compilation compilation)
    {
        if (targets.IsDefaultOrEmpty)
        {
            yield break;
        }

        foreach (var eachTarget in targets)
        {
            if (eachTarget is null)
            {
                continue;
            }
                
            var ret = BuildWorkItems.TryBuild(eachTarget, context, globalConfig, languageVersion, vogenKnownSymbols, compilation);
                
            if (ret is not null)
            {
                yield return ret;
            }
        }
    }
}