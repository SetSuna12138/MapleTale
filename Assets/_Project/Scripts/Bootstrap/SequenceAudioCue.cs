using Game.Core;
using UnityEngine;

namespace Game.Bootstrap
{
    // 每条演出音轨只保留当前片段的播放句柄，跳过晚加入之前已结束的声音。
    internal sealed class SequenceAudioCue
    {
        private readonly IAudioService _audio = Services.Get<IAudioService>();
        private readonly AudioClip _clip;
        private readonly AudioBus _bus;
        private readonly float[] _times;
        private readonly float _volume, _spatial, _near, _far;
        private AudioHandle _handle;
        private int _index = -1;

        public SequenceAudioCue(AudioClip clip, float[] times, float volume, AudioBus bus = AudioBus.Cinematic,
            float spatial = 0f, float near = 7f, float far = 38f)
        {
            _clip = clip;
            _times = times;
            _volume = volume;
            _bus = bus;
            _spatial = spatial;
            _near = near;
            _far = far;
        }

        public void Present(float time, Vector3 position = default, float envelope = 1f)
        {
            int next = _index;
            while (next + 1 < _times.Length && _times[next + 1] <= time) next++;
            if (next < 0) return;
            float offset = time - _times[next];
            if (next != _index)
            {
                _index = next;
                _audio.Stop(_handle);
                _handle = _audio.Play(_clip, _bus, _volume * envelope, offset, position, _spatial, _near, _far);
            }
            else if (_audio.IsPlaying(_handle))
            {
                if (_spatial > 0f) _audio.Move(_handle, position);
                _audio.SetGain(_handle, _volume * envelope);
            }
        }

        public void Stop()
        {
            if (_index < 0) return;
            _audio.Stop(_handle);
            _handle = default;
            _index = -1;
        }
    }
}
