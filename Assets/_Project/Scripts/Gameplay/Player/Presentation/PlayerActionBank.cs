using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay.Player
{
    public sealed class PlayerActionBank
    {
        internal enum Cue
        {
            Grass = (int)GroundMaterial.Grass, Dirt = (int)GroundMaterial.Dirt,
            Stone = (int)GroundMaterial.Stone, Wood = (int)GroundMaterial.Wood,
            Jump, LandLight, LandHeavy, Dodge, Gear
        }
        internal const int Variants = 4;
        private readonly AudioClip[] _clips;
        private readonly List<Ground> _terrain = new(4);
        private readonly HashSet<Transform> _bridgeSections = new();

        public bool IsBridge(Transform surface) => _bridgeSections.Contains(surface);
        private readonly int _mask = LayerMask.GetMask("World", "Default");

        public PlayerActionBank(AudioClip[] clips) => _clips = clips;

        internal AudioClip Clip(Cue cue, int variation)
        {
            int index = (int)cue * Variants + variation;
            return _clips != null && index < _clips.Length ? _clips[index] : null;
        }

        public void Load(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "WorldRoot") continue;
                var grove = root.transform.Find("LanternGrove");
                if (grove)
                {
                    foreach (var node in grove.GetComponentsInChildren<Transform>(true))
                        if (node.name == "BridgeSection") _bridgeSections.Add(node);
                }
                foreach (var terrain in root.GetComponentsInChildren<TerrainCollider>(true))
                    if (terrain.terrainData) _terrain.Add(new Ground(terrain));
            }
        }

        public void Unload(Scene scene)
        {
            _bridgeSections.RemoveWhere(node => !node || node.gameObject.scene == scene);
            for (int i = _terrain.Count - 1; i >= 0; i--)
                if (!_terrain[i].Collider || _terrain[i].Scene == scene) _terrain.RemoveAt(i);
        }

        public enum GroundMaterial { Grass, Dirt, Stone, Wood }

        internal Cue Surface(PhysicsScene physics, Vector3 feet) =>
            (Cue)(MaterialAt(physics, feet) ?? GroundMaterial.Dirt);

        public GroundMaterial? MaterialAt(PhysicsScene physics, Vector3 feet)
        {
            if (!physics.Raycast(feet + Vector3.up * .42f, Vector3.down, out var hit,
                    1.35f, _mask, QueryTriggerInteraction.Ignore)) return null;
            if (hit.collider is TerrainCollider terrain)
            {
                for (int i = 0; i < _terrain.Count; i++)
                    if (_terrain[i].Collider == terrain) return (GroundMaterial)_terrain[i].Sample(hit.point);
                return GroundMaterial.Dirt;
            }
            // 当前两区的 World 层独立通行面为码头、船板、树屋和桥段。
            return hit.collider.gameObject.layer == 12 ? GroundMaterial.Wood : GroundMaterial.Stone;
        }

        private sealed class Ground
        {
            internal readonly TerrainCollider Collider;
            internal readonly Scene Scene;
            private readonly Texture2D[] _weights;
            private readonly Cue[] _layers;
            private readonly Vector3 _size;

            internal Ground(TerrainCollider terrain)
            {
                Collider = terrain;
                Scene = terrain.gameObject.scene;
                var data = terrain.terrainData;
                _size = data.size;
                _weights = data.alphamapTextures;
                var layers = data.terrainLayers;
                _layers = new Cue[layers.Length];
                for (int i = 0; i < layers.Length; i++)
                {
                    string name = layers[i] ? layers[i].name : string.Empty;
                    _layers[i] = name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0 ? Cue.Grass :
                        name.IndexOf("Tile", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 ? Cue.Stone : Cue.Dirt;
                }
            }

            internal Cue Sample(Vector3 point)
            {
                Vector3 local = Collider.transform.InverseTransformPoint(point);
                float u = Mathf.Clamp01(local.x / _size.x), v = Mathf.Clamp01(local.z / _size.z);
                Cue result = Cue.Dirt;
                float best = 0f;
                // 一张控制纹理的 RGBA 对应四层，按落脚点采样，不创建 GetAlphamaps 数组。
                for (int i = 0; i < _weights.Length; i++)
                {
                    var map = _weights[i];
                    if (!map || !map.isReadable) continue;
                    Color weights = map.GetPixelBilinear(u, v);
                    for (int c = 0; c < 4 && i * 4 + c < _layers.Length; c++)
                    {
                        if (weights[c] <= best) continue;
                        best = weights[c];
                        result = _layers[i * 4 + c];
                    }
                }
                return result;
            }
        }
    }
}
