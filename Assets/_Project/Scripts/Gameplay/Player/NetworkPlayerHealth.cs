using Fusion;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed class NetworkPlayerHealth : NetworkBehaviour
    {
        [SerializeField, Min(1)] private int _maxHp = 2;

        [Networked, OnChangedRender(nameof(ApplyPose))]
        public int Hp { get; private set; }
        [Networked] public NetworkBool RoundEnded { get; private set; }

        public bool IsDowned => Hp == 0;
        public bool CanAct => !IsDowned && !RoundEnded;
        internal int EntryTick { get; private set; }

        private NetworkPlayerMotor _motor;
        private NetworkPlayerCombat _combat;
        private PlayerPresentation _presentation;

        public override void Spawned()
        {
            _motor = GetComponent<NetworkPlayerMotor>();
            _combat = GetComponent<NetworkPlayerCombat>();
            _presentation = GetComponent<PlayerPresentation>();
            if (HasStateAuthority)
            {
                Hp = _maxHp;
                EntryTick = Runner.Tick.Raw;
            }

            ApplyPose();
        }

        internal void TakeEnemyHit(int damage)
        {
            if (!HasStateAuthority || !CanAct || _combat.IsInvulnerable || damage <= 0)
                return;

            Hp = Mathf.Max(0, Hp - damage);
            if (IsDowned)
                _motor.StopOnDowned();
        }

        internal void SetRoundEnded(bool ended)
        {
            if (HasStateAuthority)
                RoundEnded = ended;
        }

        internal void Revive()
        {
            if (HasStateAuthority && IsDowned && !RoundEnded)
                Hp = 1;
        }

        internal void ResetForRetry()
        {
            if (!HasStateAuthority)
                return;
            Hp = _maxHp;
            RoundEnded = false;
            _motor.ResetForRetry();
        }

        private void ApplyPose() => _presentation.ApplyDownedPose(IsDowned);
    }
}
