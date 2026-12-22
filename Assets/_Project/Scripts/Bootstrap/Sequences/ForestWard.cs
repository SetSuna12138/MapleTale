using Game.Core;
using Game.Gameplay;
using Game.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Bootstrap
{
    internal sealed class ForestWard
    {
        private static readonly int Pulse = Shader.PropertyToID("_Pulse");
        private static readonly float[] BurstAt = { 26f }, WaveAt = { 27.25f }, VoiceAt = { 28f };
        private readonly SequenceAudioCue _burst, _wave, _voice;
        private static readonly float[] WhisperAt = { 32.4f }, RetreatAt = { 34.6f }, LeavesAt = { 36.4f };
        private readonly SequenceAudioCue _whisper, _retreat, _rustle;
        private readonly Mesh _leaves;
        private readonly Mesh _crown, _front;
        private readonly Light _light;
        private readonly MaterialPropertyBlock _properties = new();
        private readonly ForestKingCaption _caption;
        private RenderParams _draw;
        private bool _active;

        public ForestWard(Transform parent, Material material, AudioClip burst, AudioClip wave,
            AudioClip voice, Font font, AudioClip whisper, AudioClip retreat, AudioClip rustle)
        {
            _burst = new SequenceAudioCue(burst, BurstAt, .74f);
            _wave = new SequenceAudioCue(wave, WaveAt, .72f);
            _voice = new SequenceAudioCue(voice, VoiceAt, .95f, AudioBus.Voice);
            _whisper = new SequenceAudioCue(whisper, WhisperAt, .93f, AudioBus.Voice);
            _retreat = new SequenceAudioCue(retreat, RetreatAt, .69f, spatial: .8f, near: 8f, far: 40f);
            _rustle = new SequenceAudioCue(rustle, LeavesAt, .34f);
            _caption = new ForestKingCaption(parent.gameObject.scene, font);
            var glow = new GameObject("Forest Ward Light");
            glow.transform.SetParent(parent, false);
            _light = glow.AddComponent<Light>();
            _light.enabled = false;
            _light.type = LightType.Point;
            _light.color = new Color(.64f, 1f, .58f);
            _light.shadows = LightShadows.None;
            _light.range = 24f;
            if (!material) return;
            _draw = new RenderParams(material)
            {
                matProps = _properties, shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false, lightProbeUsage = LightProbeUsage.Off
            };
            _crown = new Mesh
            {
                name = "VFX_Crown",
                vertices = new[] { new Vector3(-1,-1,0), new Vector3(1,-1,0),
                    new Vector3(1,1,0), new Vector3(-1,1,0) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0,1,2, 2,3,0 }
            };
            _front = Ring();
            _leaves = GoldenLeaves.Build();
        }

        private static Mesh Ring()
        {
            const int segments = 128;
            var points = new Vector3[2 * (segments + 1)];
            var uv = new Vector2[points.Length];
            var indices = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = 2 * Mathf.PI * u;
                var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                int v = 2 * i;
                points[v] = .92f * radial - Vector3.up * 5f;
                points[v + 1] = 1.035f * radial + Vector3.up * 3f;
                uv[v] = new Vector2(u, 0);
                uv[v + 1] = new Vector2(u, 1);
                if (i == segments) break;
                int k = 6 * i;
                indices[k] = v;
                indices[k + 1] = indices[k + 3] = v + 1;
                indices[k + 2] = indices[k + 5] = v + 2;
                indices[k + 4] = v + 3;
            }
            return new Mesh { name = "VFX_ForestWave", vertices = points, uv = uv, triangles = indices };
        }

        private static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));

        public void Present(BridgeSequenceController bridge)
        {
            float t = bridge.Elapsed;
            if (t < 25.78f || t >= BridgeSequenceController.Duration) { Hide(); return; }
            _active = true;
            _burst.Present(t);
            _wave.Present(t);
            _voice.Present(t);
            _whisper.Present(t);
            _retreat.Present(t, bridge.DragonEye);
            _rustle.Present(t);
            _caption.Present(t);
            if (_leaves && t >= 36.4f)
            {
                float glow = Ease(36.4f, 37.4f, t) * (1f - Ease(39.35f, 40f, t));
                _properties.SetVector(Pulse, new Vector4(t - 36.4f, glow, 0f, 1f));
                Graphics.RenderMesh(_draw, _leaves, 0, Matrix4x4.Translate(new Vector3(0, 29f, 299f)));
            }
            float age = t - 26f;
            var origin = BridgeSequenceController.TreeCrown;
            float crownLight = Ease(-.19f, .1f, age) * (1f - Ease(.25f, .95f, age));
            float flash = Ease(27.1f, 27.27f, t) * (1 - Ease(27.32f, 28.55f, t));
            _light.enabled = flash > 0 || crownLight > 0;
            if (_light.enabled)
            {
                _light.transform.position = crownLight > 0 ? origin + new Vector3(3f, 3f, -11f)
                    : new Vector3(3f, 34f, 300f);
                _light.intensity = 30f * flash + 95f * crownLight;
            }
            if (!_crown || t > 28.5f) return;
            float beam = (.18f * Ease(-.22f, 0, age) + Ease(0, .1f, age)) * (1 - Ease(.3f, 2.5f, age));
            _properties.SetVector(Pulse, new Vector4(age, beam, 0, 0));
            var size = new Vector3(25f, 41f, 1f) * (.38f + .62f * Ease(-.15f, .28f, age));
            Graphics.RenderMesh(_draw, _crown, 0, Matrix4x4.TRS(origin + Vector3.back * 7,
                Quaternion.Euler(0, -19, 0), size));
            if (age <= 0 || age >= 1.68f) return;
            // 从树冠下倾至桥面，波峰在 27.25 秒到达龙头。
            float radius = 108f * age;
            origin.y -= 32f * age / 1.25f;
            float intensity = Ease(0, .14f, age) * (1 - Ease(1.32f, 1.68f, age));
            _properties.SetVector(Pulse, new Vector4(age, intensity, 1, 0));
            Graphics.RenderMesh(_draw, _front, 0, Matrix4x4.TRS(origin, Quaternion.identity,
                new Vector3(radius, 1f, radius)));
        }

        public void Hide()
        {
            if (!_active) return;
            _active = false;
            _burst.Stop();
            _wave.Stop();
            _voice.Stop();
            _whisper.Stop();
            _retreat.Stop();
            _rustle.Stop();
            if (_light) _light.enabled = false;
            _caption.Hide();
        }

        public void Dispose()
        {
            Hide();
            _caption.Dispose();
            if (_front) Object.Destroy(_front);
            if (_crown) Object.Destroy(_crown);
            if (_leaves) Object.Destroy(_leaves);
        }
    }
}
