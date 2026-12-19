using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;

/// <summary>
/// Builds the Web demo from its saved profile. BuildWindows is available for desktop checks.
/// </summary>
public static class BuildCodecraftPlayer
{
    public static object Build()
    {
        const string path = "Assets/Settings/Build Profiles/Web - Desktop - Development.asset";
        var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
        if (!profile)
            throw new FileNotFoundException("Missing Web build profile", path);

        return Summary(BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
        {
            buildProfile = profile,
            locationPathName = "Builds/Web"
        }));
    }

    public static object BuildWindows()
    {
        Directory.CreateDirectory("Builds/NativeBlocks");
        return Summary(BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/CodeCraft/Demos/CubeDemo.unity" },
            locationPathName = "Builds/NativeBlocks/CodeCraftBlocks.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        }));
    }

    static object Summary(BuildReport report)
    {
        var summary = report.summary;
        return new
        {
            result = summary.result.ToString(),
            errors = summary.totalErrors,
            warnings = summary.totalWarnings,
            bytes = summary.totalSize,
            duration = summary.totalTime.TotalSeconds
        };
    }
}
