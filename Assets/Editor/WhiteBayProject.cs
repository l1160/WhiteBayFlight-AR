using System;
using System.IO;
using easyar;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static WhiteBayAR.Editor.ModelBuilder;

namespace WhiteBayAR.Editor
{
    public static class WhiteBayProject
    {
        public const string BundleId = "com.skyisland.whitebayar";
        public const string PreviewScene = "Assets/Scenes/WhiteBayPreview.unity";
        public const string ARScene = "Assets/Scenes/WhiteBayEasyAR.unity";
        public const string MarkerAsset = "Assets/Target/WhiteBayMarker.png";
        private const float MarkerWidth = 0.18f;
        private const float TableScale = 0.00153f;

        [MenuItem("白湾飞行 AR/打开沙盘预览")]
        public static void OpenPreview()
        {
            if (File.Exists(PreviewScene))
                EditorSceneManager.OpenScene(PreviewScene);
            else
                GeneratePreview();
        }

        public static void GeneratePreview()
        {
            PrepareAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = NewCamera(true);
            var session = BuildSession(null, camera);
            session.DesktopPreview = true;
            EditorSceneManager.SaveScene(scene, PreviewScene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("白湾飞行 AR/生成 EasyAR 场景")]
        public static void GenerateEasyAR()
        {
            PrepareAssets();
            ConfigureRuntimeLicense();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            NewCamera(false);
            GameObject sessionNode = ARSessionFactory.CreateSession(ARSessionFactory.ARSessionPreset.ImageTracking);
            var arSession = sessionNode.GetComponent<ARSession>();
            arSession.AutoStart = false;

            var tracker = sessionNode.GetComponentInChildren<ImageTrackerFrameFilter>(true);
            if (tracker == null) throw new InvalidOperationException("EasyAR 图像追踪预设没有生成 ImageTrackerFrameFilter。");

            var marker = new GameObject("白湾飞行识别图").AddComponent<ImageTargetController>();
            marker.Source = new ImageTargetController.Texture2DSourceData
            {
                Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerAsset),
                Name = "White Bay Flight Card",
                Scale = MarkerWidth
            };
            if (marker.Source is ImageTargetController.Texture2DSourceData source && !source.IsTextureLoadable)
                throw new InvalidOperationException("EasyAR 识别图加载格式不支持：" + source.TextureUnloadableReason);

            marker.Tracker = tracker;
            EditorUtility.SetDirty(marker);

            TableFlightSession flight = BuildSession(marker, null);
            Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            TableHudArt.AddLicensePanel(canvas, arSession);
            ValidateEasyARScene(arSession, marker, flight);

            EditorSceneManager.SaveScene(scene, ARScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ARScene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("白湾飞行已连接 EasyAR 图像追踪场景。");
        }

        [MenuItem("白湾飞行 AR/打包 Android APK")]
        public static void BuildAndroid()
        {
            ConfigureRuntimeLicense();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("需要为当前 Unity 安装 Android Build Support 和 SDK、NDK、OpenJDK。");
            if (!File.Exists(ARScene)) GenerateEasyAR();

            Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(new[] { ARScene }, "Builds/Android/WhiteBayFlightAR.apk",
                BuildTarget.Android, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Android APK 构建失败 " + report.summary.result);
            Debug.Log("已生成 Builds/Android/WhiteBayFlightAR.apk。");
        }

        private static void ConfigureRuntimeLicense()
        {
            if (!EditorBuildSettings.TryGetConfigObject("EasyAR.Settings", out EasyARSettings settings))
            {
                const string path = "Assets/WhiteBayEasyARSettings.asset";
                settings = AssetDatabase.LoadAssetAtPath<EasyARSettings>(path);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<EasyARSettings>();
                    AssetDatabase.CreateAsset(settings, path);
                }
                EditorBuildSettings.AddConfigObject("EasyAR.Settings", settings, true);
            }

            // The phone receives the license before starting ARSession. The SDK still checks it at activation.
            settings.InitializeOnStartup = false;
            settings.VerifyLicenseWhenBuild = false;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static void ValidateEasyARScene(ARSession session, ImageTargetController marker, TableFlightSession flight)
        {
            bool ready = !session.AutoStart && marker.Tracker != null && !flight.DesktopPreview
                && flight.Table.IsChildOf(marker.transform) && flight.EasyARTarget == marker
                && UnityEngine.Object.FindObjectOfType<EasyArLaunchGate>().Session == session;
            if (!ready) throw new InvalidOperationException("EasyAR 图像追踪场景的相机启动或目标配置不完整。");
            Debug.Log($"White Bay EasyAR verified: target {MarkerWidth:0.00} m, image tracker, mobile license panel.");
        }

        private static void PrepareAssets()
        {
            Directory.CreateDirectory(Generated);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();

            if (AssetImporter.GetAtPath(MarkerAsset) is TextureImporter importer)
            {
                var settings = importer.GetDefaultPlatformTextureSettings();
                if (!importer.isReadable || settings.format != TextureImporterFormat.RGB24 || importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.isReadable = true;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    settings.format = TextureImporterFormat.RGB24;
                    settings.maxTextureSize = 2048;
                    importer.SetPlatformTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }

            const string circleAsset = Generated + "/TouchCircle.png";
            if (!File.Exists(circleAsset))
            {
                var tex = new Texture2D(72, 72, TextureFormat.RGBA32, false);
                for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(36, 36));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(35.75f - distance)));
                }
                tex.Apply();
                File.WriteAllBytes(circleAsset, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(circleAsset, ImportAssetOptions.ForceSynchronousImport);
                var sprite = (TextureImporter)AssetImporter.GetAtPath(circleAsset);
                sprite.textureType = TextureImporterType.Sprite;
                sprite.spriteImportMode = SpriteImportMode.Single;
                sprite.mipmapEnabled = false;
                sprite.SaveAndReimport();
            }

            PlayerSettings.productName = "白湾飞行 AR";
            PlayerSettings.bundleVersion = "1.1";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.companyName = "White Bay Labs";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        }

        private static TableFlightSession BuildSession(ImageTargetController marker, Camera camera)
        {
            var session = new GameObject("飞行任务").AddComponent<TableFlightSession>();
            session.EasyARTarget = marker;
            session.DesktopPreview = marker == null;
            session.Table = Node("白湾沙盘", marker != null ? marker.transform : session.transform, Vector3.zero);
            if (marker != null)
            {
                session.Table.localRotation = Quaternion.Euler(-90, 0, 0);
                session.Table.localScale = Vector3.one * TableScale;
            }
            var art = new ModelBuilder();
            new BayScenery(art).Build(session);
            TableHudArt.Build(session, camera);
            if (marker != null) session.Table.gameObject.SetActive(false);

            var sun = new GameObject("白湾日光").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color("FFF2DD");
            sun.transform.rotation = Quaternion.Euler(46, -38, 0);
            sun.intensity = .83f;
            sun.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color("87999D");
            return session;
        }

        private static Camera NewCamera(bool preview)
        {
            Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = preview ? Color("C6DCD9") : UnityEngine.Color.black;
            camera.nearClipPlane = preview ? 0.5f : 0.06f;
            camera.farClipPlane = 1000f;
            if (preview)
            {
                camera.fieldOfView = 43f;
                camera.transform.position = new Vector3(128, 165, -205);
                camera.transform.LookAt(new Vector3(0, -9f, 2));
            }
            return camera;
        }
    }
}
