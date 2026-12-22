using Game.Core;
using Game.Gameplay.Combat;
using Game.Network;
using UnityEngine;

namespace Game.Bootstrap
{
    internal sealed class SessionMusic
    {
        private enum Track { Hub, Forest, Combat, Boss, Story }

        private struct Voice
        {
            public Track Track;
            public AudioHandle Handle;
            public float Weight;
        }

        private readonly CombatAudio _combat = Services.Get<CombatAudio>();
        private readonly IAudioService _audio;
        private readonly AudioClip[] _clips;
        private Voice _first, _second;
        private readonly float[] _areaSeconds = new float[2];
        private bool _forest, _started;
        private float _retry, _storyLevel = .59f;

        internal SessionMusic(IAudioService audio, AudioClip[] clips)
        {
            _audio = audio;
            _clips = clips;
        }

        internal void Present(ICellRoute route, float z, float forestWeight, float elapsed)
        {
            if (AudioListener.pause || _clips == null || _clips.Length < 5) return;
            // 首次按所在区选曲，之后越过区域边界四米才切换，战斗中也更新归属。
            if (route != null)
                _forest = route.CellAt(z + (!_started ? 0f : _forest ? 4f : -4f)) > 0;
            else
                _forest = forestWeight >= (!_started ? .5f : _forest ? .42f : .58f);
            _started = true;
            Track area = _forest ? Track.Forest : Track.Hub;
            Track wanted = elapsed >= 0 ? Track.Story : _combat.InBossFight ? Track.Boss :
                _combat.InCombat ? Track.Combat : area;
            if (!_clips[(int)wanted]) wanted = area;

            float dt = Time.unscaledDeltaTime;
            // 28 秒王的声音和 32.4 秒古龙低语，提前让出对白空间。
            bool speech = elapsed >= 27.3f && elapsed < 34.7f;
            _storyLevel = Mathf.MoveTowards(_storyLevel, speech ? .17f : .59f, dt * (speech ? 1f : .45f));
            bool first = _audio.IsPlaying(_first.Handle);
            bool second = _audio.IsPlaying(_second.Handle);
            if (first) RememberArea(_first.Track, dt);
            if (second) RememberArea(_second.Track, dt);
            if (!first) _first = default;
            if (!second) _second = default;
            if (second && _second.Track == wanted)
                (_first, _second) = (_second, _first);
            else if (!first || _first.Track != wanted)
            {
                if (first && second)
                {
                    // 第三首插入时先让较弱的一路平滑退出，始终只用两个池槽。
                    if (_first.Weight < _second.Weight) (_first, _second) = (_second, _first);
                    Fade(ref _first, 1f, dt * 3f);
                    Fade(ref _second, 0f, dt * 3f);
                    return;
                }
                if (Time.unscaledTime < _retry) return;
                var clip = _clips[(int)wanted];
                if (!clip || clip.length <= 0) return;
                bool story = wanted == Track.Story;
                float offset = story ? elapsed : wanted == area ? _areaSeconds[(int)area] : 0f;
                if (offset >= clip.length) return;
                var handle = _audio.Play(clip, AudioBus.Music, 0f, offset, loop: !story);
                if (!_audio.IsPlaying(handle))
                {
                    _audio.Stop(handle);
                    _retry = Time.unscaledTime + .25f;
                    return;
                }
                if (first) _second = _first;
                _first = new Voice { Track = wanted, Handle = handle };
            }

            float duration = wanted switch
            {
                Track.Story => .85f,
                Track.Boss or Track.Combat => 1.15f,
                _ => 2.6f
            };
            Fade(ref _first, 1f, dt / duration);
            Fade(ref _second, 0f, dt / duration);
        }

        private void RememberArea(Track track, float dt)
        {
            if (track != Track.Hub && track != Track.Forest) return;
            int i = (int)track;
            _areaSeconds[i] = (_areaSeconds[i] + dt) % _clips[i].length;
        }

        private void Fade(ref Voice voice, float goal, float step)
        {
            if (!_audio.IsPlaying(voice.Handle)) return;
            voice.Weight = Mathf.MoveTowards(voice.Weight, goal, step);
            if (voice.Weight <= 0f && goal == 0f)
            {
                _audio.Stop(voice.Handle);
                voice = default;
                return;
            }
            float level = voice.Track == Track.Story ? _storyLevel : .78f;
            _audio.SetGain(voice.Handle, level * Mathf.Sin(voice.Weight * Mathf.PI * .5f));
        }

        internal void Stop()
        {
            _audio.Stop(_first.Handle);
            _audio.Stop(_second.Handle);
            _first = _second = default;
            _areaSeconds[0] = _areaSeconds[1] = 0f;
            _started = false;
            _retry = 0f;
            _storyLevel = .59f;
        }
    }
}
