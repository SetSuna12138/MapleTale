using UnityEngine;

namespace Game.Gameplay.Combat
{
    [CreateAssetMenu(menuName = "MapleTale/Combat/Graybox Enemy Attack")]
    public sealed class GrayboxEnemyAttackDefinition : ScriptableObject
    {
        [Min(1)] public int IntervalTicks = 120;
        [Min(1)] public int WindupTicks = 36;
        [Min(0.1f)] public float Radius = 1.5f;
        [Min(1)] public int Damage = 1;
    }
}
