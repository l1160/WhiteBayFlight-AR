using ARSession = easyar.ARSession;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static WhiteBayAR.Editor.ModelBuilder;

namespace WhiteBayAR.Editor
{
    internal static class TableHudArt
    {
        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Vector2 BottomLeft = Vector2.zero;
        private static readonly Vector2 BottomRight = new Vector2(1, 0);
        private static readonly Color Ink = new Color(0.06f, 0.15f, 0.19f, .93f);
        private static readonly Color Accent = Color("ECA773");
        private static readonly Color Pale = Color("F5EAD7");
        private static readonly Color Quiet = Color("A9D1CC");

        public static Canvas Build(TableFlightSession session, Camera previewCamera)
        {
            var root = new GameObject("白湾飞行触屏界面", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            if (previewCamera == null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = previewCamera;
                canvas.planeDistance = 5f;
            }

            var scale = root.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(640, 900);
            scale.matchWidthOrHeight = 0.17f;
            new GameObject("触屏输入", typeof(EventSystem), typeof(StandaloneInputModule));

            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansCJKsc-Medium.otf");
            if (font == null) throw new System.InvalidOperationException("找不到中文仪表字体。");

            RectTransform header = Region("状态", root.transform, TopLeft, new Vector2(20, -25), new Vector2(527, 105));
            PaintPanel(header, Ink, false);
            PaintPanel(Region("状态侧线", header, TopLeft, new Vector2(0, -10), new Vector2(4, 85)), Accent, false);
            session.Title = Label("训练状态", header, font, session.DesktopPreview ? "白湾飞行 AR" : "等待识别",
                new Vector2(22, -10), new Vector2(475, 38), 25, Pale, TextAnchor.MiddleLeft);
            session.Detail = Label("引导", header, font, session.DesktopPreview ? "拖动摇杆控制方向和爬升，滑动调节油门" : "请将镜头对准白湾飞行识别卡",
                new Vector2(22, -54), new Vector2(486, 33), 19, Quiet, TextAnchor.MiddleLeft);

            var controls = Region("飞行控制", root.transform, BottomLeft, Vector2.zero, Vector2.zero);
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = Vector2.one;
            session.Controls = controls.gameObject.AddComponent<CanvasGroup>();

            var stick = Region("操纵摇杆", controls, BottomLeft, new Vector2(24, 27), new Vector2(146, 146));
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(ModelBuilder.Generated + "/TouchCircle.png");
            var plate = PaintPanel(stick, Ink, true);
            plate.sprite = circle;
            var knob = Region("摇杆帽", stick, new Vector2(.5f, .5f), Vector2.zero, new Vector2(55, 55));
            PaintPanel(knob, Quiet, false).sprite = circle;
            session.Stick = stick.gameObject.AddComponent<TableFlightStick>();
            session.Stick.Knob = knob;

            RectTransform power = Region("油门和操作", controls, BottomRight, new Vector2(-22, 22), new Vector2(260, 165));
            PaintPanel(power, Ink, false);
            session.Telemetry = Label("读数", power, font, "空速 0   高度 0   油门 68%", new Vector2(15, -8),
                new Vector2(230, 33), 16, Quiet, TextAnchor.MiddleLeft);
            session.Throttle = Throttle(power, circle);

            RectTransform action = Region("当前操作", power, TopLeft, new Vector2(15, -89), new Vector2(228, 58));
            var buttonImage = PaintPanel(action, Accent, true);
            session.ActionButton = action.gameObject.AddComponent<Button>();
            session.ActionButton.targetGraphic = buttonImage;
            session.ActionCaption = Label("操作文字", action, font, "起飞", Vector2.zero, new Vector2(228, 58), 22,
                Ink, TextAnchor.MiddleCenter);
            UnityEventTools.AddPersistentListener(session.ActionButton.onClick, session.PressAction);
            return canvas;
        }

        public static void AddLicensePanel(Canvas canvas, ARSession session)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansCJKsc-Medium.otf");
            var center = new Vector2(0.5f, 0.5f);
            var layer = Region("EasyAR 本机授权", canvas.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            layer.anchorMax = Vector2.one;
            PaintPanel(layer, Color("172C35"), true);

            RectTransform card = Region("许可证", layer, center, Vector2.zero, new Vector2(544, 344));
            PaintPanel(card, Ink, false);
            PaintPanel(Region("强调线", card, TopLeft, new Vector2(0, -26), new Vector2(5, 67)), Accent, false);
            Label("标题", card, font, "启用图像识别", new Vector2(27, -22), new Vector2(480, 48),
                32, Pale, TextAnchor.MiddleLeft);
            Label("包名", card, font, WhiteBayProject.BundleId, new Vector2(27, -75),
                new Vector2(481, 32), 19, Quiet, TextAnchor.MiddleLeft);

            RectTransform entry = Region("许可证输入框", card, TopLeft, new Vector2(27, -125), new Vector2(490, 64));
            Image background = PaintPanel(entry, Color("304956"), true);
            InputField field = entry.gameObject.AddComponent<InputField>();
            field.targetGraphic = background;
            field.contentType = InputField.ContentType.Password;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 4096;
            field.textComponent = Label("输入内容", entry, font, "", new Vector2(14, -7),
                new Vector2(461, 48), 22, Pale, TextAnchor.MiddleLeft);
            field.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            field.placeholder = Label("输入提示", entry, font, "粘贴 EasyAR Sense 许可证", new Vector2(14, -7),
                new Vector2(461, 48), 20, Quiet, TextAnchor.MiddleLeft);
            Text note = Label("授权提示", card, font, "许可证在手机本地填写。", new Vector2(28, -196),
                new Vector2(482, 36), 18, Quiet, TextAnchor.MiddleLeft);

            RectTransform launch = Region("启动按钮", card, TopLeft, new Vector2(27, -248), new Vector2(490, 64));
            Image fill = PaintPanel(launch, Accent, true);
            var button = launch.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            Label("按钮文字", launch, font, "启用授权并开启相机", Vector2.zero,
                new Vector2(490, 64), 23, Ink, TextAnchor.MiddleCenter);

            var gate = canvas.gameObject.AddComponent<EasyArLaunchGate>();
            gate.Session = session;
            gate.Panel = layer.gameObject;
            gate.KeyInput = field;
            gate.Note = note;
            UnityEventTools.AddPersistentListener(button.onClick, gate.Activate);
        }

        private static Slider Throttle(Transform parent, Sprite circle)
        {
            RectTransform sliderRect = Region("油门推杆", parent, TopLeft, new Vector2(21, -45), new Vector2(217, 33));
            PaintPanel(sliderRect, new Color(0f, 0f, 0f, .01f), true);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0.38f;
            slider.maxValue = 1f;
            var track = Region("油门槽", sliderRect, TopLeft, new Vector2(0, -14), new Vector2(217, 5));
            PaintPanel(track, Quiet, true);
            RectTransform bounds = Region("油门滑动范围", sliderRect, TopLeft, Vector2.zero, new Vector2(217, 33));
            RectTransform handle = Region("油门滑块", bounds, new Vector2(.5f, .5f), Vector2.zero, new Vector2(27, 0));
            var graphic = PaintPanel(handle, Accent, true);
            graphic.sprite = circle;
            slider.handleRect = handle;
            slider.targetGraphic = graphic;
            slider.value = 0.68f;
            return slider;
        }

        private static RectTransform Region(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image PaintPanel(RectTransform rect, Color color, bool hit)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        private static Text Label(string name, Transform parent, Font font, string value, Vector2 offset,
            Vector2 size, int pixels, Color color, TextAnchor alignment)
        {
            var label = Region(name, parent, TopLeft, offset, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = pixels;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.text = value;
            return label;
        }
    }
}

