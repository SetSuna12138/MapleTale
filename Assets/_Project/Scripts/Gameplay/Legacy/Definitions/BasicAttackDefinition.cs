using UnityEngine;

namespace Game.Gameplay
{
    [CreateAssetMenu(menuName = "MapleTale/Combat/Basic Attack")]
    public class BasicAttackDefinition : ScriptableObject
    {
        [Min(1)] public int WindupTicks = 10;
        [Min(1)] public int ActiveTicks = 5;
        [Min(1)] public int RecoveryTicks = 15;
        [Min(0)] public int ForwardStepTicks = 6;
        [Min(0f)] public float ForwardStepSpeed = 2.4f;
        [Min(0f), Tooltip("两次普攻起手间隔在此秒数内时，轮换下一段动画。")]
        public float AnimationWindowSeconds = 0.8f;
    }
}
