using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;

/// <summary>Builds the APK to try the game on a phone. It changes the project settings: do not commit them.</summary>
public static class PhoneBuild
{
    public static void Build()
    {
        BuildProfile.SetActiveBuildProfile(null);

        // No headset: OpenXR is not in the APK.
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        XRGeneralSettings xr = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
        xr.InitManagerOnStart = false;
        foreach (XRLoader loader in xr.Manager.activeLoaders.ToList()) xr.Manager.TryRemoveLoader(loader);
        EditorUtility.SetDirty(xr);
        EditorUtility.SetDirty(xr.Manager);
        Debug.Log("[PhoneBuild] XR loaders left: " + xr.Manager.activeLoaders.Count);

        PlayerSettings.productName = "EduGallery Phone";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.arcadia.edugallery.phone");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.enableFrameTimingStats = true;

        // The same quality level as the Quest.
        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        SerializedProperty perPlatform = quality.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < perPlatform.arraySize; i++)
        {
            SerializedProperty pair = perPlatform.GetArrayElementAtIndex(i);
            if (pair.FindPropertyRelative("first").stringValue == "Android")
                pair.FindPropertyRelative("second").intValue = System.Array.IndexOf(QualitySettings.names, "Meta Quest (Build Profile)");
        }
        quality.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/EduGallery-phone.apk",
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
        });
        Debug.Log($"[PhoneBuild] {report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime}, errors {report.summary.totalErrors}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
