using UnityEngine;

namespace Game.Gameplay
{
    [CreateAssetMenu(menuName = "MapleTale/Combat/Basic Attack")]
    public class BasicAttackDefinition : ScriptableObject
    {
        [Min(1)] public int WindupTicks = 6;
        [Min(1)] public int ActiveTicks = 3;
        [Min(1)] public int RecoveryTicks = 9;
    }
}
