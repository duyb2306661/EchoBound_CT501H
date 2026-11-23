using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class VeyraBuildQA
{
    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "windows/EchoBound.exe");
    }

    public static void BuildMacOS()
    {
        Build(BuildTarget.StandaloneOSX, "macos/EchoBound.app");
    }

    private static void Build(BuildTarget target, string relativeOutput)
    {
        string root = Environment.GetEnvironmentVariable("ECHOBOUND_BUILD_ROOT");
        if (string.IsNullOrWhiteSpace(root))
            root = Path.GetFullPath(Path.Combine(Application.dataPath, "../.codex-work/artifacts"));
        string output = Path.Combine(root, relativeOutput);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string[] scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No enabled build scenes.");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = target,
            options = BuildOptions.StrictMode
        });
        Debug.Log($"VEYRA_BUILD target={target} result={report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} bytes={report.summary.totalSize} output={output}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"{target} build failed: {report.summary.result}");
    }
}
