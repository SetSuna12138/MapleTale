using Game.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Bootstrap
{
    internal sealed class BridgeDragon
    {
        private static readonly int Eye = Shader.PropertyToID("_Eye");
        private static readonly int Veil = Shader.PropertyToID("_Veil");
        private static readonly int Threat = Shader.PropertyToID("_Threat");
        private static readonly float[] Growls = { 14f }, Shakes = { 17.5f }, Charges = { 20f };
        private readonly SequenceAudioCue _growl, _shake, _charge;
        private readonly Light _throatLight;
        private static readonly float[] Beats = { 6.35f, 7.95f, 9.32f, 10.51f, 11.55f, 12.46f, 13.3f, 14.1f, 15.15f, 16.48f };
        private static readonly float[] Breaths = { 7.45f, 14.2f, 21.1f, 28.4f };
        private readonly SequenceAudioCue _heart, _breath;
        private readonly Mesh _mesh;
        private readonly MaterialPropertyBlock _properties = new();
        private RenderParams _draw;

        public BridgeDragon(Transform parent, Mesh mesh, Material skin, AudioClip heartbeat, AudioClip breath,
            AudioClip growl, AudioClip shake, AudioClip charge)
        {
            _mesh = mesh;
            if (skin)
                _draw = new RenderParams(skin)
                {
                    matProps = _properties,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    lightProbeUsage = LightProbeUsage.Off
                };
            _heart = new SequenceAudioCue(heartbeat, Beats, .62f);
            _breath = new SequenceAudioCue(breath, Breaths, .85f, spatial: 1f);
            _growl = new SequenceAudioCue(growl, Growls, .74f, spatial: 1f);
            _shake = new SequenceAudioCue(shake, Shakes, .67f, spatial: 1f);
            _charge = new SequenceAudioCue(charge, Charges, .72f, spatial: 1f);
            var throat = new GameObject("Dragon Throat Light");
            throat.transform.SetParent(parent, false);
            _throatLight = throat.AddComponent<Light>();
            _throatLight.enabled = false;
            _throatLight.type = LightType.Point;
            _throatLight.shadows = LightShadows.None;
            _throatLight.range = 10f;
            _throatLight.color = new Color(1f, .19f, .045f);
        }

        private static float Ease(float a, float b, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        public void Present(BridgeSequenceController bridge)
        {
            float t = bridge.Elapsed;
            if (t < 6f || t >= 37.85f) { Hide(); return; }
            float breathGain = (1f - Ease(32f, 35f, t)) * (1f - .8f * Ease(27f, 28f, t)) *
                (1f - .76f * Ease(13.5f, 14.2f, t) * (1f - Ease(25f, 27f, t)));
            _heart.Present(t, envelope: 1f - Ease(14f, 17.2f, t));
            _shake.Present(t, bridge.GazeTarget - Vector3.up * 1.55f);
            float reveal = Ease(6.2f, 9.2f, t) * (1f - Ease(36.35f, 37.85f, t));
            float opening = Ease(8.2f, 11.8f, t) * (1f - Ease(35.8f, 37.2f, t));
            float focus = Ease(11.3f, 12.65f, t);
            float cycle = 0f;
            for (int i = 0; i < Breaths.Length && t >= Breaths[i]; i++) cycle = t - Breaths[i];
            float lift = Ease(0f, 2.15f, cycle) - Ease(2.35f, 5.6f, cycle);
            var center = bridge.DragonEye + Vector3.up * (.105f * lift - 2.6f * (1f - reveal));
            float reach = bridge.Reach;
            float charge = bridge.Charge;
            float recoil = Ease(17.5f, 17.93f, t) * (1f - Ease(17.93f, 19.6f, t));
            center += new Vector3(.42f * recoil, .85f * charge, 0f);
            float repel = bridge.Repel;
            opening *= 1f - .88f * Ease(27.23f, 27.37f, t) * (1f - Ease(27.46f, 28.32f, t));
            float turn = bridge.Withdraw;
            var facing = Quaternion.Euler(-4f * reach + 9f * repel + 16f * turn,
                -135f + 53f * reach - 16f * repel + 32f * turn,
                -12f * reach - 7f * charge + 3f * recoil - 14f * repel + 23f * turn);
            var muzzle = center + facing * new Vector3(-7f, -4f, -.8f);
            _growl.Present(t, muzzle);
            _charge.Present(t, muzzle);
            _breath.Present(t, muzzle, breathGain);
            if (!_mesh || !_draw.material || reveal <= 0f) return;
            _throatLight.transform.position = muzzle;
            _throatLight.enabled = charge > .001f;
            _throatLight.intensity = charge * charge * (10f + 2f * Mathf.Sin(6.4f * t));
            var gaze = Quaternion.Inverse(facing) * (bridge.GazeTarget - center).normalized;
            // 受震后视线偏向树冠，再快速回扫并收成窄缝。
            float avert = Ease(27.38f, 28.5f, t) * (1f - Ease(32.18f, 32.62f, t));
            gaze = Vector3.Lerp(gaze, new Vector3(.78f, .66f, 0f), avert);
            focus *= 1f - .78f * avert;
            opening *= 1f - .44f * Ease(31.7f, 32.16f, t) * (1f - Ease(32.22f, 32.75f, t));
            _properties.SetVector(Threat, new Vector4(reach, charge, t, recoil + repel));
            _properties.SetVector(Eye, new Vector4(opening, focus,
                Mathf.Lerp(-.18f, gaze.x * .42f, focus), Mathf.Lerp(.13f, gaze.y * .37f, focus)));
            _properties.SetFloat(Veil, reveal);
            Graphics.RenderMesh(_draw, _mesh, 0, Matrix4x4.TRS(center, facing, Vector3.one));
        }

        public void Hide()
        {
            if (_throatLight && _throatLight.enabled) _throatLight.enabled = false;
            _heart.Stop();
            _breath.Stop();
            _growl.Stop();
            _shake.Stop();
            _charge.Stop();
        }
    }
}
