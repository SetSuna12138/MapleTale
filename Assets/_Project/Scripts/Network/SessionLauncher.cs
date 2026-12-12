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
        [SerializeField] private NetworkObject _doorPrefab;
        [SerializeField] private Vector3 _doorPosition = new(1.96f, 2f, 19.25f);
        [SerializeField] private NetworkObject _targetPrefab;
        [SerializeField] private Vector3 _targetPosition;
        [SerializeField] private NetworkObject _cellStatePrefab;

        private CellSceneManager _scenes;
        private NetworkEvents _shutdownEvents;
        private TaskCompletionSource<ShutdownReason> _sessionEnded;
        private NetworkRunner _runner;
        private bool _returningToMenu;
        private bool _connected;

        public Func<Vector3, Vector3, bool, bool> WantsNextCell { get; set; }
        public bool HasRunner => _scenes != null || _returningToMenu;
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
            if (HasRunner)
                return ShutdownReason.AlreadyRunning;

            var sceneObject = new GameObject("Session Cell Scenes");
            sceneObject.transform.SetParent(transform, false);
            _scenes = sceneObject.AddComponent<CellSceneManager>();
            _scenes.WantsNextCell = WantsNextCell;
            _scenes.ReadyDelay = ReadReadyDelay();
            _sessionEnded = new TaskCompletionSource<ShutdownReason>();

            try
            {
                await _scenes.LoadAddressableScenePathsAsync();
                if (_scenes.GetSceneRef(CellSceneManager.NextCellPath) != CellSceneManager.NextCell)
                    throw new InvalidOperationException("Cell B is missing from the FusionScenes Addressables catalog.");

                var runnerObject = new GameObject("FusionRunner");
                var runner = _runner = runnerObject.AddComponent<NetworkRunner>();
                var spawner = runnerObject.AddComponent<PlayerSpawner>();
                spawner.Initialize(_playerPrefab);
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
                    SessionName = code,
                    PlayerCount = 3,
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
                    await runner.LoadScene(SceneRef.FromIndex(CellSceneManager.StartCellIndex), LoadSceneMode.Additive);
                    if (_returningToMenu || !runner.IsRunning)
                        return await SessionEnded;

                    runner.Spawn(_cellStatePrefab);
                    runner.Spawn(_doorPrefab, _doorPosition, Quaternion.identity);
                    var encounter = runner.Spawn(_targetPrefab, _targetPosition, Quaternion.identity);
                    spawner.EnableSpawning(encounter);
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
                yield return _scenes.ClearSessionScenes();
                Destroy(_scenes.gameObject);
                _scenes = null;
            }

            _runner = null;
            _returningToMenu = false;
            Log.Info($"[Session] Local Cells cleared ({reason}).");
            _sessionEnded.TrySetResult(reason);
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
            if (_shutdownEvents != null)
                _shutdownEvents.OnShutdown.RemoveListener(OnRunnerShutdown);
        }
    }
}

