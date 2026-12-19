using Fusion;
using Profile = MapleConfig.CharacterConfig.Character;

namespace Game.Gameplay.Attributes
{
    internal static class CharacterStatSource
    {
        internal static void Apply(Profile profile, NetworkCharacterController motor)
        {
            motor.jumpImpulse = profile.JumpImpulse;
            motor.gravity = profile.Gravity;
            motor.acceleration = profile.Acceleration;
            motor.braking = profile.Braking;
            motor.rotationSpeed = profile.RotationSpeed;
            motor.maxSpeed = profile.WalkSpeed;
        }
    }
}
