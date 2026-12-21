using Game.Gameplay.Dialogue;
using Game.Gameplay.Player;
using Game.UI;
using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Attributes;
using Log = Game.Foundation.Log;
using Game.Network;
using Game.World;
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Bootstrap
{
    public sealed class SessionMenu : MonoBehaviour
    {
        [SerializeField] private ForestCellSeam _route;
        [SerializeField] private SessionLauncher _launcher;
        [SerializeField] private Mesh _dragonHead;
        [SerializeField] private Material _dragonSkin;
        [SerializeField] private AudioClip _heartbeat;
        [SerializeField] private AudioClip _dragonBreath;
        [SerializeField] private AudioClip _dragonGrowl;
        [SerializeField] private AudioClip _bridgeShake;
        [SerializeField] private AudioClip _dragonCharge;
        private BridgeDragon _dragon;
        [SerializeField] private Material _forestWard;
        [SerializeField] private AudioClip _treeBurst;
        [SerializeField] private AudioClip _shockwave;
        [SerializeField] private AudioClip _kingVoice;
        [SerializeField] private AudioClip _dragonWhisper;
        [SerializeField] private AudioClip _dragonRetreat;
        [SerializeField] private AudioClip _goldenLeaves;
        [SerializeField] private Font _captionFont;
        private ForestWard _ward;
        [SerializeField] private bool _useChineseStatus;
        [SerializeField] private UnityEvent<string> _onStatusChanged = new();
        [SerializeField] private UnityEvent<bool> _onBusyChanged = new();
        [SerializeField] private UnityEvent<bool> _onConnectedChanged = new();

        private SessionRedDotProvider _sessionDots;
        private readonly Game.Gameplay.BridgeSequenceController _bridge = new();

        private void StopNotifications()
        {
            if (Services.TryGet<Game.Gameplay.Combat.CombatAudio>(out var combat)) combat.StopAll();
            if (Services.TryGet<UISounds>(out var sounds)) sounds.ClearRequest();
            Services.Unregister<RoomChat>();
            Services.Unregister<PartyRoster>();
            _sessionDots?.Dispose();
            _sessionDots = null;
            Services.Unregister<SessionRedDotProvider>();
            Services.Unregister<QuestSnapshot>();
        }

        private void OnDestroy()
        {
            _ward?.Dispose();
            if (_sessionDots != null) StopNotifications();
        }

        private bool _waitingForConfig;
        private string _joinCode = string.Empty;
        private void Awake()
        {
            _launcher.Route = _route;
            _ward = new ForestWard(transform, _forestWard, _treeBurst, _shockwave, _kingVoice, _captionFont,
                _dragonWhisper, _dragonRetreat, _goldenLeaves);
            _dragon = new BridgeDragon(transform, _dragonHead, _dragonSkin, _heartbeat, _dragonBreath,
                _dragonGrowl, _bridgeShake, _dragonCharge);
            var weather = GetComponentInChildren<SessionWeather>(true);
            if (weather)
            {
                weather.Bridge = _bridge;
                weather.Route = _route;
            }
            var menu = GetComponent<EntryMenuView>();
            if (menu && !menu.TryGetComponent<AccountEntryView>(out _))
                menu.gameObject.AddComponent<AccountEntryView>();
        }
        private void OnEnable() => _launcher.OnCleanupDelayed += OnCleanupDelayed;
        private void LateUpdate()
        {
            _bridge.Present(_launcher ? _launcher.SessionState : null, gameObject);
            _dragon.Present(_bridge);
            _ward.Present(_bridge);
        }

        private void OnDisable()
        {
            _bridge.Restore();
            _dragon?.Hide();
            _ward?.Hide();
            if (_launcher) _launcher.OnCleanupDelayed -= OnCleanupDelayed;
        }
        private void OnCleanupDelayed() =>
            ShowStatus("Map cleanup is taking longer than expected. Please wait or restart.", "地图清理时间较长，请稍候。");
        public void SetJoinCode(string value) => _joinCode = value;
        public void Host() => StartSession(true);
        public void Join() => StartSession(false);
        public async void Leave()
        {
            _onBusyChanged.Invoke(true);
            await _launcher.LeaveAsync();
            if (this != null)
                _onBusyChanged.Invoke(_launcher.HasRunner);
        }

        private async void StartSession(bool isHost)
        {
            if (Services.Get<IAccountService>().Selected == null) return;
            if (_waitingForConfig || _launcher.HasRunner)
            {
                return;
            }

            var code = isHost
                ? Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
                : _joinCode.Trim().ToUpperInvariant();

            if (code.Length == 0)
            {
                ShowStatus("Enter a join code.", "请输入加入码。");
                return;
            }

            _waitingForConfig = true;
            _onBusyChanged.Invoke(true);
            try
            {
                var config = Services.Get<IConfigService>();
                if (!config.IsReady)
                    ShowStatus("Loading configuration...", "正在加载配置…");
                // Let the entry curtain render before synchronous setup work.
                await Awaitable.NextFrameAsync();
                if (!this) return;
                await config.InitializeAsync();
            }
            catch (Exception error)
            {
                if (this != null)
                {
                    Log.Error($"[Config] {error}");
                    ShowStatus("Configuration failed. Try again.", "配置加载失败，请重试。");
                    _onBusyChanged.Invoke(false);
                }
                return;
            }
            finally
            {
                _waitingForConfig = false;
            }
            if (this == null)
                return;

            if (isHost)
                ShowStatus("Starting host...", "正在创建房间…");
            else
                ShowStatus("Joining...", "正在加入房间…");

            var stats = new CharacterStats(Services.Get<IConfigService>().Tables.TbCharacter);
            Services.Register(stats);
            var inventory = new InventoryService(Services.Get<IConfigService>());
            Services.Register<IInventoryService>(inventory);
            var quests = new QuestSnapshot();
            Services.Register(quests);
            Services.Register(new RoomChat());
            Services.Register(new PartyRoster());
            var hud = transform.Find("Session Panel/Main HUD - Placeholder");
            if (hud && !hud.TryGetComponent<PartyStatusView>(out _))
                hud.gameObject.AddComponent<PartyStatusView>();
            foreach (var child in GetComponentsInChildren<RectTransform>(true))
            {
                if (child.name != "05 Chat") continue;
                if (!child.TryGetComponent<RoomChatView>(out _))
                    child.gameObject.AddComponent<RoomChatView>();
                break;
            }
            _sessionDots = new SessionRedDotProvider(Services.Get<IRedDotService>(),
                Services.Get<IConfigService>(), stats, quests, inventory);
            Services.Register(_sessionDots);
            var reason = isHost
                ? await _launcher.HostAsync(code)
                : await _launcher.JoinAsync(code);
            if (this == null)
                return;

            if (reason == ShutdownReason.Ok)
            {
                _onStatusChanged.Invoke(code);
                if (!TryGetComponent<Game.UI.GameplayCursor>(out var cursor))
                    cursor = gameObject.AddComponent<Game.UI.GameplayCursor>();
                cursor.enabled = true;
                _onConnectedChanged.Invoke(true);
                _onBusyChanged.Invoke(false);
                var shutdownReason = await _launcher.SessionEnded;
                if (this != null)
                {
                    cursor.enabled = false;
                    _onConnectedChanged.Invoke(false);
                    StopNotifications();
                    Services.Unregister<IInventoryService>();
                    Services.Unregister<CharacterStats>();
                    _onBusyChanged.Invoke(false);
                    var message = _launcher.FailureMessage;
                    ShowStatus(message ?? $"Session ended ({shutdownReason}). Enter a new join code.",
                        message ?? $"房间已结束（{shutdownReason}）。");
                }
                return;
            }

            StopNotifications();
            Services.Unregister<IInventoryService>();
            Services.Unregister<CharacterStats>();
            _onBusyChanged.Invoke(false);
            if (!isHost && (reason == ShutdownReason.GameNotFound ||
                reason == ShutdownReason.GameClosed))
            {
                ShowStatus("Room unavailable. Enter a new join code.", "找不到房间，请检查加入码。");
                return;
            }
            var failure = _launcher.FailureMessage;
            ShowStatus(failure ?? $"{(isHost ? "Host" : "Join")} failed: {reason}",
                failure ?? $"{(isHost ? "创建房间失败" : "加入房间失败")}（{reason}）");
        }

        private void ShowStatus(string english, string chinese) =>
            _onStatusChanged.Invoke(_useChineseStatus ? chinese : english);
    }
}
