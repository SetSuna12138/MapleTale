using System;
using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using Log = Game.Foundation.Log;

namespace Game.Network
{
    // Keep Fusion's scene operations alive long enough to drain on disconnect.
    public sealed class CellSceneManager : NetworkSceneManagerDefault
    {
        public const int StartCellIndex = 1;
        public const string NextCellPath = "Assets/_Project/Scenes/Cells/Cell_Forest_02.unity";
        public static readonly SceneRef NextCell = SceneRef.FromPath(NextCellPath);

        private NetworkSceneAsyncOp _lastOperation;
        private bool _closing;

        public CellStreamingState State { get; set; }
        public Func<Vector3, Vector3, bool, bool> WantsNextCell { get; set; }
        public bool IsNextCellReady { get; private set; }
        public float ReadyDelay { get; set; }
        public bool IsDraining => _lastOperation.IsValid && !_lastOperation.IsDone;

        public override NetworkSceneAsyncOp LoadScene(SceneRef sceneRef, NetworkLoadSceneParameters parameters)
        {
            _lastOperation = base.LoadScene(sceneRef, parameters);
            return _lastOperation;
        }

        public override NetworkSceneAsyncOp UnloadScene(SceneRef sceneRef)
        {
            _lastOperation = base.UnloadScene(sceneRef);
            return _lastOperation;
        }

        public override void Shutdown()
        {
            _closing = true;
            IsNextCellReady = false;
            base.Shutdown();
        }

        protected override IEnumerator LoadSceneCoroutine(SceneRef sceneRef, NetworkLoadSceneParameters parameters)
        {
            if (_closing)
                yield break;

            double startedAt = Time.realtimeSinceStartupAsDouble;
            yield return base.LoadSceneCoroutine(sceneRef, parameters);
            if (sceneRef == NextCell && IsNextCellReady)
                Log.Info($"[Cells] B scene and ground ready in {(Time.realtimeSinceStartupAsDouble - startedAt) * 1000:F0} ms");
        }

        protected override IEnumerator UnloadSceneCoroutine(SceneRef sceneRef)
        {
            if (_closing)
                yield break;

            if (sceneRef == NextCell)
                IsNextCellReady = false;

            yield return base.UnloadSceneCoroutine(sceneRef);
        }

        protected override IEnumerator OnSceneLoaded(SceneRef sceneRef, Scene scene, NetworkLoadSceneParameters parameters)
        {
            if (_closing)
                yield break;

            yield return base.OnSceneLoaded(sceneRef, scene, parameters);
            if (_closing || sceneRef != NextCell)
                yield break;

            // Check the far side of the seam, past the end of A's collision.
            IsNextCellReady = scene.GetPhysicsScene().Raycast(new Vector3(0f, 2f, 54f), Vector3.down, out var hit, 3f)
                              && hit.collider.gameObject.scene == scene;
            if (!IsNextCellReady)
                Log.Error("[Cells] B activated without ground collision at the seam.");
        }

        public IEnumerator ClearSessionScenes()
        {
            while (IsDraining)
                yield return null;

            // Addressables releases the scene handle when Unity unloads the scene.
            var next = SceneManager.GetSceneByPath(NextCellPath);
            if (next.isLoaded)
                yield return SceneManager.UnloadSceneAsync(next);

            var start = SceneManager.GetSceneByBuildIndex(StartCellIndex);
            if (start.isLoaded)
                yield return SceneManager.UnloadSceneAsync(start);
        }
    }
}
