using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using VerifyTests;

namespace SnapshotTests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        VerifySourceGenerators.Initialize();

        var vogenAttribute = new Regex(
            @"\[global::System\.CodeDom\.Compiler\.GeneratedCodeAttribute\(""Vogen"", ""[0-9]+(?:\.[0-9]+){3}""\)\]");

        VerifierSettings.AddScrubber(s =>
        {
            // Keep the extra indentation used by existing snapshots.
            var scrubbed = vogenAttribute.Replace(s.ToString(),
                "    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Vogen\", \"1.0.0.0\")]");
            s.Clear().Append(scrubbed);
        });
    }
}