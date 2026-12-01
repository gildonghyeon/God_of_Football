using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace MyFootballCareer.EditorTools
{
    // 앱 아이콘: 기본 아이콘이 Assets/_Game/Icon/app_icon.png가 아니면 한 번 맞춥니다 (에디터에서만).
    [InitializeOnLoad]
    static class AppIcon
    {
        const string Path = "Assets/_Game/Icon/app_icon.png";

        static AppIcon() { EditorApplication.delayCall += Apply; }

        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;   // 플레이 중에는 건드리지 않음
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (icon == null) return;
            if (AssetImporter.GetAtPath(Path) is TextureImporter importer && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled))
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;   // 픽셀 그림이 뭉개지지 않게
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
                icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            }
            var now = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (now != null && now.Length > 0 && now[0] == icon) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("앱 아이콘을 적용했습니다: " + Path);
        }
    }
}
