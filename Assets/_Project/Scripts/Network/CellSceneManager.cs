using System;
using System.Collections;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Log = Game.Foundation.Log;

namespace Game.Network
{
    public sealed class CellSceneManager : NetworkSceneManagerDefault
    {
        private const int GroundAttempts = 5;
        private const double OperationTimeout = 30;
        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
        private AsyncOperationHandle _warmBundles;
        private NetworkSceneAsyncOp _lastOperation;
        private double _operationDeadline;
        private string _failure;
        private bool _closing;

        public event Action<string> OnFailed;
        public ICellRoute Route { get; private set; }
        public SceneRef NextCell { get; private set; }
        public CellStreamingState State { get; set; }
        public bool IsNextCellReady { get; private set; }
        public float ReadyDelay { get; set; }
        public bool IsDraining => _lastOperation.IsValid && !_lastOperation.IsDone;

        public void InitializeRoute(ICellRoute route)
        {
            Route = route;
            NextCell = SceneRef.FromPath(route.NextCellPath);
        }

        public async Task PrepareRouteAsync()
        {
            await LoadAddressableScenePathsAsync();
            if (_closing)
                return;
            if (GetSceneRef(Route.NextCellPath) != NextCell)
                throw new InvalidOperationException("Cell B is missing from the FusionScenes catalog.");

            // Warm the local bundle provider before play. Fusion still owns all scene loads.
            var locations = Addressables.LoadResourceLocationsAsync(Route.NextCellPath, typeof(SceneInstance));
            try
            {
                var scenes = await locations.Task;
                if (_closing)
                    return;
                if (locations.Status != AsyncOperationStatus.Succeeded || scenes.Count != 1)
                    throw new InvalidOperationException("Expected a single address for Cell B.");
                if (!scenes[0].HasDependencies)
                    return;

                _warmBundles = Addressables.LoadAssetsAsync<IAssetBundleResource>(scenes[0].Dependencies, null);
                await _warmBundles.Task;
                if (!_closing && _warmBundles.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException("Cell B dependencies could not be loaded.");
            }
            finally
            {
                Addressables.Release(locations);
            }
        }

        private void ReleaseWarmBundles()
        {
            if (_warmBundles.IsValid())
                Addressables.Release(_warmBundles);
            _warmBundles = default;
        }

        private void OnDestroy()
        {
            _closing = true;
            ReleaseWarmBundles();
        }

        public override NetworkSceneAsyncOp LoadScene(SceneRef sceneRef, NetworkLoadSceneParameters parameters)
        {
            _operationDeadline = Time.realtimeSinceStartupAsDouble + OperationTimeout;
            _lastOperation = base.LoadScene(sceneRef, parameters);
            return _lastOperation;
        }

        public override NetworkSceneAsyncOp UnloadScene(SceneRef sceneRef)
        {
            _operationDeadline = Time.realtimeSinceStartupAsDouble + OperationTimeout;
            _lastOperation = base.UnloadScene(sceneRef);
            return _lastOperation;
        }

        // A scene operation can suspend simulation. Keep its timeout outside the tick loop.
        private void Update()
        {
            if (_closing)
                return;

            if (_lastOperation.IsValid && _operationDeadline > 0)
            {
                if (_lastOperation.IsDone)
                {
                    _operationDeadline = 0;
                    if (_lastOperation.Error != null)
                        Fail($"Scene operation failed: {_lastOperation.Error}");
                }
                else if (Time.realtimeSinceStartupAsDouble >= _operationDeadline)
                    Fail("Scene operation timed out.");
            }

            if (_failure == null)
                return;

            _closing = true;
            OnFailed?.Invoke(_failure);
        }

        internal void Fail(string detail)
        {
            if (_closing || _failure != null)
                return;

            Log.Warn($"[Cells] {detail}");
            IsNextCellReady = false;
            _failure = "Map loading failed. Host or join again.";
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

            // The scene now holds its own references. Unloads can evict the bundles as usual.
            ReleaseWarmBundles();
            for (int attempt = 0; attempt < GroundAttempts && !_closing; attempt++)
            {
                if (scene.isLoaded && Route.HasLandingGround(scene, _groundHits))
                {
                    IsNextCellReady = true;
                    yield break;
                }

                yield return null;
            }

            Fail("Ground collision missing after scene activation.");
        }

        public IEnumerator ClearSessionScenes()
        {
            _closing = true;
            ReleaseWarmBundles();
            while (IsDraining)
                yield return null;

            var next = SceneManager.GetSceneByPath(Route.NextCellPath);
            if (next.isLoaded)
                yield return SceneManager.UnloadSceneAsync(next);

            var start = SceneManager.GetSceneByBuildIndex(Route.StartCellIndex);
            if (start.isLoaded)
                yield return SceneManager.UnloadSceneAsync(start);
        }
    }
}
