using easyar;
using UnityEngine;
using UnityEngine.UI;

namespace WhiteBayAR
{
    public sealed class TableFlightSession : MonoBehaviour
    {
        public bool DesktopPreview;
        public ImageTargetController EasyARTarget;
        public Transform Table;
        public Transform Plane;
        public Transform Propeller;
        public MeshRenderer[] GateRenderers;
        public Material Waiting;
        public Material Active;
        public Material Passed;
        public Text Title;
        public Text Detail;
        public Text Telemetry;
        public Text ActionCaption;
        public Button ActionButton;
        public TableFlightStick Stick;
        public Slider Throttle;
        public CanvasGroup Controls;

        private readonly TableFlightModel model = new TableFlightModel();

        private bool? visible;
        private int shownGates = -1;

        private void Awake()
        {
            ApplyTracking(DesktopPreview);
            DrawAircraft(0f);
        }

        private void Update()
        {
            bool tracked = DesktopPreview || (EasyARTarget != null && EasyARTarget.IsTracked);
            ApplyTracking(tracked);
            if (!tracked) return;

            Vector2 axis = Stick.Axis;
            if (DesktopPreview)
            {
                if (Input.GetKeyDown(KeyCode.Space)) PressAction();
                axis.x += (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                axis.y += (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                float power = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
                Throttle.value += power * Time.deltaTime * 0.5f;
            }
            model.Step(Vector2.ClampMagnitude(axis, 1f), Throttle.value, Mathf.Min(Time.deltaTime, 0.045f));
            DrawAircraft(Time.deltaTime);
            UpdateHud();
        }

        public void PressAction()
        {
            if (visible != true) return;
            switch (model.Phase)
            {
                case FlightPhase.Ready:
                    Throttle.value = 0.68f;
                    model.StartTakeoff();
                    break;
                case FlightPhase.ReturnReady:
                    model.StartLanding();
                    break;
                case FlightPhase.Complete:
                case FlightPhase.Outside:
                    model.Reset();
                    Throttle.value = 0.68f;
                    break;
            }
        }

        private void ApplyTracking(bool tracked)
        {
            if (visible == tracked) return;
            visible = tracked;
            Table.gameObject.SetActive(tracked);
            Controls.alpha = tracked ? 1f : 0f;
            Controls.interactable = tracked;
            Controls.blocksRaycasts = tracked;
            Stick.gameObject.SetActive(tracked);
            if (!tracked)
            {
                Title.text = "等待识别";
                Detail.text = "请将镜头对准白湾飞行识别卡";
            }
        }

        private void DrawAircraft(float deltaTime)
        {
            Plane.SetLocalPositionAndRotation(model.Position, Quaternion.Euler(-model.Pitch, model.Heading, -model.Bank));
            if (model.Phase != FlightPhase.Complete && model.Phase != FlightPhase.Outside)
                Propeller.Rotate(0f, 0f, deltaTime * (350f + 1800f * Throttle.value), Space.Self);

            if (shownGates == model.Passed) return;
            shownGates = model.Passed;
            for (int i = 0; i < GateRenderers.Length; i++)
                GateRenderers[i].sharedMaterial = i < model.Passed ? Passed : i == model.Passed ? Active : Waiting;
        }

        private void UpdateHud()
        {
            Set(Telemetry, $"空速 {model.Speed:0}   高度 {model.Position.y:0}   油门 {Throttle.value * 100:0}%");
            switch (model.Phase)
            {
                case FlightPhase.Ready: Show("白湾飞行 AR", "拖动摇杆控制方向和爬升，滑动调节油门", "起飞", true); break;
                case FlightPhase.Takeoff: Show("起飞滑跑", "飞机将沿跑道抬头", "起飞中", false); break;
                case FlightPhase.Route:
                    Vector3 relative = TableFlightModel.Gates[model.Passed] - model.Position;
                    float bearing = Mathf.Atan2(relative.x, relative.z) * Mathf.Rad2Deg;
                    float turn = Mathf.DeltaAngle(model.Heading, bearing);
                    string direction = Mathf.Abs(turn) < 10f ? "正前方" : (turn > 0 ? "右转" : "左转");
                    string altitude = Mathf.Abs(relative.y) < 2.5f ? "保持高度" : relative.y > 0 ? "爬升" : "下降";
                    Show($"航线圈  {model.Passed}/{TableFlightModel.Gates.Length}",
                        $"第 {model.Passed + 1} 圈    {direction}    {altitude}", "巡航中", false);
                    break;
                case FlightPhase.ReturnReady: Show("航线完成", "可以继续盘旋或启动辅助返场", "返航", true); break;
                case FlightPhase.Landing: Show("辅助返场", "飞机正在对准白湾跑道", "进近中", false); break;
                case FlightPhase.Complete: Show("训练完成", $"航线 {model.Passed}/{TableFlightModel.Gates.Length}    用时 {model.Elapsed:0} 秒", "重飞", true); break;
                case FlightPhase.Outside: Show("已飞出训练区", "重新开始一轮飞行", "重飞", true); break;
            }
        }

        private void Show(string title, string detail, string action, bool canPress)
        {
            Set(Title, title);
            Set(Detail, detail);
            Set(ActionCaption, action);
            if (ActionButton.interactable != canPress) ActionButton.interactable = canPress;
        }

        private static void Set(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
