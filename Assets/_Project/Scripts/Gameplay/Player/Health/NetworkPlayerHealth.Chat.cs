using Fusion;
using Game.Core;
using Game.Core.Config;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerHealth
    {
        private TickTimer _chatCooldown;

        internal void SendTeamMessage(string message)
        {
            if (HasInputAuthority) RPC_SendTeam(message);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SendTeam(string message)
        {
            if (!_chatCooldown.ExpiredOrNotRunning(Runner)) return;
            string clean = RoomChat.Clean(message);
            if (clean.Length == 0) return;
            _chatCooldown = TickTimer.CreateFromSeconds(Runner, 0.5f);
            RPC_TeamMessage(clean);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TeamMessage(string message)
        {
            if (!Services.TryGet<RoomChat>(out var chat)) return;
            string sender = HasInputAuthority ? "我" : $"队友 {Object.InputAuthority.PlayerId}";
            chat.Add(false, $"{sender}：{message}");
        }

        private static void ShowKillNotice(int enemyId)
        {
            if (!Services.TryGet<RoomChat>(out var chat)) return;
            var enemy = Services.Get<IConfigService>().Tables.TbEnemy.GetOrDefault(enemyId);
            if (enemy is not null) chat.Add(true, $"击败了 {enemy.Name}。");
        }

        private void NotifyLevel(int level)
        {
            if (HasInputAuthority) ShowLevelNotice(level);
            else RPC_LevelNotice(level);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_LevelNotice(int level) => ShowLevelNotice(level);

        private static void ShowLevelNotice(int level)
        {
            if (Services.TryGet<RoomChat>(out var chat)) chat.Add(true, $"恭喜！你升到了 Lv.{level}。");
        }
    }
}
