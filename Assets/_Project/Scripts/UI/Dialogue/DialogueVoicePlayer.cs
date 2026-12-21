using System;
using Game.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.UI
{
    internal sealed class DialogueVoicePlayer
    {
        private readonly IAudioService _audio = Services.Get<IAudioService>();
        private readonly GameObject _owner;
        private AudioHandle _playback;
        private AsyncOperationHandle<AudioClip> _handle;
        private int _version;

        public DialogueVoicePlayer(GameObject owner)
        {
            _owner = owner;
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
                if (version != _version) return;
                if (!_owner || !_owner.activeInHierarchy) { Stop(); return; }
                if (clip == null || _handle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException(voice.Address);
                _playback = _audio.Play(clip, AudioBus.Voice, voice.Volume);
            }
            catch (Exception error)
            {
                if (version != _version) return;
                Stop();
                Game.Foundation.Log.Warn($"Dialogue audio {voice.Id}: {error.Message}");
            }
        }

        public void Stop()
        {
            _version++;
            _audio.Stop(_playback);
            _playback = default;
            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = default;
        }
    }
}
