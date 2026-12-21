using UnityEngine;

namespace Game.Core
{
    public interface IAudioService
    {
        float GetVolume(AudioBus bus);
        void SetVolume(AudioBus bus, float value);
        void ResetVolumes();

        // 片段由调用方持有。未成功播放返回 default，停止或回收后旧句柄失效。
        AudioHandle Play(AudioClip clip, AudioBus bus, float volume = 1f, float offset = 0f,
            Vector3 position = default, float spatialBlend = 0f, float minDistance = 1f,
            float maxDistance = 40f, bool loop = false, float pitch = 1f);
        void SetGain(AudioHandle handle, float volume);
        void Move(AudioHandle handle, Vector3 position);
        void Stop(AudioHandle handle);
        bool IsPlaying(AudioHandle handle);
    }
}
