using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

/// <summary>
/// One-click Quest build. Used by the GitHub Actions workflow (no PC needed) and by the
/// "Gilla Unleashed > Build Quest APK" menu if you ever open the project in Unity.
/// It sets up everything the project needs: a scene, Android settings and OpenXR for Quest.
/// </summary>
public static class GillaBuild
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string ApkPath = "build/Android/GillaUnleashed.apk";

    [MenuItem("Gilla Unleashed/Build Quest APK")]
    public static void BuildQuest()
    {
        Setup();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });
        Debug.Log($"[GillaBuild] Result: {report.summary.result}, size {report.summary.totalSize} bytes");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    [MenuItem("Gilla Unleashed/Set Up Project For Quest")]
    public static void Setup()
    {
        EnsureScene();
        ConfigureAndroid();
        ConfigureXR();
        AssetDatabase.SaveAssets();
    }

    static void EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            // An empty scene is enough: GameRoot builds the whole game when it starts.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void ConfigureAndroid()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        PlayerSettings.companyName = "calm.chasm";
        PlayerSettings.productName = "Gilla Unleashed";
        PlayerSettings.bundleVersion = "0.7.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.calmchasm.gillaunleashed");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing; // multiview: fast on Quest
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.forceInternetPermission = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        EditorUserBuildSettings.buildAppBundle = false; // we want an .apk, not an .aab
    }

    static void ConfigureXR()
    {
        // XR Plug-in Management settings, created if missing.
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
        {
            Directory.CreateDirectory("Assets/XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }

        foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
        {
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var settings = perTarget.SettingsForBuildTarget(group);
            settings.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(settings.AssignedSettings, typeof(OpenXRLoader).FullName, group);
            EditorUtility.SetDirty(settings);

            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openxr == null) { Debug.LogWarning($"[GillaBuild] No OpenXR settings for {group} yet"); continue; }
            var touch = openxr.GetFeature<OculusTouchControllerProfile>();
            if (touch != null) touch.enabled = true;
            if (group == BuildTargetGroup.Android)
            {
                var quest = openxr.GetFeature<MetaQuestFeature>();
                if (quest != null) quest.enabled = true;
            }
            EditorUtility.SetDirty(openxr);
        }
        EditorUtility.SetDirty(perTarget);
    }
}
