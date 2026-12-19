using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class HubMapBaker
    {
        private const string Output = "Assets/_Project/World/Hub/Map_Hub.png";
        private const int Pixels = 2048;

        [MenuItem("Tools/Project/Minimap/Bake Hub", true)]
        private static bool CanBake() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/Project/Minimap/Bake Hub")]
        private static void Bake()
        {
            var scene = SceneManager.GetSceneByPath("Assets/_Project/Scenes/Cells/Cell_Hub_01.unity");
            if (!scene.isLoaded)
            {
                Debug.LogWarning("请先打开 Cell_Hub_01。");
                return;
            }

            var go = EditorUtility.CreateGameObjectWithHideFlags("Map capture",
                HideFlags.HideAndDontSave, typeof(Camera));
            var old = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(Pixels, Pixels, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(Pixels, Pixels, TextureFormat.RGB24, false);
            try
            {
                var camera = go.GetComponent<Camera>();
                camera.enabled = false;
                camera.scene = scene;
                camera.orthographic = true;
                camera.orthographicSize = 256;
                camera.aspect = 1;
                camera.transform.SetPositionAndRotation(Vector3.up * 350, Quaternion.Euler(90, 0, 0));
                camera.farClipPlane = 500;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.14f, 0.23f, 0.2f);
                camera.cullingMask = ~LayerMask.GetMask("UI", "Player", "Enemy", "PlayerHitbox", "EnemyHitbox", "Trigger");
                camera.targetTexture = rt;
                camera.Render();
                camera.targetTexture = null;
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
                image.Apply();
                var first = image.GetPixel(0, 0);
                bool varied = false;
                for (int x = 64; x < Pixels; x += 64)
                    if (image.GetPixel(x, Pixels / 2) != first) varied = true;
                if (!varied)
                {
                    Debug.LogError("俯视图为空，已保留原底图。");
                    return;
                }
                File.WriteAllBytes(Output, image.EncodeToPNG());
                AssetDatabase.ImportAsset(Output, ImportAssetOptions.ForceUpdate);
                Debug.Log("主城小地图已更新。", AssetDatabase.LoadAssetAtPath<Texture2D>(Output));
            }
            finally
            {
                RenderTexture.active = old;
                Object.DestroyImmediate(go);
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }
    }
}
