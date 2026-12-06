using easyar;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace WhiteBayAR
{
    public sealed class EasyArLaunchGate : MonoBehaviour
    {
        private const string KeyPreference = "WhiteBayAR.EasyARSenseLicense";
        public ARSession Session;
        public GameObject Panel;
        public InputField KeyInput;
        public Text Note;
        private bool awaitingPermission;

        private void Start()
        {
            KeyInput.text = PlayerPrefs.GetString(KeyPreference, "");
            if (KeyInput.text.Length > 0) Note.text = "已加载上次使用的设备授权。";
        }

        public void Activate()
        {
            if (awaitingPermission || !Panel.activeSelf) return;
            if (string.IsNullOrWhiteSpace(KeyInput.text))
            {
                Note.text = "请粘贴 EasyAR Sense 许可证。";
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                awaitingPermission = true;
                Note.text = "请允许使用相机来识别图卡。";
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ =>
                {
                    awaitingPermission = false;
                    InitializeSession();
                };
                callbacks.PermissionDenied += _ =>
                {
                    awaitingPermission = false;
                    Note.text = "需要相机权限才能识别图卡。可在系统设置中开启。";
                };
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                return;
            }
#endif
            InitializeSession();
        }

        private void InitializeSession()
        {
            string key = KeyInput.text.Trim();
            if (key.Length == 0)
            {
                Note.text = "请粘贴 EasyAR Sense 许可证。";
                return;
            }

            if (!EasyARController.Initialize(key))
            {
                EasyARController.Deinitialize();
                Note.text = "授权未通过，请核对许可证和 Android 包名。";
                return;
            }

            PlayerPrefs.SetString(KeyPreference, key);
            PlayerPrefs.Save();
            KeyInput.text = "";
            Panel.SetActive(false);
            Session.StartSession();
        }
    }
}
