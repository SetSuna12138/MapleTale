using System;

namespace Game.Gameplay.Combat
{
    public enum MonsterState { Idle, Patrol, Chase, Attack, Return, Dead, Respawn }

    // Host-only tick decisions. The caller owns target selection, physics and damage.
    public sealed class MonsterBrain
    {
        public MonsterState State { get; private set; }
        public int Remaining { get; private set; }
        public bool Strike { get; private set; }
        public bool Engaged => State == MonsterState.Chase || State == MonsterState.Attack;

        private readonly int _idle, _windup, _interval, _respawn;
        private int _cooldown;

        public MonsterBrain(int idle, int windup, int interval, int respawn)
        {
            _idle = Math.Max(1, idle);
            _windup = Math.Max(1, windup);
            _interval = Math.Max(_windup, interval);
            _respawn = Math.Max(0, respawn);
            Reset();
        }

        public void Reset()
        {
            _cooldown = 0;
            Strike = false;
            State = MonsterState.Idle;
            Remaining = _idle;
        }

        public void Die()
        {
            Strike = false;
            State = MonsterState.Dead;
            Remaining = _respawn;
        }

        public void Disengage()
        {
            Strike = false;
            State = MonsterState.Return;
            Remaining = 0;
        }

        public void PatrolComplete()
        {
            if (State == MonsterState.Patrol) Reset();
        }

        public void Tick(bool hasTarget, bool inReach, bool canPatrol)
        {
            Strike = false;
            if (State == MonsterState.Dead)
            {
                if (Remaining > 0 && --Remaining == 0) State = MonsterState.Respawn;
                return;
            }
            if (State == MonsterState.Respawn || State == MonsterState.Return) return;
            if (_cooldown > 0) _cooldown--;
            if (!hasTarget)
            {
                if (Engaged) Disengage();
                else if (State == MonsterState.Idle && canPatrol && --Remaining <= 0)
                    State = MonsterState.Patrol;
                return;
            }

            if (State == MonsterState.Attack)
            {
                if (--Remaining > 0) return;
                Strike = inReach;
                _cooldown = _interval - _windup;
                State = MonsterState.Chase;
                return;
            }

            State = MonsterState.Chase;
            if (inReach && _cooldown == 0)
            {
                State = MonsterState.Attack;
                Remaining = _windup;
            }
        }
    }
}
