using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace WhiteBayAR.Editor
{
    internal static class EasyArPackageInstaller
    {
        private static AddRequest request;

        [MenuItem("白湾飞行 AR/导入 EasyAR 插件")]
        private static void Import()
        {
            if (request != null) return;
            string path = EditorUtility.OpenFilePanel("选择官方 EasyAR Sense Unity 插件", "", "tgz");
            if (string.IsNullOrEmpty(path)) return;

            request = Client.Add("file:" + path.Replace('\\', '/'));
            EditorApplication.update += Check;
        }

        private static void Check()
        {
            if (!request.IsCompleted) return;
            if (request.Status == StatusCode.Success)
                Debug.Log("已导入 " + request.Result.displayName + "。请填写本机 EasyAR 许可证后生成场景。");
            else
                Debug.LogError("导入 EasyAR 插件失败 " + request.Error.message);
            request = null;
            EditorApplication.update -= Check;
        }
    }
}
