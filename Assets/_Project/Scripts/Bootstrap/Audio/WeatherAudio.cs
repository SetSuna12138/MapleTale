using Game.Core;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Bootstrap
{
    internal sealed class WeatherAudio
    {
        // 前两轨是雨幕，其后四轨按 GroundMaterial 排列，最后三雷两风。
        private const int Thunder = 6, Gust = 9;
        private readonly IAudioService _audio;
        private readonly AudioClip[] _clips;
        private readonly PlayerActionBank _ground = Services.Get<PlayerActionBank>();
        private readonly AudioHandle[] _loops = new AudioHandle[Thunder];
        private readonly float[] _gains = new float[Thunder];
        private readonly float[] _retry = new float[Thunder];
        private AudioHandle _thunder, _gust;
        private double _previous = -1;
        private float _probe;
        private int _surface = -1;

        internal WeatherAudio(IAudioService audio, AudioClip[] clips)
        {
            _audio = audio;
            _clips = clips;
        }

        internal void Present(float rain, Vector3 feet, PhysicsScene physics, double seconds,
            uint seed, bool cinematic)
        {
            if (_clips == null || _clips.Length < 11 || AudioListener.pause) return;
            float heavy = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, .82f, rain));
            float wet = Mathf.Sqrt(rain);
            Blend(0, .215f * wet * (1f - heavy), seconds, feet);
            Blend(1, .265f * wet * heavy, seconds, feet);

            if (cinematic || rain < .015f) _surface = -1;
            else if (Time.unscaledTime >= _probe)
            {
                _probe = Time.unscaledTime + .2f;
                var material = _ground.MaterialAt(physics, feet);
                _surface = material.HasValue ? 2 + (int)material.Value : -1;
            }
            for (int i = 2; i < Thunder; i++)
                Blend(i, i == _surface ? .13f * wet : 0f, seconds, feet);

            if (cinematic)
            {
                _audio.Stop(_thunder);
                _audio.Stop(_gust);
            }
            else if (_previous >= 0 && seconds > _previous && seconds - _previous < .75)
            {
                if (rain >= .72f && Due(seconds, 17, seed, out uint roll))
                    Play(ref _thunder, Thunder + (int)(roll % 3), .46f + .17f * rain, roll);
                if (Due(seconds, 13, seed ^ 0x51bc845du, out uint wind) &&
                    (rain > .1f || (wind & 3) == 0))
                    Play(ref _gust, Gust + (int)((wind >> 4) & 1), .19f + .19f * rain, wind);
            }
            _previous = System.Math.Max(_previous, seconds);
        }

        // 每个时间段只选一个触发点，留出段间间隔，不消耗玩法随机数。
        private bool Due(double seconds, int period, uint seed, out uint roll)
        {
            uint window = (uint)(seconds / period);
            unchecked
            {
                roll = seed + window * 0x9e3779b9u;
                roll = (roll ^ (roll >> 16)) * 0x7feb352du;
                roll = (roll ^ (roll >> 15)) * 0x846ca68bu;
                roll ^= roll >> 16;
            }
            double at = window * (double)period + 4 + (period - 8) * ((roll >> 8) / 16777216d);
            return _previous < at && seconds >= at;
        }

        private void Play(ref AudioHandle voice, int index, float gain, uint roll)
        {
            if (_audio.IsPlaying(voice)) return;
            voice = _audio.Play(_clips[index], AudioBus.Ambience, gain,
                pitch: .93f + ((roll >> 8) & 255) * (.14f / 255f));
        }

        private void Blend(int i, float target, double seconds, Vector3 feet)
        {
            bool drops = i >= 2;
            float gain = _gains[i] = Mathf.MoveTowards(_gains[i], target,
                Time.unscaledDeltaTime * (drops ? 1.3f : .8f));
            ref var voice = ref _loops[i];
            if (gain < .001f)
            {
                _audio.Stop(voice);
                voice = default;
                return;
            }
            if (_audio.IsPlaying(voice))
            {
                _audio.SetGain(voice, gain);
                if (drops) _audio.Move(voice, feet);
                return;
            }
            var clip = _clips[i];
            if (!clip || clip.length <= 0 || Time.unscaledTime < _retry[i]) return;
            _retry[i] = Time.unscaledTime + .25f;
            voice = _audio.Play(clip, AudioBus.Ambience, gain, (float)(seconds % clip.length),
                feet, drops ? .45f : 0f, 5f, 16f, loop: true);
        }

        internal void Stop()
        {
            if (_previous < 0) return;
            for (int i = 0; i < _loops.Length; i++)
            {
                _audio.Stop(_loops[i]);
                _loops[i] = default;
                _gains[i] = _retry[i] = 0;
            }
            _audio.Stop(_thunder);
            _audio.Stop(_gust);
            _previous = _surface = -1;
            _probe = 0;
        }
    }
}
