using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WhiteBayAR.Editor
{
    public static class VerifyWhiteBay
    {
        public static void Run()
        {
            CheckModel();
            Debug.Log("Android Build Support detected: " + UnityEditor.BuildPipeline.IsBuildTargetSupported(UnityEditor.BuildTargetGroup.Android, UnityEditor.BuildTarget.Android));
            WhiteBayProject.GeneratePreview();
            var controller = UnityEngine.Object.FindObjectOfType<TableFlightSession>();
            Require(controller != null && controller.Plane != null && controller.GateRenderers.Length == 3,
                "Preview scene has incomplete flight objects.");
            Require(controller.DesktopPreview && controller.EasyARTarget == null, "Preview must run independently of the SDK.");
            Require(controller.ActionButton.onClick.GetPersistentEventCount() == 1, "Touch action button is disconnected.");
            Require(AssetImporter.GetAtPath(WhiteBayProject.MarkerAsset) is TextureImporter importer && importer.isReadable
                && importer.GetDefaultPlatformTextureSettings().format == TextureImporterFormat.RGB24,
                "Marker texture is not readable RGB24.");
            var wing = controller.Plane.Find("白湾巡航机/Tapered main wing").GetComponent<MeshRenderer>();
            float span = wing.bounds.size.x;
            Require(span > 25f && span < TableFlightModel.GateHorizontalRadius * 2f,
                "The scaled aircraft wings must be visible and fit through the route gate.");
            Debug.Log($"White Bay enlarged plane: wingspan {span:0.0}, gate width {2 * TableFlightModel.GateHorizontalRadius:0.0}.");
            Capture(controller);
            EditorSceneManager.OpenScene(WhiteBayProject.PreviewScene);
            Debug.Log("White Bay verified: takeoff, three manual-route gates, assisted landing, and touch UI bindings.");
        }

        public static void VerifyEasyAR()
        {
            Run();
            WhiteBayProject.GenerateEasyAR();
        }

        public static void VerifyAndBuildAndroid()
        {
            VerifyEasyAR();
            WhiteBayProject.BuildAndroid();
        }

        private static void CheckModel()
        {
            var flight = new TableFlightModel();
            Vector3 center = TableFlightModel.Gates[0];
            Vector3 normal = TableFlightModel.GateNormal(0);
            Require(!TableFlightModel.CrossedGate(0, center + normal, center - normal), "Reverse crossing counted.");
            Require(TableFlightModel.CrossedGate(0, center - normal, center + normal), "Forward crossing was missed.");
            Vector3 lateral = Vector3.Cross(Vector3.up, normal);
            Vector3 wideOpening = center + lateral * (TableFlightModel.GateHorizontalRadius - 0.7f);
            Require(TableFlightModel.CrossedGate(0, wideOpening - normal, wideOpening + normal),
                "The widened opening must count a valid crossing.");
            Vector3 outsideOpening = center + lateral * (TableFlightModel.GateHorizontalRadius + 0.2f);
            Require(!TableFlightModel.CrossedGate(0, outsideOpening - normal, outsideOpening + normal),
                "A crossing outside the opening must not count.");
            flight.StartTakeoff();
            for (int i = 0; i < 4200 && (flight.Phase == FlightPhase.Takeoff || flight.Phase == FlightPhase.Route); i++)
            {
                Vector2 command = Vector2.zero;
                if (flight.Phase == FlightPhase.Route)
                {
                    Vector3 delta = TableFlightModel.Gates[flight.Passed] - flight.Position;
                    float aim = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    command.x = Mathf.Clamp(Mathf.DeltaAngle(flight.Heading, aim) / 34f, -1f, 1f);
                    command.y = Mathf.Clamp(delta.y / 4.5f, -1f, 1f);
                }

                flight.Step(command, 0.68f, 0.02f);
            }
            Require(flight.Phase == FlightPhase.ReturnReady && flight.Passed == 3,
                $"Route failed at {flight.Position}, {flight.Phase}, {flight.Passed}/3.");
            flight.StartLanding();
            for (int i = 0; i < 700 && flight.Phase == FlightPhase.Landing; i++)
                flight.Step(Vector2.zero, 0.68f, 0.02f);
            Require(flight.Phase == FlightPhase.Complete && Mathf.Abs(flight.Position.y) < 0.001f,
                "Assisted approach did not reach the runway.");
            Debug.Log($"White Bay route time {flight.Elapsed:0.0} seconds for all three gates and landing.");
        }

        private static void Capture(TableFlightSession session)
        {
            const int width = 1000;
            const int height = 1180;
            Camera camera = Camera.main;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/白湾飞行_沙盘预览.png", image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
