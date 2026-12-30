using System.Threading.Tasks;
using Shared;
using Vogen;

namespace SnapshotTests.NewtonsoftJsonGeneration;

public class NewtonsoftJsonGenerationTests
{
    [Fact]
    public async Task Generates_from_a_marker()
    {
        var source = """
                     using System;
                     using Vogen;
                     
                     [assembly: VogenDefaults(conversions: Conversions.None)]

                     namespace N;
                     
                     [ValueObject<string>]
                     public partial struct Name;

                     [ValueObject<int>]
                     public partial struct Age;
                     
                     [NewtonsoftJsonConverter<Name>]
                     [NewtonsoftJsonConverter<Age>]
                     public partial class MyMarkers;
                     """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .IgnoreInitialCompilationErrors()
            .RunOn(TargetFramework.Net8_0);
    }

    [Fact]
    public async Task Generates_from_a_marker_with_internal_accessibility()
    {
        var source = """
                     using System;
                     using Vogen;
                     
                     [assembly: VogenDefaults(conversions: Conversions.None)]

                     namespace N;
                     
                     [ValueObject<string>]
                     public partial class Name;

                     [ValueObject<Guid>]
                     public partial struct CustomerId;
                     
                     [NewtonsoftJsonConverter<Name>]
                     [NewtonsoftJsonConverter<CustomerId>]
                     internal partial class InternalMarkers;
                     """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .IgnoreInitialCompilationErrors()
            .RunOn(TargetFramework.Net8_0);
    }
}
