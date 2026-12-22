using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class PlayerGroundCheck
    {
        [MenuItem("Tools/Project/Measure Selected Player Ground Gap")]
        private static void Measure()
        {
            var selected = Selection.activeGameObject;
            var controller = selected != null ? selected.GetComponentInParent<CharacterController>() : null;
            if (controller == null || !controller.gameObject.scene.isLoaded || !controller.enabled)
            {
                Debug.LogWarning("请在场景中选择启用 CharacterController 的角色。");
                return;
            }

            var physics = controller.gameObject.scene.GetPhysicsScene();
            int mask = LayerMask.GetMask("Default", "World");
            var bottom = controller.bounds.center;
            bottom.y = controller.bounds.min.y;
            if (!physics.Raycast(bottom + Vector3.up, Vector3.down, out var ground, 6f, mask,
                    QueryTriggerInteraction.Ignore))
            {
                Debug.LogWarning("角色下方未检测到地面。", controller);
                return;
            }

            var mesh = new Mesh();
            var lowest = Vector3.positiveInfinity;
            try
            {
                foreach (var skin in controller.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || skin.sharedMesh == null)
                        continue;
                    skin.BakeMesh(mesh);
                    var matrix = skin.localToWorldMatrix;
                    foreach (var vertex in mesh.vertices)
                    {
                        var point = matrix.MultiplyPoint3x4(vertex);
                        if (point.y < lowest.y)
                            lowest = point;
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }

            if (float.IsInfinity(lowest.y) || !physics.Raycast(lowest + Vector3.up, Vector3.down,
                    out var contact, 6f, mask, QueryTriggerInteraction.Ignore))
            {
                Debug.LogWarning("无法测量蒙皮模型最低点。", controller);
                return;
            }

            Debug.Log($"胶囊底部离地 {(bottom.y - ground.point.y) * 100:F2} cm，" +
                $"当前蒙皮最低点离地 {(lowest.y - contact.point.y) * 100:F2} cm（负值表示穿入地面）。", controller);
        }
    }
}
