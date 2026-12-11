// 측정용 Windows Development Player 빌드. 씬 목록은 PrototypeBuilder의 개발 빌드와 같다(Assets/ProjectDW/Editor/PrototypeBuilder.cs:192-193).
// 실행: unity command script run --file Docs/WorkLogs/Evidence/2026-12-12/Performance/BuildMeasurePlayer.cs --entry BuildMeasurePlayer.Build --args '["Builds/PerfAfter"]' --timeout 1200
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using ProjectDW.Combat;

public static class BuildMeasurePlayer
{
    public static string Build(string outputFolder)
    {
        var scenes=new[]{"Assets/ProjectDW/Scenes/PastelFormation.unity"}.Concat(Expeditions.Maps.Select(map=>"Assets/ProjectDW/Scenes/"+map.Scene+".unity")).ToArray();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=outputFolder+"/ProjectDW.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        var s=report.summary;
        return $"result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} sizeBytes={s.totalSize} seconds={s.totalTime.TotalSeconds:0.0} output={s.outputPath} scenes={string.Join(",",scenes)}";
    }
}
