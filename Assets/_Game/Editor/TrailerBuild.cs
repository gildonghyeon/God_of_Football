using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace MyFootballCareer.EditorTools
{
    // 홍보 영상 녹화용 PC 실행 파일 만들기 (Tools/MakeTrailer.ps1이 복사본 프로젝트에서 부름).
    // GOF_TRAILER를 넣어 Trailer.cs가 들어가게 함. APK와 에디터에는 영향 없음.
    static class TrailerBuild
    {
        static void Build()
        {
            string path = "Builds/Trailer/GOF.exe";
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("-trailerExe=")) path = a.Substring("-trailerExe=".Length);
            // 복사본 프로젝트에서만 부르므로 원본 설정은 그대로: 세로 창, 창이 뒤에 있어도 계속 돌기
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 720; PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.resizableWindow = false; PlayerSettings.runInBackground = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Main.unity" }, locationPathName = path,
                target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone,
                extraScriptingDefines = new[] { "GOF_TRAILER" }, options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded) Debug.Log("녹화용 실행 파일을 만들었습니다: " + path);
            else { Debug.LogError("녹화용 실행 파일을 만들지 못했습니다: " + report.summary.result); EditorApplication.Exit(1); }
        }
    }
}
