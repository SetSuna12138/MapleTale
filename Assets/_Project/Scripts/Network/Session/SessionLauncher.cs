using System;
using System.Collections;
using System.Globalization;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using Log = Game.Foundation.Log;

namespace Game.Network
{
    public sealed class SessionLauncher : MonoBehaviour
    {
        [SerializeField] private NetworkObject _playerPrefab;
        [SerializeField] private NetworkObject _targetPrefab;
        [SerializeField] private NetworkObject _fieldEncounterPrefab;
        [SerializeField] private Vector3 _targetPosition;
        [SerializeField] private NetworkObject _cellStatePrefab;

        private CellSceneManager _scenes;
        private NetworkEvents _shutdownEvents;
        private TaskCompletionSource<ShutdownReason> _sessionEnded;
        private NetworkRunner _runner;
        private bool _returningToMenu;
        private bool _connected;

        public ICellRoute Route { get; set; }
        public event Action OnCleanupDelayed;
        public string FailureMessage { get; private set; }
        public bool HasRunner => _scenes != null || _returningToMenu;
        public CellStreamingState SessionState => _connected && !_returningToMenu &&
            _runner && _runner.IsRunning && _scenes != null ? _scenes.State : null;
        public Task<ShutdownReason> SessionEnded => _sessionEnded.Task;
        public Task<ShutdownReason> HostAsync(string code) => StartSessionAsync(GameMode.Host, code);
        public Task<ShutdownReason> JoinAsync(string code) => StartSessionAsync(GameMode.Client, code);

        public async Task LeaveAsync()
        {
            if (_connected && !_returningToMenu && _runner != null && _runner.IsRunning)
                await _runner.Shutdown();
        }

        private async Task<ShutdownReason> StartSessionAsync(GameMode mode, string code)
        {
            var character = Game.Core.Services.Get<Game.Core.IAccountService>().Selected;
            if (character == null) return ShutdownReason.Error;
            if (HasRunner)
                return ShutdownReason.AlreadyRunning;

            FailureMessage = null;
            if (Route == null || !Route.IsValid)
            {
                FailureMessage = "Invalid map settings. Check the forest route.";
                return ShutdownReason.Error;
            }

            var sceneObject = new GameObject("Session Cell Scenes");
            sceneObject.transform.SetParent(transform, false);
            _scenes = sceneObject.AddComponent<CellSceneManager>();
            _scenes.InitializeRoute(Route);
            _scenes.OnFailed += OnCellFailed;
            _scenes.ReadyDelay = ReadReadyDelay();
            _sessionEnded = new TaskCompletionSource<ShutdownReason>();

            try
            {
                var preparation = _scenes.PrepareRouteAsync();
                if (await Task.WhenAny(preparation, Task.Delay(TimeSpan.FromSeconds(30))) != preparation)
                {
                    FailureMessage = "Map setup timed out. Host or join again.";
                    BeginCleanup(null, ShutdownReason.Error);
                    return await SessionEnded;
                }

                await preparation;

                var runnerObject = new GameObject("FusionRunner");
                var runner = _runner = runnerObject.AddComponent<NetworkRunner>();
                var spawner = runnerObject.AddComponent<PlayerSpawner>();
                spawner.Initialize(_playerPrefab, Route);
                runner.ProvideInput = true;

                _shutdownEvents = runnerObject.AddComponent<NetworkEvents>();
                _shutdownEvents.OnInput = new NetworkEvents.InputEvent();
                _shutdownEvents.OnReliableData = new NetworkEvents.ReliableDataEvent();
                _shutdownEvents.OnShutdown = new NetworkEvents.ShutdownEvent();
                _shutdownEvents.OnShutdown.AddListener(OnRunnerShutdown);

                var result = await runner.StartGame(new StartGameArgs
                {
                    SceneManager = _scenes,
                    GameMode = mode,
                    ConnectionToken = mode == GameMode.Client ? new Guid(character.Id).ToByteArray() : null,
                    SessionName = code,
                    PlayerCount = Route.Capacity,
                    EnableClientSessionCreation = false
                });

                if (!result.Ok)
                {
                    Log.Error($"[Session] {mode} failed: {result.ShutdownReason}");
                    BeginCleanup(runner, result.ShutdownReason);
                    return await SessionEnded;
                }

                if (mode == GameMode.Host)
                {
                    await runner.LoadScene(_scenes.Cell(0), LoadSceneMode.Additive);
                    if (_returningToMenu || !runner.IsRunning)
                        return await SessionEnded;

                    if (!_scenes.IsReady(0))
                    {
                        _scenes.Fail("Start cell ground not ready.");
                        return await SessionEnded;
                    }

                    // Exercise the first seam before publishing the code. A remains the spawn anchor.
                    double checkStart = Time.realtimeSinceStartupAsDouble;
                    await runner.LoadScene(_scenes.Cell(1), LoadSceneMode.Additive);
                    if (_returningToMenu || !runner.IsRunning || _scenes.HasFailed)
                        return await SessionEnded;
                    if (!_scenes.IsReady(1))
                    {
                        _scenes.Fail("First seam ground not ready.");
                        return await SessionEnded;
                    }

                    await runner.UnloadScene(_scenes.Cell(1));
                    if (_returningToMenu || !runner.IsRunning || _scenes.HasFailed)
                        return await SessionEnded;
                    Log.Info($"[Cells] First seam checked in {(Time.realtimeSinceStartupAsDouble - checkStart) * 1000:F0} ms");

                    runner.Spawn(_cellStatePrefab);
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-m1-arena") >= 0)
                        runner.Spawn(_targetPrefab, _targetPosition, Quaternion.identity);
                    else
                        runner.Spawn(_fieldEncounterPrefab);
                    spawner.EnableSpawning();
                }

                if (_returningToMenu || !runner.IsRunning)
                    return await SessionEnded;

                _connected = true;
                Log.Info($"[Session] {mode} connected: {runner.SessionInfo.Name}");
                return ShutdownReason.Ok;
            }
            catch (Exception exception)
            {
                Log.Error($"[Session] Startup failed: {exception}");
                if (_runner != null && _runner.IsRunning && !_returningToMenu)
                    await _runner.Shutdown(shutdownReason: ShutdownReason.Error);

                if (!_sessionEnded.Task.IsCompleted)
                    BeginCleanup(_runner, ShutdownReason.Error);
                return await SessionEnded;
            }
        }

        private void OnCellFailed(string message)
        {
            FailureMessage = message;
            if (_runner != null && _runner.IsRunning && !_returningToMenu)
                _ = _runner.Shutdown(shutdownReason: ShutdownReason.Error);
        }

        private void OnRunnerShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            if (runner == _runner)
                BeginCleanup(runner, reason);
        }

        private void BeginCleanup(NetworkRunner runner, ShutdownReason reason)
        {
            if (_returningToMenu)
                return;

            _connected = false;
            _returningToMenu = true;
            if (_shutdownEvents != null)
                _shutdownEvents.OnShutdown.RemoveListener(OnRunnerShutdown);
            _shutdownEvents = null;
            StartCoroutine(FinishShutdown(runner, reason));
        }

        private IEnumerator FinishShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            // Fusion may still be inside its shutdown callback.
            yield return null;
            if (runner != null)
                Destroy(runner.gameObject);

            if (_scenes != null)
            {
                _scenes.OnFailed -= OnCellFailed;
                // Do not start another runner while Unity may still activate an old scene.
                var notice = StartCoroutine(ReportSlowCleanup());
                yield return _scenes.ClearSessionScenes();
                StopCoroutine(notice);
                Destroy(_scenes.gameObject);
                _scenes = null;
            }

            _runner = null;
            _returningToMenu = false;
            Log.Info($"[Session] Local Cells cleared ({reason}).");
            _sessionEnded.TrySetResult(reason);
        }

        private IEnumerator ReportSlowCleanup()
        {
            yield return new WaitForSecondsRealtime(10f);
            OnCleanupDelayed?.Invoke();
        }

        private static float ReadReadyDelay()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-cell-ready-delay" &&
                    float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float delay))
                    return Mathf.Clamp(delay, 0f, 30f);
            }

            return 0f;
        }

        private void OnDestroy()
        {
            if (_scenes != null)
                _scenes.OnFailed -= OnCellFailed;
            if (_shutdownEvents != null)
                _shutdownEvents.OnShutdown.RemoveListener(OnRunnerShutdown);
        }
    }
}
