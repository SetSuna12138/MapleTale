using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.UI
{
    internal sealed class DialogueVoicePlayer
    {
        private readonly AudioSource _source;
        private AsyncOperationHandle<AudioClip> _handle;
        private int _version;

        public DialogueVoicePlayer(GameObject owner)
        {
            _source = owner.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0;
        }

        public async void Play(MapleConfig.DialogueConfig.Audio voice)
        {
            Stop();
            if (voice is null) return;
            int version = _version;
            try
            {
                _handle = Addressables.LoadAssetAsync<AudioClip>(voice.Address);
                var clip = await _handle.Task;
                if (version != _version || !_source) return;
                if (clip == null || _handle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException(voice.Address);
                _source.volume = voice.Volume;
                _source.clip = clip;
                _source.Play();
            }
            catch (Exception error)
            {
                if (version != _version) return;
                Stop();
                Debug.LogWarning($"Dialogue audio {voice.Id}: {error.Message}");
            }
        }

        public void Stop()
        {
            _version++;
            if (_source)
            {
                _source.Stop();
                _source.clip = null;
            }
            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = default;
        }
    }
}
