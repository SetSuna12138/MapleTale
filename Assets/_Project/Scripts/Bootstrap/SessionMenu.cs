using Fusion;
using Game.Network;
using Game.World;
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Bootstrap
{
    public sealed class SessionMenu : MonoBehaviour
    {
        [SerializeField] private SessionLauncher _launcher;
        [SerializeField] private UnityEvent<string> _onStatusChanged = new();

        private string _joinCode = string.Empty;
        private void Awake() => _launcher.WantsNextCell = ForestCellSeam.WantsNextCell;
        public void SetJoinCode(string value) => _joinCode = value;
        public void Host() => StartSession(true);
        public void Join() => StartSession(false);
        public async void Leave() => await _launcher.LeaveAsync();

        private async void StartSession(bool isHost)
        {
            if (_launcher.HasRunner)
            {
                return;
            }

            var code = isHost
                ? Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
                : _joinCode.Trim().ToUpperInvariant();

            if (code.Length == 0)
            {
                _onStatusChanged.Invoke("Enter a join code.");
                return;
            }

            _onStatusChanged.Invoke(isHost ? "Starting host..." : "Joining...");

            var reason = isHost
                ? await _launcher.HostAsync(code)
                : await _launcher.JoinAsync(code);

            if (reason == ShutdownReason.Ok)
            {
                _onStatusChanged.Invoke(isHost ? $"Join code: {code}" : "Joined.");
                var shutdownReason = await _launcher.SessionEnded;
                if (this != null)
                {
                    _onStatusChanged.Invoke(
                        $"Session ended ({shutdownReason}). Enter a new join code.");
                }
                return;
            }

            if (!isHost && (reason == ShutdownReason.GameNotFound ||
                reason == ShutdownReason.GameClosed))
            {
                _onStatusChanged.Invoke("Room unavailable. Enter a new join code.");
                return;
            }
            var action = isHost ? "Host" : "Join";
            _onStatusChanged.Invoke($"{action} failed: {reason}");
        }
    }
}
