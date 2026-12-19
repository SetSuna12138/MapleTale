using System.Collections.Generic;
using MapleConfig;
using MapleConfig.DialogueConfig;

namespace Game.Gameplay.Dialogue
{
    public sealed class DialogueSession
    {
        private readonly Tables _tables;
        private readonly bool _english;
        private readonly List<DialogueOption> _choices = new();
        public IReadOnlyList<DialogueOption> Choices => _choices;
        public int NodeId { get; private set; }
        public int NextId { get; private set; }
        public int VoiceId { get; private set; }
        public string Speaker { get; private set; }
        public string Line { get; private set; }

        public DialogueSession(Tables tables, bool english)
        {
            _tables = tables;
            _english = english;
        }

        public string Text(int id)
        {
            var row = _tables.TbLocalization.Get(id);
            return _english && !string.IsNullOrWhiteSpace(row.En) ? row.En : row.ZhCN;
        }

        // Only redirect the initial interaction. Ordinary Next links can still reach the NPC's services.
        public int OpeningNode(int fallback, int actor, ulong states, System.Func<int, bool> canSubmit)
        {
            foreach (var q in _tables.TbQuest.DataList)
            {
                if (!QuestRules.Unlocked(states, q.PreviousId)) continue;
                var stage = QuestRules.Read(states, q.Id);
                if (QuestRules.Target(stage, q.AcceptNpc, q.SubmitNpc, q.RewardNpc) != actor) continue;
                // Talk credit arrives from the host just after the local dialogue opens.
                if (stage == QuestStage.Active && !canSubmit(q.Id) &&
                    (q.Objective != "Talk" || q.TargetId != actor)) continue;
                string action = stage == QuestStage.Available ? "AcceptQuest" :
                    stage == QuestStage.Active ? "SubmitQuest" : "ClaimQuest";
                foreach (var option in _tables.TbDialogueOption.DataList)
                    if (option.QuestId == q.Id && option.Action == action) return option.NodeId;
            }
            return fallback;
        }

        public void Enter(int id, bool backpack, bool character, ulong? states = null, int actorId = 0, System.Func<int, bool> canSubmit = null)
        {
            var node = _tables.TbDialogue.Get(id);
            var npc = _tables.TbNpc.Get(node.SpeakerId);
            NodeId = id;
            Speaker = npc.Name + "    ·    " + npc.Title;
            Line = Text(node.TextId);
            NextId = node.NextId;
            VoiceId = node.VoiceId;
            _choices.Clear();
            foreach (var option in _tables.TbDialogueOption.DataList)
            {
                if (option.NodeId != id) continue;
                if (option.QuestId != 0)
                {
                    if (option.Action == "SubmitQuest" && canSubmit?.Invoke(option.QuestId) != true) continue;
                    if (states.HasValue && QuestRules.Unlocked(states.Value, _tables.TbQuest.Get(option.QuestId).PreviousId) &&
                        (option.Action == "Next" || actorId == node.SpeakerId) &&
                        QuestRules.Matches(option.Condition, QuestRules.Read(states.Value, option.QuestId)))
                        _choices.Add(option);
                    continue;
                }
                if (option.Condition == "Always" ||
                    (option.Condition == "HasBackpack" && backpack) ||
                    (option.Condition == "HasCharacter" && character))
                    _choices.Add(option);
            }
        }

        public Audio Voice => VoiceId == 0 ? null : _tables.TbAudio.Get(VoiceId);
    }
}
