using Game.Core;
using Game.Gameplay.Player;
using Game.World;
using UnityEngine;

namespace Game.Bootstrap
{
    internal sealed class ForestAmbience
    {
        private enum Sound { Birds, Leaves, Stream, Waterfall, Night, Creak }
        private readonly AudioClip[] _clips;
        private readonly IAudioService _audio;
        private readonly PlayerActionBank _surfaces = Services.Get<PlayerActionBank>();
        private readonly int _mask = LayerMask.GetMask("Default", "World");
        private readonly AudioHandle[] _voices = new AudioHandle[6];
        private readonly float[] _gain = new float[5];
        private readonly float[] _retry = new float[5];
        private bool _active;
        private Vector3 _last;
        private float _probe, _distance, _cooldown;
        private int _variant;

        public ForestAmbience(IAudioService audio, AudioClip[] clips)
        {
            _audio = audio;
            _clips = clips;
        }

        internal void Present(RegionalWeather weather, Vector3 feet, PhysicsScene physics,
            Vector3 stream, Vector3 falls, double seconds, bool cinematic)
        {
            if (_clips == null || _clips.Length < 8 || AudioListener.pause) return;
            if (!_active) _last = feet;
            _active = true;
            float forest = weather.ForestWeight;
            float day = weather.Daylight;
            float rain = weather.RainWeight;
            float air = 1f - weather.StillnessWeight;
            float wildlife = air * (.32f + .68f * forest) * (1f - .8f * rain);
            float breeze = .8f + .2f * Mathf.Sin((float)(seconds % 60) * Mathf.PI / 6f);
            Loop(Sound.Birds, day * wildlife * .43f, seconds);
            Loop(Sound.Night, (1f - day) * wildlife * .36f, seconds);
            Loop(Sound.Leaves, air * breeze * (.11f + .22f * forest + .1f * rain), seconds);
            Loop(Sound.Stream, .46f * air, seconds, stream, Vector3.Distance(feet, stream), 36f);
            Loop(Sound.Waterfall, .48f * air, seconds, falls, Vector3.Distance(feet, falls), 68f);
            if (cinematic)
            {
                _last = feet;
                _distance = 0;
                _audio.Stop(_voices[(int)Sound.Creak]);
                return;
            }
            Creak(feet, physics);
        }

        private void Loop(Sound sound, float target, double seconds, Vector3 source = default,
            float distance = 0f, float range = 0f)
        {
            int i = (int)sound;
            bool spatial = range > 0;
            if (spatial) target *= 1f - Mathf.InverseLerp(range * .72f, range, distance);
            float gain = _gain[i] = Mathf.MoveTowards(_gain[i], target, Time.unscaledDeltaTime * .46f);
            ref var voice = ref _voices[i];
            if (gain <= .001f)
            {
                _audio.Stop(voice);
                voice = default;
                return;
            }
            if (_audio.IsPlaying(voice))
            {
                _audio.SetGain(voice, gain);
                if (spatial) _audio.Move(voice, source);
                return;
            }
            var clip = _clips[i];
            if (!clip || clip.length <= 0 || Time.unscaledTime < _retry[i]) return;
            _retry[i] = Time.unscaledTime + .35f;
            voice = _audio.Play(clip, AudioBus.Ambience, gain, (float)(seconds % clip.length),
                source, spatial ? 1f : 0f, 6f, spatial ? range : 40f, loop: true);
        }

        private void Creak(Vector3 feet, PhysicsScene physics)
        {
            float now = Time.unscaledTime;
            if (now < _probe) return;
            _probe = now + .1f;
            Vector3 delta = feet - _last;
            _last = feet;
            delta.y = 0;
            float moved = delta.magnitude;
            if (moved < .035f) return;
            if (moved > 3f || !physics.Raycast(feet + Vector3.up * .35f, Vector3.down,
                    out var hit, .62f, _mask, QueryTriggerInteraction.Ignore) ||
                !_surfaces.IsBridge(hit.collider.transform))
            {
                _distance = 0;
                return;
            }
            _distance += moved;
            if (_distance < 2.3f + _variant * .65f || now < _cooldown) return;
            _distance = 0;
            _cooldown = now + 1.3f;
            _audio.Stop(_voices[(int)Sound.Creak]);
            _voices[(int)Sound.Creak] = _audio.Play(_clips[(int)Sound.Creak + _variant],
                AudioBus.Ambience, .37f, position: hit.point, spatialBlend: .78f,
                minDistance: 4f, maxDistance: 18f);
            _variant = (_variant + 1) % 3;
        }

        internal void Stop()
        {
            if (!_active) return;
            _active = false;
            for (int i = 0; i < _voices.Length; i++) _audio.Stop(_voices[i]);
            System.Array.Clear(_gain, 0, _gain.Length);
            System.Array.Clear(_retry, 0, _retry.Length);
            _distance = _cooldown = _probe = 0;
        }
    }
}
