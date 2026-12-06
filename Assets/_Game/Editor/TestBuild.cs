using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace MyFootballCareer.EditorTools
{
    // 친구들에게 나눠 줄 안드로이드 테스트 APK 만들기 (메뉴: God of Football)
    static class TestBuild
    {
        const string PackageId = "com.godoffootball.game";
        const string Version = "0.1.0";
        const string IconFolder = "Assets/_Game/Icon/";

        [MenuItem("God of Football/안드로이드 테스트 APK 만들기")]
        static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("안드로이드 부품이 없습니다", "Unity Hub에서 이 버전에 Android Build Support(SDK·NDK, OpenJDK 포함)를 설치한 뒤 다시 해 주세요.", "확인");
                return;
            }
            foreach (char c in Path.GetFullPath("."))
                if (c > 127)
                {
                    // 안드로이드 도구는 한글이 든 폴더에서 동작하지 않음: 영어 폴더의 복사본에서 만드는 도구를 실행
                    if (EditorUtility.DisplayDialog("APK 만들기", "프로젝트 폴더 이름에 한글이 있어, C:/GOFBuild에 복사본을 만들어 그곳에서 APK를 만듭니다. 바꾼 것이 있으면 먼저 저장해 주세요.", "만들기", "취소"))
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoExit -ExecutionPolicy Bypass -File \"" + Path.GetFullPath("Tools/MakeApk.ps1") + "\"") { UseShellExecute = true });
                    return;
                }
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("게임이 켜져 있습니다", "게임을 끈 뒤 다시 해 주세요.", "확인"); return; }
            Configure();
            PlayerSettings.Android.bundleVersionCode = (int)(System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalMinutes;   // 만들 때마다 커져, 새 APK가 예전 것 위에 설치됨
            AssetDatabase.SaveAssets();
            string folder = Path.GetFullPath("Builds/Android");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "GodOfFootball-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode + ".apk");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Main.unity" }, locationPathName = file,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None   // 개발용 기능이 없는 출시판
            });
            if (report.summary.result == BuildResult.Succeeded) { Debug.Log("APK를 만들었습니다: " + file); if (!Application.isBatchMode) EditorUtility.RevealInFinder(file); }
            else
            {
                Debug.LogError("APK를 만들지 못했습니다: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // 안드로이드 설정. 제품 이름(productName)과 회사 이름은 PC 저장 폴더 이름이라 바꾸지 않습니다
        static void Configure()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageId);
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;   // 세로 고정
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;   // 오래된 32비트 휴대폰도
            PlayerSettings.Android.useCustomKeystore = false;   // 테스트용 서명 (이 컴퓨터의 기본 열쇠)
            var back = Texture("icon_back.png"); var front = Texture("icon_front.png"); var full = Texture("app_icon.png");
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var icon in icons)
                {
                    if (icon.maxLayerCount >= 2 && back != null && front != null) icon.SetTextures(back, front);   // 기기마다 다른 모양(동그라미 등)으로 잘리는 아이콘
                    else if (full != null) icon.SetTexture(full);
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        static Texture2D Texture(string name)
        {
            if (AssetImporter.GetAtPath(IconFolder + name) is TextureImporter importer
                && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None || importer.mipmapEnabled))
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;   // 픽셀 그림이 뭉개지지 않게
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + name);
        }
    }

    // 빌드 전 점검: 저장 열쇠가 없거나, 비밀 파일이 게임에 섞여 들어갈 상황이면 멈춤
    class BuildChecks : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!SaveVault.HasLocalSecret) throw new BuildFailedException("SaveSecret.Local.cs가 없습니다. 공개된 열쇠로 배포할 수 없어 멈춥니다.");
            foreach (string guid in AssetDatabase.FindAssets("google-oauth"))
                throw new BuildFailedException("구글 비밀 파일이 Assets 안에 있습니다. 프로젝트의 Local 폴더로 옮겨 주세요: " + AssetDatabase.GUIDToAssetPath(guid));
        }

        // PC 빌드에만 구글 로그인 정보를 함께 둠 (휴대폰 앱에는 넣지 않음)
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64 && report.summary.platform != BuildTarget.StandaloneWindows) return;
            string source = Path.GetFullPath("Local/google-oauth.local.json");
            if (!File.Exists(source)) return;
            string exe = report.summary.outputPath;
            string data = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data");
            if (Directory.Exists(data)) File.Copy(source, Path.Combine(data, "google-oauth.json"), true);
        }
    }

#if UNITY_ANDROID
    // 휴대폰에 보이는 앱 이름 (PC 저장 폴더 이름인 productName은 그대로 두기 위해)
    // + 휴대폰 구글 로그인: 필요한 라이브러리와 웹 클라이언트 ID (공개되어도 되는 값. client_secret은 넣지 않음)
    class AndroidAppName : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        public int callbackOrder { get { return 0; } }

        // 구글 공식 저장소에서 받는 로그인 라이브러리 (Plugins/Android/GoogleSignInBridge.java 가 씀)
        static readonly string[] LoginLibraries =
        {
            "androidx.credentials:credentials:1.3.0",
            "androidx.credentials:credentials-play-services-auth:1.3.0",
            "com.google.android.libraries.identity.googleid:googleid:1.1.1",
        };

        [System.Serializable] class OAuthFile { public OAuthClient web; }
        [System.Serializable] class OAuthClient { public string client_id; }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string clientId = WebClientId();
            bool idWritten = false;
            foreach (string root in new[] { Path.Combine(path, "..", "launcher"), path })
            {
                string file = Path.Combine(root, "src", "main", "res", "values", "strings.xml");
                if (!File.Exists(file)) continue;
                string text = File.ReadAllText(file);
                text = System.Text.RegularExpressions.Regex.Replace(text, "(<string name=\"app_name\">)[^<]*(</string>)", "${1}God of Football${2}");
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\s*<string name=""gof_web_client_id""[^>]*>[^<]*</string>", "");
                if (!idWritten && clientId.Length > 0)
                {
                    text = text.Replace("</resources>", "  <string name=\"gof_web_client_id\" translatable=\"false\">" + System.Security.SecurityElement.Escape(clientId) + "</string>\n</resources>");
                    idWritten = true;
                }
                File.WriteAllText(file, text);
            }
            if (!idWritten) Debug.LogWarning("Local/google-oauth.local.json 에 웹 클라이언트(web.client_id)가 없어, 휴대폰 구글 로그인은 '설정이 끝나지 않음'으로 나옵니다.");

            string gradle = Path.Combine(path, "build.gradle");
            if (!File.Exists(gradle)) { Debug.LogError("unityLibrary/build.gradle 이 없어 로그인 라이브러리를 넣지 못했습니다."); return; }
            string g = File.ReadAllText(gradle);
            var add = new System.Text.StringBuilder();
            foreach (string lib in LoginLibraries) if (!g.Contains(lib)) add.Append("    implementation '").Append(lib).Append("'\n");
            if (add.Length == 0) return;
            int at = g.IndexOf("dependencies {", System.StringComparison.Ordinal);
            if (at < 0) { Debug.LogError("unityLibrary/build.gradle 에서 dependencies 를 찾지 못해 로그인 라이브러리를 넣지 못했습니다."); return; }
            at = g.IndexOf('\n', at) + 1;
            File.WriteAllText(gradle, g.Insert(at, add.ToString()));
        }

        // 웹 클라이언트 ID만 꺼냄 (Local 폴더는 공개 저장소에 올리지 않음)
        static string WebClientId()
        {
            string file = Path.GetFullPath("Local/google-oauth.local.json");
            if (!File.Exists(file)) return "";
            try
            {
                var f = JsonUtility.FromJson<OAuthFile>(File.ReadAllText(file));
                return f != null && f.web != null && !string.IsNullOrEmpty(f.web.client_id) ? f.web.client_id.Trim() : "";
            }
            catch (System.ArgumentException) { return ""; }
        }
    }
#endif
}
