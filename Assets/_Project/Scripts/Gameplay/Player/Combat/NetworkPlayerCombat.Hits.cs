using Fusion;
using SkillConfig = MapleConfig.CombatConfig.Skill;
using Game.Gameplay.Combat;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerCombat
    {
        private void ResolveHit(PlayerCombatAction action, int elapsed)
        {
            if (action == PlayerCombatAction.Skill && elapsed == _skill.WindupTicks)
            {
                if (HasSlam)
                    PublishSkillImpact(PlayerCombatAction.Skill);
                else if (HasStateAuthority)
                    TryHitTarget(_skill, _cast);
            }
            else if (HasStateAuthority && action == PlayerCombatAction.BasicAttack && !_hitThisAction &&
                CombatRules.InHitWindow(elapsed, _basicAttack.WindupTicks, _basicAttack.ActiveTicks))
                _hitThisAction = TryHitTarget(_basicAttack, new AttackSnapshot(_health, _health.Stats.BasicPower), true);
        }

        internal void LandSlam()
        {
            SlamHasLanded = true;
            SlamImpactTick = Runner.Tick.Raw;
            PublishSkillImpact(PlayerCombatAction.Slam);
        }

        private void PublishSkillImpact(PlayerCombatAction action)
        {
            if (HasStateAuthority) _impact = _cast;
            SkillImpactAction = action;
            SkillImpactTick = Runner.Tick.Raw;
            SkillImpactPosition = transform.position;
        }

        internal int SkillDamageAt(Collider target, out bool critical)
        {
            critical = false;
            if (!HasStateAuthority || SkillImpactAction == PlayerCombatAction.None || SkillImpactTick != Runner.Tick.Raw ||
                (_attackTargetMask.value & (1 << target.gameObject.layer)) == 0)
                return 0;

            bool slam = SkillImpactAction == PlayerCombatAction.Slam;
            var definition = slam ? _slam : _skill;
            Vector3 center = SkillImpactPosition + Vector3.up * 0.9f;
            Vector3 closest = target.ClosestPoint(center);
            if ((closest - center).sqrMagnitude > definition.Radius * definition.Radius) return 0;
            var enemy = target.GetComponentInParent<NetworkMonster>();
            return enemy != null ? ResolveDamage(definition, _impact, enemy, out critical) : 0;
        }

        private int ResolveDamage(SkillConfig skill, AttackSnapshot attack, NetworkMonster target, out bool critical)
        {
            int roll = Random.Range(0, 100);
            critical = roll < attack.CritPercent;
            return CombatHit.Damage(attack, target, skill.DefenseK, roll);
        }

        private bool TryHitTarget(SkillConfig skill, AttackSnapshot attack, bool basic = false)
        {
            Vector3 center = transform.position + Vector3.up * 0.9f;
            int hitCount = Runner.GetPhysicsScene().OverlapSphere(
                center, skill.Radius, _attackHits, _attackTargetMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                if (_attackHits[i].TryGetComponent<NetworkMonster>(out var target) &&
                    target.Runner == Runner && target.Hp > 0)
                {
                    if (basic && !CombatRules.InBasicArc(transform.forward, _attackHits[i].bounds.center - center))
                        continue;
                    // A hit that rounds to zero still consumes the window; never reroll next tick.
                    int damage = ResolveDamage(skill, attack, target, out bool critical);
                    target.TryTakeHit(_health, damage, critical);
                    return true;
                }
            }

            return false;
        }
    }
}
