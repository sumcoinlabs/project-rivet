// Release builder: app icon + metadata, then macOS, Android APK, and iOS Xcode builds.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RivetReleaseBuilder
{
    private const string IconPath = "Assets/_Rivet/Art/AppIcon.png";
    private const string Scene = "Assets/_Rivet/Scenes/FirstFlight.unity";
    private const string Root = "/Users/macbookpro/Documents/project-rivet/Builds";
    private const string BundleId = "com.sigmasystems.flapncharge";

    public static void BuildMacOSOnly()
    {
        ConfigureIconAndMetadata();
        string dir = Path.Combine(Root, "macOS");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        Run("BUILD_MACOS", () => BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Path.Combine(dir, "Flap N Charge.app"),
            target = BuildTarget.StandaloneOSX,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        }));
    }

    public static void BuildAll()
    {
        ConfigureIconAndMetadata();
        Directory.CreateDirectory(Root);
        string[] scenes = { Scene };

        Run("BUILD_MACOS", () =>
        {
            string dir = Path.Combine(Root, "macOS");
            Directory.CreateDirectory(dir);
            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(dir, "Flap N Charge.app"),
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
        });

        Run("BUILD_ANDROID", () =>
        {
            string dir = Path.Combine(Root, "Android");
            Directory.CreateDirectory(dir);
            EditorUserBuildSettings.buildAppBundle = false;
            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(dir, "FlapNCharge-v0.2.0.apk"),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
        });

        Run("BUILD_IOS", () =>
        {
            string dir = Path.Combine(Root, "iOS");
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            string team = Environment.GetEnvironmentVariable("RIVET_TEAM_ID");
            if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = dir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            });
        });
    }

    private static void Run(string tag, Func<BuildReport> build)
    {
        try
        {
            BuildReport report = build();
            BuildSummary s = report.summary;
            Debug.Log(tag + ": result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings + " size=" + s.totalSize + " output=" + s.outputPath);
        }
        catch (Exception e)
        {
            Debug.Log(tag + ": EXCEPTION " + e.Message);
        }
    }

    private static void ConfigureIconAndMetadata()
    {
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
        }
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) { Debug.Log("RIVET_ICON: missing " + IconPath); return; }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
        foreach (NamedBuildTarget t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone })
        {
            int[] sizes = PlayerSettings.GetIconSizes(t, IconKind.Application);
            var icons = new Texture2D[Mathf.Max(1, sizes.Length)];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIcons(t, icons, IconKind.Application);
        }
        Debug.Log("RIVET_ICON: set " + icon.width + "x" + icon.height);

        PlayerSettings.productName = "Flap N Charge";
        PlayerSettings.companyName = "Sigma Systems Inc";
        PlayerSettings.bundleVersion = "0.2.0";
        foreach (NamedBuildTarget t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone })
        {
            string current = PlayerSettings.GetApplicationIdentifier(t);
            if (!(current.StartsWith("com.sigmasystems.") || current.StartsWith("com.sumcoinlabs.")))
                PlayerSettings.SetApplicationIdentifier(t, BundleId);
            Debug.Log("RIVET_BUNDLE_ID " + t.TargetName + "=" + PlayerSettings.GetApplicationIdentifier(t));
        }
        AssetDatabase.SaveAssets();
    }
}
