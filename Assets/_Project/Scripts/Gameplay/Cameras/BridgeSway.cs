using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    // GroveWalkways 合并了全区栈道。只覆盖桥段顶点位置，保留原网格和独立碰撞体。
    internal sealed class BridgeSway
    {
        private MeshRenderer _renderer;
        private Mesh _stream;
        private Vector3[] _points;
        private int[] _indices;
        private Vector3[] _rest;
        private float[] _weights;
        private int _first, _last, _count;
        private bool _bound;

        public static Vector3 Offset(float time)
        {
            float t = time - 17.5f;
            if (t < 0f || t >= 4f) return Vector3.zero;
            float decay = Mathf.Exp(-1.15f * t) * Mathf.Clamp01(4f - t);
            return decay * new Vector3(.16f * Mathf.Sin(12f * t),
                -.115f * Mathf.Sin(21f * t) - .045f * Mathf.Sin(42f * t), 0f);
        }

        public void Present(Scene scene, float time)
        {
            if (time >= 21.5f) { Restore(); return; }
            if (!_bound && scene.isLoaded)
            {
                _bound = true;
                foreach (var root in scene.GetRootGameObjects())
                {
                    var deck = root.transform.Find("LanternGrove/GroveWalkways");
                    if (!deck) continue;
                    Bind(deck);
                    break;
                }
            }
            if (time < 17.5f || !_stream || !_renderer) return;
            var offset = Offset(time);
            for (int i = 0; i < _count; i++)
                _points[_indices[i]] = _rest[i] + offset * _weights[i];
            _stream.SetVertexBufferData(_points, _first, _first, _last - _first + 1, 0,
                MeshUpdateFlags.DontRecalculateBounds);
            if (!_renderer.additionalVertexStreams) _renderer.additionalVertexStreams = _stream;
        }

        private void Bind(Transform deck)
        {
            _renderer = deck.GetComponent<MeshRenderer>();
            var source = deck.GetComponent<MeshFilter>().sharedMesh;
            if (!_renderer || _renderer.additionalVertexStreams || !source || !source.isReadable) return;
            _points = source.vertices;
            _first = _points.Length;
            _count = _last = 0;
            foreach (var p in _points)
                if (OnSpan(p)) _count++;
            if (_count == 0) return;
            _indices = new int[_count];
            _weights = new float[_count];
            _rest = new Vector3[_count];
            for (int i = 0, k = 0; i < _points.Length; i++)
            {
                var p = _points[i];
                if (!OnSpan(p)) continue;
                _indices[k] = i;
                _rest[k] = p;
                _weights[k++] = Mathf.Sin(Mathf.PI * (p.z - 261f) / 70f);
                _first = Mathf.Min(_first, i);
                _last = i;
            }
            _stream = new Mesh { name = "MountainSpan Sway" };
            _stream.MarkDynamic();
            _stream.vertices = _points;
        }

        private static bool OnSpan(Vector3 p) => p.z > 261f && p.z < 331f && Mathf.Abs(p.x) < 4f;

        public void Restore()
        {
            if (!_bound) return;
            if (_renderer && _renderer.additionalVertexStreams == _stream) _renderer.additionalVertexStreams = null;
            if (_stream) Object.Destroy(_stream);
            _stream = null;
            _renderer = null;
            _points = _rest = null;
            _weights = null;
            _indices = null;
            _bound = false;
        }
    }
}
