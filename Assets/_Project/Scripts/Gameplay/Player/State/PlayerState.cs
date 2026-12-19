using Game.Gameplay.Combat;

namespace Game.Gameplay.Player
{
    public readonly struct PlayerState
    {
        public PlayerLifeState Life { get; }
        public PlayerMovementState Movement { get; }
        public PlayerMovementState HorizontalMovement { get; }
        public PlayerCombatAction Action { get; }
        public bool CanAct { get; }

        public bool IsDowned => Life == PlayerLifeState.Downed;
        public bool IsDodging => Action == PlayerCombatAction.Dodge;
        public bool IsSlamming => Action == PlayerCombatAction.Slam;
        public bool IsBasicAttacking => Action == PlayerCombatAction.BasicAttack;
        public bool CanJump(bool buffered, bool withinGroundGrace) =>
            CanAct && !IsDodging && !IsSlamming && !IsBasicAttacking && buffered && withinGroundGrace;

        public bool RetainsCell => IsDowned || IsBasicAttacking ||
                                   Action == PlayerCombatAction.Skill || IsSlamming;

        internal PlayerState(PlayerLifeState life, bool canAct, PlayerMovementState movement,
            PlayerMovementState horizontalMovement, PlayerCombatAction action)
        {
            Life = life;
            CanAct = canAct;
            Movement = movement;
            HorizontalMovement = horizontalMovement;
            Action = action;
        }
    }
}
