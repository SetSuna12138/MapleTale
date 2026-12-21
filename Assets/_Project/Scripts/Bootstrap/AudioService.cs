using Game.Core;
using Game.Foundation;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Bootstrap
{
    internal sealed class AudioService : IAudioService
    {
        private const string Prefix = "MapleTale.Audio.v1.";
        private static readonly float[] Defaults = { 1f, .45f, .65f, .85f, .75f, .60f, .90f, .90f };
        // Unity 优先级数值越小越重要。池满时只替换同级或更低级的非循环声。
        private static readonly int[] Priorities = { 0, 48, 200, 96, 144, 64, 16, 32 };
        private readonly AudioMixer _mixer;
        private readonly AudioMixerGroup[] _groups = new AudioMixerGroup[Defaults.Length];
        private readonly float[] _volumes = new float[Defaults.Length];
        private readonly string[] _keys = new string[Defaults.Length];
        private readonly string[] _parameters = new string[Defaults.Length];
        private readonly Slot[] _slots = new Slot[24];
        private ulong _generation;
        private bool _routed, _dirty;
        private float _saveAt;

        private struct Slot
        {
            public AudioSource Source;
            public ulong Generation;
            public AudioBus Bus;
            public float Gain;
        }

        public AudioService(Transform owner, AudioMixer mixer)
        {
            _mixer = mixer;
            for (int i = 0; i < Defaults.Length; i++)
            {
                string name = ((AudioBus)i).ToString();
                _keys[i] = Prefix + name;
                _parameters[i] = name + "Volume";
                float initial = i == 0 ? PlayerPrefs.GetFloat("MapleTale.Settings.Volume", 1f) : Defaults[i];
                _volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(_keys[i], initial));
                if (i == 0 && !PlayerPrefs.HasKey(_keys[i]) && PlayerPrefs.HasKey("MapleTale.Settings.Volume"))
                {
                    PlayerPrefs.SetFloat(_keys[i], _volumes[i]);
                    _dirty = true;
                }
                if (!_mixer) continue;
                foreach (var group in _mixer.FindMatchingGroups(name))
                    if (group.name == name) _groups[i] = group;
            }

            var pool = new GameObject("Audio Pool").transform;
            pool.SetParent(owner, false);
            for (int i = 0; i < _slots.Length; i++)
            {
                var go = new GameObject($"Source {i:00}");
                go.transform.SetParent(pool, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                _slots[i].Source = source;
            }
        }

        // 混音器初始化完成后再写暴露参数。缺少分组时整池改用本地增益，避免重复衰减。
        public void ApplyMixer()
        {
            _routed = _mixer != null;
            for (int i = 0; i < _groups.Length && _routed; i++)
                _routed = _groups[i] && WriteParameter(i);
            if (!_routed) Log.Warn("[Audio] Missing mixer group or parameter. Using source gain.");
            Refresh();
        }

        private bool WriteParameter(int i) =>
            _mixer.SetFloat(_parameters[i], 20f * Mathf.Log10(Mathf.Max(.0001f, _volumes[i])));

        public float GetVolume(AudioBus bus) => _volumes[(int)bus];

        public void SetVolume(AudioBus bus, float value)
        {
            int i = (int)bus;
            value = Mathf.Clamp01(value);
            if (_volumes[i] == value) return;
            _volumes[i] = value;
            PlayerPrefs.SetFloat(_keys[i], value);
            _dirty = true;
            _saveAt = Time.unscaledTime + .5f;
            if (_routed && !WriteParameter(i)) _routed = false;
            Refresh();
        }

        public void ResetVolumes()
        {
            for (int i = 0; i < Defaults.Length; i++) SetVolume((AudioBus)i, Defaults[i]);
            Save();
        }

        public void Save()
        {
            if (!_dirty) return;
            PlayerPrefs.Save();
            _dirty = false;
        }

        private void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Generation != 0) Route(ref _slots[i]);
        }

        private void Route(ref Slot slot)
        {
            var group = _routed ? _groups[(int)slot.Bus] : null;
            if (slot.Source.outputAudioMixerGroup != group) slot.Source.outputAudioMixerGroup = group;
            ApplyGain(ref slot);
        }

        private void ApplyGain(ref Slot slot)
        {
            float gain = _volumes[0] * _volumes[(int)slot.Bus];
            slot.Source.volume = slot.Gain * (_routed && gain > 0f ? 1f : gain);
        }

        public AudioHandle Play(AudioClip clip, AudioBus bus, float volume = 1f, float offset = 0f,
            Vector3 position = default, float spatialBlend = 0f, float minDistance = 1f,
            float maxDistance = 40f, bool loop = false, float pitch = 1f)
        {
            if (!clip || bus == AudioBus.Master || offset >= clip.length || clip.samples <= 0) return default;
            int priority = Priorities[(int)bus];
            int index = SelectSlot(priority, loop);
            if (index < 0) return default;
            ref var slot = ref _slots[index];
            if (slot.Generation != 0) Release(ref slot);
            slot.Generation = ++_generation;
            slot.Bus = bus;
            slot.Gain = Mathf.Clamp01(volume);
            var source = slot.Source;
            source.clip = clip;
            source.loop = loop;
            source.pitch = Mathf.Clamp(pitch, .5f, 2f);
            source.priority = priority;
            source.spatialBlend = Mathf.Clamp01(spatialBlend);
            source.minDistance = Mathf.Max(.01f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance, maxDistance);
            source.transform.position = position;
            Route(ref slot);
            source.timeSamples = Mathf.Clamp((int)(offset * clip.frequency), 0, clip.samples - 1);
            source.Play();
            return new AudioHandle(index, slot.Generation);
        }

        private int SelectSlot(int priority, bool loop)
        {
            int pick = -1;
            // 循环声不能占满池，给短音效和台词留四路。
            int limit = loop ? _slots.Length - 4 : _slots.Length;
            for (int i = 0; i < limit; i++)
            {
                ref var slot = ref _slots[i];
                if (slot.Generation == 0) return i;
                if (slot.Source.loop || slot.Source.priority < priority) continue;
                if (pick < 0 || slot.Source.priority > _slots[pick].Source.priority ||
                    (slot.Source.priority == _slots[pick].Source.priority &&
                     slot.Generation < _slots[pick].Generation)) pick = i;
            }
            return pick;
        }

        public void Tick()
        {
            if (_dirty && Time.unscaledTime >= _saveAt) Save();
            if (AudioListener.pause) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                ref var slot = ref _slots[i];
                if (slot.Generation != 0 && !slot.Source.isPlaying) Release(ref slot);
            }
        }

        private bool Owns(AudioHandle handle) => handle.Generation != 0 &&
            (uint)handle.Slot < _slots.Length && _slots[handle.Slot].Generation == handle.Generation &&
            _slots[handle.Slot].Source;

        public bool IsPlaying(AudioHandle handle) => Owns(handle) && _slots[handle.Slot].Source.isPlaying;

        public void SetGain(AudioHandle handle, float volume)
        {
            if (!Owns(handle)) return;
            ref var slot = ref _slots[handle.Slot];
            slot.Gain = Mathf.Clamp01(volume);
            ApplyGain(ref slot);
        }

        public void Move(AudioHandle handle, Vector3 position)
        {
            if (Owns(handle)) _slots[handle.Slot].Source.transform.position = position;
        }

        public void Stop(AudioHandle handle)
        {
            if (Owns(handle)) Release(ref _slots[handle.Slot]);
        }

        private static void Release(ref Slot slot)
        {
            slot.Source.Stop();
            slot.Source.clip = null;
            slot.Source.outputAudioMixerGroup = null;
            slot.Generation = 0;
        }
    }
}
