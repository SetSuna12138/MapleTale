using Game.UI;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class HubMapBaker
    {
        private const int Pixels = 2048;

        [MenuItem("Tools/Project/Minimap/Bake Hub", true)]
        [MenuItem("Tools/Project/Minimap/Bake Forest 01", true)]
        private static bool CanBake() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/Project/Minimap/Bake Hub")]
        private static void BakeHub() => Bake(MinimapRegion.Hub);

        [MenuItem("Tools/Project/Minimap/Bake Forest 01")]
        private static void BakeForest() => Bake(MinimapRegion.Forest);

        private static void Bake(MinimapRegion region)
        {
            var scene = SceneManager.GetSceneByPath($"Assets/_Project/Scenes/Cells/{region.SceneName}.unity");
            if (!scene.isLoaded)
            {
                Debug.LogWarning($"请先打开 {region.SceneName}。");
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
                camera.orthographicSize = region.Bounds.height * 0.5f;
                camera.aspect = 1;
                camera.transform.SetPositionAndRotation(new Vector3(region.Bounds.center.x, 350, region.Bounds.center.y), Quaternion.Euler(90, 0, 0));
                camera.farClipPlane = 500;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.14f, 0.23f, 0.2f);
                camera.cullingMask = ~LayerMask.GetMask("UI", "Player", "Enemy", "PlayerHitbox", "EnemyHitbox", "Trigger");
                camera.targetTexture = rt;
                bool fog = RenderSettings.fog;
                var mist = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                    .FirstOrDefault(renderer => renderer.name == "VenomMist");
                bool hidden = mist && mist.forceRenderingOff;
                try
                {
                    RenderSettings.fog = false;
                    if (mist) mist.forceRenderingOff = true;
                    camera.Render();
                }
                finally
                {
                    RenderSettings.fog = fog;
                    if (mist) mist.forceRenderingOff = hidden;
                }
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
                File.WriteAllBytes(region.AssetPath, image.EncodeToPNG());
                AssetDatabase.ImportAsset(region.AssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log($"{region.Label}小地图已更新。", AssetDatabase.LoadAssetAtPath<Texture2D>(region.AssetPath));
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
