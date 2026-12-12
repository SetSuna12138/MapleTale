using UnityEngine;

namespace Game.Gameplay.Combat
{
    [CreateAssetMenu(menuName = "MapleTale/Combat/Dodge")]
    public sealed class DodgeDefinition : ScriptableObject
    {
        [Min(1)] public int TravelTicks = 10;
        [Min(1)] public int RecoveryTicks = 10;
        [Min(1)] public int InvulnerableTicks = 15;
        [Min(0.1f)] public float Speed = 12f;
    }
}
