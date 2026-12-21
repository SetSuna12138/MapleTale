using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    // 一组常驻雾团。位置直接取样演出时间，不依赖模拟步数或 Unity 的随机状态。
    internal sealed class BridgeMist
    {
        private readonly ParticleSystem.Particle[] _puffs = new ParticleSystem.Particle[32];
        private ParticleSystem _system;
        private Material _material;
        private Texture2D _mask;

        public void Present(Transform parent, Material template, float time, float fade)
        {
            if (!template) return;
            if (!_system) Create(parent, template);
            if (time < 2f || fade <= 0f) { Hide(); return; }
            if (!_system.gameObject.activeSelf)
            {
                _system.gameObject.SetActive(true);
                _system.Play(false);
                _system.Pause(false);
            }

            float pressure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 25.7f, time)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(27.2f, 27.36f, time)));
            float shockwave = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(27.12f, 27.53f, time)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 32f, time)));
            for (int i = 0; i < _puffs.Length; i++)
            {
                // 东侧三层错开，西侧一层。靠近预留眼位的雾停在眼睛下方。
                int layer = i / 8;
                float phase = i * 2.39996f;
                float wave = Mathf.Sin(phase + time * .58f);
                float delay = .55f * (1f + Mathf.Sin(phase));
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f + delay, 5.7f + delay, time));
                float z = 288f + (i % 8) * 3.5f + Mathf.Cos(phase) * 1.3f;
                float x = layer == 3 ? -6f : 6.8f + layer * 3.6f;
                float crest = 26.1f + layer * 1.25f + wave * .85f;
                if (layer == 0 && Mathf.Abs(z - 300f) < 4f)
                {
                    // 眼前两团雾先遮住眉骨，随睁眼下沉，退场时重新合拢。
                    float part = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 11.6f, time)) *
                        (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, 36.5f, time)));
                    crest += Mathf.Lerp(4f, -1.4f, part);
                }
                ref var puff = ref _puffs[i];
                puff.position = new Vector3(x + .8f * wave,
                    Mathf.Lerp(7f + layer, crest, rise * fade), z);
                puff.startSize = 9.5f + 2f * Mathf.Sin(phase + time * .32f);
                puff.rotation = phase * 57.3f + time * (layer % 2 == 0 ? 3f : -4f);
                puff.startLifetime = puff.remainingLifetime = 60f;
                float heat = pressure * Mathf.Clamp01(1f - (puff.position -
                    new Vector3(5f, 30f, 296f)).sqrMagnitude / 115f);
                puff.position = Vector3.Lerp(puff.position, new Vector3(5f, 30f, 296f), heat * .38f);
                puff.startColor = new Color(.21f + layer * .024f + .74f * heat,
                    .40f - .16f * heat, .42f - .28f * heat, .59f * rise * fade);
                puff.position += new Vector3(Mathf.Sign(x) * 2f, -2.5f, -6f) * shockwave;
                puff.startColor = Color.Lerp(puff.startColor, new Color(.54f, .94f, .63f, .22f), shockwave);
            }
            _system.SetParticles(_puffs, _puffs.Length);
        }

        private void Create(Transform parent, Material template)
        {
            const int size = 64;
            _mask = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Bridge Mist Mask", wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(
                    (u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2f);
                float noise = .36f + .8f * Mathf.PerlinNoise(u * 5f, v * 5f)
                    + .22f * Mathf.PerlinNoise(u * 13f, v * 13f);
                _mask.SetPixel(x, y, new Color(1f, 1f, 1f, edge * noise));
            }
            _mask.Apply(true, true);
            _material = new Material(template) { name = "Bridge Mist" };
            _material.SetTexture("_BaseMap", _mask);
            var go = new GameObject("VFX_BridgeMist");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(8f, 24f, 300f);
            _system = go.AddComponent<ParticleSystem>();
            var main = _system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = _puffs.Length;
            var emission = _system.emission;
            emission.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _material;
            renderer.maxParticleSize = 1.25f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Hide()
        {
            if (!_system || !_system.gameObject.activeSelf) return;
            _system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            _system.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (_system) Object.Destroy(_system.gameObject);
            if (_material) Object.Destroy(_material);
            if (_mask) Object.Destroy(_mask);
        }
    }
}
