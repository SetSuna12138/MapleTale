using System.Collections;
using System.Collections.Generic;
using Game.Foundation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Bootstrap
{
    public sealed class GpuBaselineProbe : MonoBehaviour
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        private IEnumerator Start()
        {
            while (!SceneManager.GetSceneByName("Cell_Forest_01").isLoaded)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(5f);

            var timings = new FrameTiming[1];
            var samples = new List<double>(2048);
            ulong lastTimestamp = 0;
            var endTime = Time.realtimeSinceStartupAsDouble + 30.0;

            while (Time.realtimeSinceStartupAsDouble < endTime)
            {
                FrameTimingManager.CaptureFrameTimings();

                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    var timing = timings[0];
                    if (timing.frameStartTimestamp > lastTimestamp && timing.gpuFrameTime > 0)
                    {
                        lastTimestamp = timing.frameStartTimestamp;
                        samples.Add(timing.gpuFrameTime);
                    }
                }

                yield return null;
            }

            if (samples.Count == 0)
            {
                Log.Warn("[M0 GPU] No valid GPU timing samples.");
                yield break;
            }

            samples.Sort();
            var p50 = samples[Mathf.CeilToInt(samples.Count * 0.50f) - 1];
            var p95 = samples[Mathf.CeilToInt(samples.Count * 0.95f) - 1];
            var max = samples[samples.Count - 1];
            Log.Info($"[M0 GPU] samples={samples.Count}, p50={p50:F3} ms, p95={p95:F3} ms, max={max:F3} ms");
        }
#endif
    }
}