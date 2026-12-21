using Fusion;
using Game.Gameplay.Attributes;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        private void ScheduleAttack()
        {
            _attackTimer = TickTimer.CreateFromTicks(Runner, _attack.CooldownTicks);
            AttackWarning = _attack.WindupTicks >= _attack.CooldownTicks ? _attackTimer : default;
        }

        private void AttackClosestPlayer()
        {
            Vector3 center = transform.position;
            int count = Runner.GetPhysicsScene().OverlapSphere(
                center, _attack.Radius, _nearbyPlayers, _playerMask, QueryTriggerInteraction.Ignore);
            NetworkPlayerHealth closest = null;
            float closestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _nearbyPlayers[i];
                if (!hit.TryGetComponent<NetworkPlayerHealth>(out var player) ||
                    player.Runner != Runner || player.IsDowned || player.EntryTick == Runner.Tick.Raw)
                    continue;

                float distanceSquared = (hit.bounds.center - center).sqrMagnitude;
                if (distanceSquared > closestDistanceSquared ||
                    (distanceSquared == closestDistanceSquared &&
                     player.Object.InputAuthority.AsIndex >= closest.Object.InputAuthority.AsIndex))
                    continue;

                closest = player;
                closestDistanceSquared = distanceSquared;
            }

            if (closest != null) DealDamage(closest);
        }

        private void DealDamage(NetworkPlayerHealth closest)
        {
            double power = DamageRules.BeforeDefense(_attack, _enemy.BaseAttack, _enemy.Strength, _enemy.Intelligence);
            StrikeTick = Runner.Tick.Raw;
            int roll = Random.Range(0, 100);
            closest.TakeEnemyHit(this, _attack.Id, CombatHit.Damage(this, closest, power, _attack.DefenseK, roll),
                roll < _enemy.CritPercent);
        }
    }
}
