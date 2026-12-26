using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using VerifyTests;

namespace SnapshotTests;

public static partial class ModuleInitializer
{
    [GeneratedRegex(@"(\[global::System\.CodeDom\.Compiler\.GeneratedCodeAttribute\(""Vogen"", "")[^""]+(""\)\])")]
    private static partial Regex GeneratedCodeVersionRegex();

    [ModuleInitializer]
    public static void Init()
    {
        VerifySourceGenerators.Initialize();

        VerifierSettings.AddScrubber(s =>
        {
            var scrubbed = GeneratedCodeVersionRegex().Replace(s.ToString(), "${1}1.0.0.0${2}");
            s.Clear();
            s.Append(scrubbed);
        });
    }
}