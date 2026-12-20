using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class MP1ProductionDelivery
{
    public static void Export()
    {
        const string exportPath = "E:/VT50G_c57f61a3";
        string report = Environment.GetEnvironmentVariable("VT_MP1_EXPORT_REPORT");
        if (string.IsNullOrEmpty(report) || File.Exists(report) ||
            !File.Exists(Path.Combine(exportPath, "settings.gradle")))
            throw new InvalidOperationException("Missing candidate build preflight.");
        if (new DriveInfo("C").AvailableFreeSpace < 6L * 1024 * 1024 * 1024 ||
            new DriveInfo("E").AvailableFreeSpace < 3L * 1024 * 1024 * 1024)
            throw new IOException("Insufficient Android export reserve.");
        if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "com.vantu.mp1.arrival" ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            throw new InvalidOperationException("Unexpected Android application or ABI.");

        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length != 5 || scenes[0] != MP1VisitorAssets.Visit)
            throw new InvalidOperationException("Unexpected candidate scenes.");
        var dependencies = AssetDatabase.GetDependencies(scenes, true);
        if (!int.TryParse(Environment.GetEnvironmentVariable("VT_MP1_CANDIDATE_VERSION"), out int version) || version < 62 || version > 94)
            throw new InvalidOperationException("Explicit supported candidate version required.");
        if (version >= 63 && !dependencies.Contains("Assets/GableApproach/Exploration/MP1Journey.cs"))
            throw new InvalidOperationException("Exploration must be integrated before v63 export.");
        if (version >= 64 && (!dependencies.Contains("Assets/GableApproach/Exploration/MP1MapReader.cs") ||
            !File.Exists("Assets/GableApproach/Exploration/MP1DeviceMetrics.cs")))
            throw new InvalidOperationException("v64 requires the accepted map and opt-in diagnostic source.");
        if (version == 65 && (!File.Exists("Assets/GableApproach/Exploration/MP1AudioDiagnostic.cs") ||
            !File.Exists("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/interior-v65-final-complete.txt")))
            throw new InvalidOperationException("v65 requires integrated interior checks and audio diagnosis.");
        if (version == 66 && !File.Exists("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/v66-visibility-repair.txt"))
            throw new InvalidOperationException("v66 requires the device-reported visibility repair gate.");
        if (version == 67 && (!File.Exists("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/v67-preflight.json") ||
            !dependencies.Contains("Assets/GableApproach/Interior/Completion/Rear architectural stone podium.asset") ||
            !dependencies.Any(path => path.StartsWith("Assets/GableApproach/Interior/AlphaDaylight/"))))
            throw new InvalidOperationException("Alpha requires the verified scene, lighting and route preflight.");
        if (version >= 68 && (!File.Exists($"D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/v{version}-preflight.json") ||
            !dependencies.Contains("Assets/GableApproach/Interior/MP2/Production/Dressed stone podium facing and slabs.asset")))
            throw new InvalidOperationException("Beta requires the MP2 sanctuary and the verified MP3 preflight.");
        if (version >= 70 && !dependencies.Contains("Assets/GableApproach/Exploration/TempleExperience.cs"))
            throw new InvalidOperationException("The experience candidate requires integrated activities.");
        string VisitorPath(string body) => version >= 73
            ? $"Assets/GableApproach/Visitors/R04Production/R04Visitor_{body}.prefab"
            : $"Assets/GableApproach/Visitors/MP1Visitor_{body}.prefab";
        if (!new[] { "male", "female" }.All(body => dependencies.Contains(VisitorPath(body))))
            throw new InvalidOperationException("The candidate must include both intended visitor prefabs.");
        if (version >= 79 && !new[] { "male", "female" }.All(body =>
            dependencies.Contains($"Assets/GableApproach/Visitors/R04Production/{body}-eyes.png")))
            throw new InvalidOperationException("The visitor prefabs must reference both authored eye atlases.");
        if (version >= 87 && !new[] { "male", "female" }.All(body =>
            dependencies.Contains($"Assets/GableApproach/Visitors/R04Production/{body}-hair.png")))
            throw new InvalidOperationException("The visitor prefabs must reference both authored hair atlases.");
        string statue = version > 94 ? "GoldenBuddha_74.fbx" : "SanctuaryStatue.fbx";
        if (version >= 73 && !new[] { statue, "SanctuaryAltar.fbx", "SanctuaryFlowerStand.fbx",
            "OfferingLotus.prefab" }.All(asset => dependencies.Contains("Assets/GableApproach/Interior/MP2/SanctuaryFinal/" + asset)))
            throw new InvalidOperationException("Full temple export requires the production sanctuary and offering.");
        if (version >= 74 && !new[] { "Standing bay stone inset.asset", "Observation bay stone inset.asset" }
            .All(asset => dependencies.Contains("Assets/GableApproach/Interior/MP2/Production/" + asset)))
            throw new InvalidOperationException("Temple slice export requires both visitor floor bays.");

        if (version >= 94)
        {
            var requiredWorldAssets = new[]
            {
                    "Assets/GableApproach/Interior/MP2/SanctuaryFinal/SanctuaryAltarCarved.fbx",
                    "Assets/GableApproach/Interior/MP2/SanctuaryFinal/SanctuaryYaleCenser.png",
                    "Assets/GableApproach/Interior/MP2/SanctuaryFinal/SanctuaryMiaWaterEwer.fbx",
                    "Assets/GableApproach/Interior/MP2/SanctuaryFinal/SanctuaryCeramicLamp.fbx",
                    "Assets/GableApproach/Interior/MP2/SanctuaryFinal/CourtyardStoneIncense.fbx",
                    "Assets/GableApproach/HallCompletion/VinhNghiemCenser.fbx",
                    "Assets/LotusPond/SamyangAvalokitesvara.fbx"
            };
            var missingAssets = requiredWorldAssets.Except(dependencies).ToArray();
            if (missingAssets.Length > 0)
                throw new InvalidOperationException("Missing v94 scene dependencies: " + string.Join(", ", missingAssets));
        }

        bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        int previousVersion = PlayerSettings.Android.bundleVersionCode;
        try
        {
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            PlayerSettings.Android.bundleVersionCode = version;
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.Android,
                scenes = scenes,
                locationPathName = exportPath,
                options = BuildOptions.AcceptExternalModificationsToPlayer |
                    (version >= 83 ? BuildOptions.None : BuildOptions.Development)
            }).summary;
            File.WriteAllLines(report, new[] { $"{summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings}" }
                .Concat(scenes));
            if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
                throw new InvalidOperationException("MP1 candidate export failed.");
        }
        finally
        {
            PlayerSettings.Android.bundleVersionCode = previousVersion;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
            AssetDatabase.SaveAssets();
        }
    }
}
