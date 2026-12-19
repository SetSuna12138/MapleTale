using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using Log = Game.Foundation.Log;

namespace Game.Network
{
    public sealed class CellSceneManager : NetworkSceneManagerDefault
    {
        private const int GroundAttempts = 5;
        private const double OperationTimeout = 30;
        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
        private readonly HashSet<ICellActivity> _activities = new(4);
        private SceneRef[] _cells;
        private bool[] _ready;
        private Scene[] _loadedScenes;
        public Scene LoadedScene(int cell) => _loadedScenes[cell];
        private NetworkSceneAsyncOp _lastOperation;
        private double _operationDeadline;
        private string _failure;
        private bool _closing;

        public event Action<string> OnFailed;
        public event Action<int, bool> OnCellReadinessChanged;
        public ICellRoute Route { get; private set; }
        public CellStreamingState State { get; set; }
        public float ReadyDelay { get; set; }
        public bool IsDraining => _lastOperation.IsValid && !_lastOperation.IsDone;
        public bool HasFailed => _closing || _failure != null;
        public SceneRef Cell(int index) => _cells[index];
        public bool IsReady(int index) => _ready[index];

        public void InitializeRoute(ICellRoute route)
        {
            Route = route;
            _cells = new SceneRef[route.CellCount];
            _ready = new bool[route.CellCount];
            _loadedScenes = new Scene[route.CellCount];
            for (int i = 0; i < _cells.Length; i++)
                _cells[i] = SceneRef.FromPath(route.ScenePath(i));
        }

        public async Task PrepareRouteAsync()
        {
            await LoadAddressableScenePathsAsync();
            if (_closing)
                return;

            for (int i = 0; i < _cells.Length; i++)
                if (GetSceneRef(Route.ScenePath(i)) != Cell(i))
                    throw new InvalidOperationException($"Missing FusionScenes entry for {Route.ScenePath(i)}.");
        }

        public void RegisterActivity(ICellActivity activity) => _activities.Add(activity);
        public void UnregisterActivity(ICellActivity activity) => _activities.Remove(activity);

        internal bool HasActivity(int cell)
        {
            foreach (var activity in _activities)
                if (activity.RetainedCell >= cell)
                    return true;
            return false;
        }

        public float LimitZ(float previous, float desired)
        {
            int open = State != null ? State.OpenThrough : 0;
            for (int cell = 1; cell <= open; cell++)
                if (!_ready[cell])
                    return Route.LimitZ(cell - 1, previous, desired);

            return Route.LimitZ(open, previous, desired);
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

        // Fusion can suspend simulation during scene loading. The timeout must run outside ticks.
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
            if (HasFailed)
                return;

            Log.Warn($"[Cells] {detail}");
            _failure = "Map loading failed. Host or join again.";
        }

        public override void Shutdown()
        {
            _closing = true;
            _activities.Clear();
            base.Shutdown();
        }

        protected override IEnumerator LoadSceneCoroutine(SceneRef sceneRef, NetworkLoadSceneParameters parameters)
        {
            if (_closing)
                yield break;

            double start = Time.realtimeSinceStartupAsDouble;
            yield return CellProfiling.MeasureSteps(base.LoadSceneCoroutine(sceneRef, parameters), CellProfiling.LoadStep);
            int cell = Array.IndexOf(_cells, sceneRef);
            if (cell >= 0 && _ready[cell])
                Log.Info($"[Cells] {cell} ground ready in {(Time.realtimeSinceStartupAsDouble - start) * 1000:F0} ms");
        }

        protected override IEnumerator UnloadSceneCoroutine(SceneRef sceneRef)
        {
            if (_closing)
                yield break;

            int cell = Array.IndexOf(_cells, sceneRef);
            if (cell >= 0)
                SetReady(cell, false);

            yield return CellProfiling.MeasureSteps(base.UnloadSceneCoroutine(sceneRef), CellProfiling.UnloadStep);
        }

        protected override IEnumerator OnSceneLoaded(SceneRef sceneRef, Scene scene, NetworkLoadSceneParameters parameters)
        {
            if (_closing)
                yield break;

            yield return CellProfiling.MeasureSteps(base.OnSceneLoaded(sceneRef, scene, parameters), CellProfiling.Register);
            int cell = Array.IndexOf(_cells, sceneRef);
            if (_closing || cell < 0)
                yield break;

            for (int attempt = 0; attempt < GroundAttempts && !_closing; attempt++)
            {
                bool valid;
                using (CellProfiling.Ground.Auto())
                    valid = scene.isLoaded && Route.HasLandingGround(cell, scene, _groundHits);
                if (valid)
                {
                    _loadedScenes[cell] = scene;
                    SetReady(cell, true);
                    yield break;
                }
                yield return null;
            }

            Fail($"Ground collision missing in cell {cell} after scene activation.");
        }

        private void SetReady(int cell, bool ready)
        {
            if (!ready) _loadedScenes[cell] = default;
            _ready[cell] = ready;
            using (CellProfiling.Objects.Auto())
                OnCellReadinessChanged?.Invoke(cell, ready);
        }

        public IEnumerator ClearSessionScenes()
        {
            _closing = true;
            while (IsDraining)
                yield return null;

            for (int cell = _cells.Length - 1; cell >= 0; cell--)
            {
                var scene = SceneManager.GetSceneByPath(Route.ScenePath(cell));
                if (scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
