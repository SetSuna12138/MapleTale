using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Interaction;
using Game.Network;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory
    {
        [Networked, Capacity(32)] private NetworkArray<int> ObjectiveCounts => default;
        [Networked] public int ObjectiveVersion { get; private set; }
        private bool _checkingAreas;

        public int Progress(int id) => ObjectiveCounts[id - 1];

        public bool CanSubmit(int id) =>
            QuestRules.Read(QuestStates, id) == QuestStage.Active &&
            Progress(id) >= Services.Get<IConfigService>().Tables.TbQuest.Get(id).Required;

        internal void CreditObjective(string kind, int target, int amount)
        {
            if (!HasStateAuthority) return;
            foreach (var q in Services.Get<IConfigService>().Tables.TbQuest.DataList)
            {
                if (q.Objective != kind || q.TargetId != target) continue;
                int current = Progress(q.Id);
                int value = QuestRules.Credit(QuestRules.Read(QuestStates, q.Id), current, amount, q.Required);
                if (value != current) SetProgress(q.Id, value);
            }
        }

        private void SetProgress(int id, int value)
        {
            ObjectiveCounts.Set(id - 1, value);
            ObjectiveVersion++;
            CaptureProgress();
        }

        public override void FixedUpdateNetwork()
        {
#if UNITY_EDITOR
            if (_testAction != TestAction.None && HasStateAuthority && Runner.IsForward) ApplyTestAction();
#endif
            if (!HasStateAuthority || !_health.CanAct) return;
            if (Runner.IsForward) TryStartBridgeSequence();
            if (!_checkingAreas || _health.IsSequenceActive) return;
            var p = transform.position;
            _checkingAreas = false;
            foreach (var q in Services.Get<IConfigService>().Tables.TbQuest.DataList)
            {
                if (q.Objective != "Reach" || QuestRules.Read(QuestStates, q.Id) != QuestStage.Active ||
                    Progress(q.Id) >= q.Required) continue;
                if (QuestRules.InArea(p.x - q.X, p.z - q.Z, q.Radius)) SetProgress(q.Id, 1);
                else _checkingAreas = true;
            }
        }

        private void TryStartBridgeSequence()
        {
            const int urgentLetter = 10;
            if (QuestRules.Read(QuestStates, urgentLetter) != QuestStage.Active ||
                Progress(urgentLetter) != 0) return;

            // Cell_Forest_01 / MountainSpan 中段，桥面约 Y=29，排除谷底和上方路线。
            var p = transform.position;
            if (p.z < 295f || p.z > 303f || p.x < -2.4f || p.x > 2.4f ||
                p.y < 28f || p.y > 32f) return;

            if (Runner.SceneManager is CellSceneManager scenes && scenes.State is { } state &&
                state.OpenThrough >= 1)
                state.TryStartSequence(BridgeSequenceController.SequenceId, BridgeSequenceController.Duration,
                    p + UnityEngine.Vector3.up * 1.55f);
        }

        internal void TalkedTo(int npcId)
        {
            if (HasInputAuthority) RPC_TalkObjective(npcId);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_TalkObjective(int npcId)
        {
            if (!_health.CanAct || !InInteractionRange(npcId)) return;
            RecordStat(PlayerStat.Talk, npcId);
            CreditObjective("Talk", npcId, 1);
        }

        private bool InInteractionRange(int npcId)
        {
            var actors = Services.Get<NpcInteractions>().Actors;
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (!actor || actor.Data.Id != npcId) continue;
                float range = actor.Data.InteractionRange;
                if ((actor.transform.position - transform.position).sqrMagnitude <= range * range) return true;
            }
            return false;
        }
    }
}
