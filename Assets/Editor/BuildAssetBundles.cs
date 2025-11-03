using UnityEditor;
using System.IO;

public class BuildAssetBundles
{
    [MenuItem("Assets/Build AssetBundles for Android")]
    static void BuildAndroidAssetBundles()
    {
        string assetBundleDirectory = "Assets/AssetBundles/Android";
        if (!Directory.Exists(assetBundleDirectory))
        {
            Directory.CreateDirectory(assetBundleDirectory);
        }
        BuildPipeline.BuildAssetBundles(
            assetBundleDirectory,
            BuildAssetBundleOptions.None,
            BuildTarget.Android // Explicitly specify Android
        );

        UnityEngine.Debug.Log($"Android AssetBundles built to: {assetBundleDirectory}");
    }

    [MenuItem("Assets/Build AssetBundles for Current Platform")]
    static void BuildCurrentPlatformAssetBundles()
    {
        BuildTarget currentTarget = EditorUserBuildSettings.activeBuildTarget;
        string platformFolder = currentTarget.ToString();
        string assetBundleDirectory = $"Assets/AssetBundles/{platformFolder}";

        if (!Directory.Exists(assetBundleDirectory))
        {
            Directory.CreateDirectory(assetBundleDirectory);
        }

        BuildPipeline.BuildAssetBundles(
            assetBundleDirectory,
            BuildAssetBundleOptions.None,
            currentTarget
        );

        UnityEngine.Debug.Log($"{currentTarget} AssetBundles built to: {assetBundleDirectory}");
    }

    [MenuItem("Assets/Build AssetBundles for All Mobile Platforms")]
    static void BuildAllMobileAssetBundles()
    {
        // Build for Android
        BuildForTarget(BuildTarget.Android, "Android");

        // Build for iOS
        BuildForTarget(BuildTarget.iOS, "iOS");
    }

    private static void BuildForTarget(BuildTarget target, string platformName)
    {
        string assetBundleDirectory = $"Assets/AssetBundles/{platformName}";
        if (!Directory.Exists(assetBundleDirectory))
        {
            Directory.CreateDirectory(assetBundleDirectory);
        }

        BuildPipeline.BuildAssetBundles(
            assetBundleDirectory,
            BuildAssetBundleOptions.None,
            target
        );

        UnityEngine.Debug.Log($"{platformName} AssetBundles built to: {assetBundleDirectory}");
    }
}