using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Interaction;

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
            if (!HasStateAuthority || !_checkingAreas || !_health.CanAct) return;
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

        internal void TalkedTo(int npcId)
        {
            foreach (var q in Services.Get<IConfigService>().Tables.TbQuest.DataList)
            {
                if (q.Objective != "Talk" || q.TargetId != npcId ||
                    QuestRules.Read(QuestStates, q.Id) != QuestStage.Active || CanSubmit(q.Id)) continue;
                RPC_TalkObjective(npcId);
                return;
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_TalkObjective(int npcId)
        {
            if (_health.CanAct && InInteractionRange(npcId)) CreditObjective("Talk", npcId, 1);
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
