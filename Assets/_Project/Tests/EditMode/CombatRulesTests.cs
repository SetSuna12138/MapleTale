using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class CombatRulesTests
    {
        [TestCase(5, false)]
        [TestCase(6, true)]
        [TestCase(8, true)]
        [TestCase(9, false)]
        public void BasicAttackWindow(int elapsed, bool expected)
        {
            Assert.That(CombatRules.InHitWindow(elapsed, 6, 3), Is.EqualTo(expected));
        }

        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(14, true)]
        [TestCase(15, false)]
        public void DodgeBoundary(int tick, bool expected)
        {
            Assert.That(CombatRules.IsInvulnerable(PlayerCombatAction.Dodge, tick, 15), Is.EqualTo(expected));
            Assert.That(CombatRules.IsInvulnerable(PlayerCombatAction.Skill, tick, 15), Is.False);
        }

        [Test]
        public void RescueRequiresHeldInputWithinTwoMeters()
        {
            Assert.That(CombatRules.RescueDurationTicks, Is.EqualTo(120));
            Assert.That(CombatRules.CanMaintainRescue(true, 4f), Is.True);
            Assert.That(CombatRules.CanMaintainRescue(false, 1f), Is.False);
            Assert.That(CombatRules.CanMaintainRescue(true, 4.01f), Is.False);
        }

        [TestCase(false, 0, 2, true, GrayboxRoundResult.InProgress)]
        [TestCase(true, 0, 2, true, GrayboxRoundResult.Victory)]
        [TestCase(true, 0, 2, false, GrayboxRoundResult.Victory)]
        [TestCase(true, 1, 0, false, GrayboxRoundResult.InProgress)]
        [TestCase(false, 1, 4, true, GrayboxRoundResult.InProgress)]
        [TestCase(false, 1, 4, false, GrayboxRoundResult.Defeat)]
        public void LocalAndTeamOutcomes(bool arena, int hp, int count, bool standing, GrayboxRoundResult expected)
        {
            Assert.That(CombatRules.TeamResult(arena, hp, count, standing), Is.EqualTo(expected));
        }

        [Test]
        public void PlayerAndTargetComponentsAreWired()
        {
            const string root = "Assets/_Project/Content/Prefabs/";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(root + "NetworkPlayer.prefab");
            Assert.That(player.GetComponent<NetworkPlayerHealth>(), Is.Not.Null);
            Assert.That(player.GetComponent<NetworkPlayerRevive>(), Is.Not.Null);
            var presentation = new SerializedObject(player.GetComponent<PlayerPresentation>());
            Assert.That(presentation.FindProperty("_visual").objectReferenceValue, Is.Not.Null);
            Assert.That(presentation.FindProperty("_rescueBar").objectReferenceValue, Is.Not.Null);
            var target = AssetDatabase.LoadAssetAtPath<GameObject>(root + "GrayboxTarget.prefab");
            Assert.That(target.GetComponent<GrayboxEncounter>(), Is.Not.Null);
        }
    }
}
