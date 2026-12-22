using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Tests
{
    public sealed class CombatRulesTests
    {
        [TestCase(0, true)]
        [TestCase(9, false)]
        [TestCase(10, false)]
        [TestCase(14, false)]
        [TestCase(15, true)]
        [TestCase(29, true)]
        public void BasicFacingLocksUntilRecovery(int tick, bool allowed)
        {
            Assert.AreEqual(allowed, CombatRules.CanTurnBasic(tick, 10, 5));
        }

        [TestCase(0f, true)]
        [TestCase(29.99f, true)]
        [TestCase(-29.99f, true)]
        [TestCase(30.01f, false)]
        [TestCase(-30.01f, false)]
        [TestCase(180f, false)]
        public void BasicArcUsesHorizontalFacing(float angle, bool expected)
        {
            Vector3 target = Quaternion.Euler(0, angle, 0) * Vector3.right + Vector3.up;
            Assert.AreEqual(expected, CombatRules.InBasicArc(Vector3.right, target));
        }

        [TestCase(0, 0, 1)]
        [TestCase(1, 18, 2)]
        [TestCase(2, 48, 3)]
        [TestCase(3, 18, 1)]
        [TestCase(1, 49, 1)]
        [TestCase(2, 0, 1)]
        public void AttackAnimationsRotateWithinWindow(int previous, int interval, int expected)
        {
            Assert.That(CombatRules.NextAttackVariant(previous, interval, 48), Is.EqualTo(expected));
        }

        [TestCase(5, false)]
        [TestCase(6, true)]
        [TestCase(8, true)]
        [TestCase(9, false)]
        public void BasicAttackWindow(int elapsed, bool expected)
        {
            Assert.That(CombatRules.InHitWindow(elapsed, 6, 3), Is.EqualTo(expected));
        }

        [TestCase(-1, 6, 0f)]
        [TestCase(0, 6, 2.4f)]
        [TestCase(5, 6, 2.4f)]
        [TestCase(6, 6, 0f)]
        [TestCase(10, 20, 0f)]
        public void AttackStepEndsBeforeTheHitWindow(int elapsed, int stepTicks, float speed)
        {
            Assert.That(CombatRules.AttackStepSpeed(elapsed, stepTicks, 10, 2.4f), Is.EqualTo(speed));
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

        [TestCase(false, 26, 32, 26f / 50f)]
        [TestCase(true, 13, 6, 13f / 37f)]
        public void SlamContactTracksTheActualLanding(bool airborne, int planned, int actual, float impactPose)
        {
            Assert.That(CombatRules.SlamAnimationProgress(100, planned, 24, airborne, false, 0), Is.LessThan(impactPose));
            Assert.That(CombatRules.SlamAnimationProgress(actual, planned, 24, airborne, true, actual),
                Is.EqualTo(impactPose).Within(0.0001f));
            Assert.That(CombatRules.SlamAnimationProgress(actual + 24, planned, 24, airborne, true, actual), Is.EqualTo(1f));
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

        [TestCase("NetworkPlayer")]
        [TestCase("NetworkPlayer_StylizedFemale")]
        public void PlayerAndTargetComponentsAreWired(string playerName)
        {
            const string root = "Assets/_Project/Content/Prefabs/";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(root + playerName + ".prefab");
            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetComponent<NetworkPlayerHealth>(), Is.Not.Null);
            Assert.That(player.GetComponent<NetworkPlayerRevive>(), Is.Not.Null);
            using var presentation = new SerializedObject(player.GetComponent<PlayerPresentation>());
            Assert.That(presentation.FindProperty("_visual").objectReferenceValue, Is.Not.Null);
            Assert.That(presentation.FindProperty("_rescueBar").objectReferenceValue, Is.Not.Null);
            var target = AssetDatabase.LoadAssetAtPath<GameObject>(root + "GrayboxTarget.prefab");
            Assert.That(target.GetComponent<GrayboxEncounter>(), Is.Not.Null);
        }

        [Test]
        public void FemalePlayerHasIndependentBindings()
        {
            const string path = "Assets/_Project/Content/Prefabs/NetworkPlayer_StylizedFemale.prefab";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(PrefabUtility.GetPrefabAssetType(player), Is.EqualTo(PrefabAssetType.Regular));
            Assert.That(AssetDatabase.GetLabels(player), Does.Contain("FusionPrefab"));
            Assert.That(player.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(1));
            Assert.That(player.GetComponent<PlayerMotor>().enabled, Is.False);
            Assert.That(player.GetComponent<PlayerInputReader>().enabled, Is.False);
            using var motor = new SerializedObject(player.GetComponent<NetworkPlayerMotor>());
            Assert.That(motor.FindProperty("_view").objectReferenceValue, Is.EqualTo(player.transform.Find("LocalCamera")));
            using var animation = new SerializedObject(player.GetComponent<PlayerAnimation>());
            var animator = player.transform.Find("Visual").GetComponentInChildren<Animator>();
            Assert.That(animation.FindProperty("_animator").objectReferenceValue, Is.EqualTo(animator));
            Assert.That(animator.applyRootMotion, Is.False);
            var controller = (AnimatorController)animator.runtimeAnimatorController;
            var layer = controller.layers[0];
            Assert.That(layer.name, Is.EqualTo("Base Layer"));
            Assert.That(layer.stateMachine.defaultState.name, Is.EqualTo("Idle"));
            Assert.That(System.Array.Exists(controller.parameters, p =>
                p.name == "ActionTime" && p.type == AnimatorControllerParameterType.Float), Is.True);
            var states = layer.stateMachine.states;
            foreach (string name in new[] { "Idle", "Walk", "Run", "Jump", "Fall", "Land", "CombatIdle", "Downed" })
            {
                var state = System.Array.Find(states, s => s.state.name == name).state;
                Assert.That(state, Is.Not.Null, name);
                Assert.That(state.motion, Is.Not.Null, name);
                Assert.That(state.timeParameterActive, Is.False, name);
            }
            foreach (string name in new[] { "Attack01", "Attack02", "Attack03", "Skill01", "Skill02", "Skill02Air", "Dodge" })
            {
                var state = System.Array.Find(states, s => s.state.name == name).state;
                Assert.That(state, Is.Not.Null, name);
                Assert.That(state.motion, Is.Not.Null, name);
                Assert.That(state.timeParameterActive, Is.True, name);
                Assert.That(state.timeParameter, Is.EqualTo("ActionTime"), name);
            }

            Assert.That(System.Array.Find(states, s => s.state.name == "Skill01").state.motion.name,
                Is.EqualTo("StylizedFemale_E_CircularSlash"));
            Assert.That(System.Array.Find(states, s => s.state.name == "Skill02").state.motion.name,
                Is.EqualTo("StylizedFemale_Q_LeapSlam"));
            Assert.That(System.Array.Find(states, s => s.state.name == "Skill02Air").state.motion.name,
                Is.EqualTo("StylizedFemale_Q_AirSlam"));
            using var combat = new SerializedObject(player.GetComponent<NetworkPlayerCombat>());
            Game.Editor.ConfigServiceChecks.CheckFemaleSkills(motor.FindProperty("_profileId").intValue);
            Assert.That(combat.FindProperty("_skillEffect").objectReferenceValue, Is.TypeOf<Animator>());
            Assert.That(combat.FindProperty("_slamEffect").objectReferenceValue, Is.TypeOf<Animator>());
        }
    }
}
