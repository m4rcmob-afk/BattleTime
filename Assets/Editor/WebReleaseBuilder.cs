using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebReleaseBuilder
{
    public static void Build()
    {
        PlayerSettings.companyName="Los brawhallas";
        PlayerSettings.productName="BattleTime";
        PlayerSettings.defaultWebScreenWidth=1920;
        PlayerSettings.defaultWebScreenHeight=1080;
        PlayerSettings.runInBackground=true;
        // Pages cannot set Content-Encoding headers. Unity's gzip fallback
        // decodes .unityweb files on the client without custom server headers.
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true;
        PlayerSettings.WebGL.dataCaching=true;
        PlayerSettings.WebGL.template="APPLICATION:Default";
        PlayerSettings.WebGL.initialMemorySize=256;
        Directory.CreateDirectory("Web/game");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/MainMenu.unity"},
            target=BuildTarget.WebGL,locationPathName="Web/game",options=BuildOptions.None
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new Exception("Web release failed: "+report.summary.result+" errors="+report.summary.totalErrors);
        Debug.Log("BATTLETIME_WEB_BUILD_PASS bytes="+report.summary.totalSize+" duration="+report.summary.totalTime);
    }
}
