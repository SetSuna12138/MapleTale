using UnityEngine;

namespace Game.Gameplay.Combat
{
    [CreateAssetMenu(menuName = "MapleTale/Combat/Active Skill")]
    public sealed class ActiveSkillDefinition : ScriptableObject
    {
        [Min(1)] public int WindupTicks = 8;
        [Min(1)] public int RecoveryTicks = 10;
        [Min(1)] public int CooldownTicks = 180;
        [Min(1)] public int Damage = 2;
        [Min(0.1f)] public float Radius = 1.5f;
    }
}
