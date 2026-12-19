using Fusion;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public struct PlayerTickInput : INetworkInput
    {
        public Vector2 WorldMove;
        public NetworkBool Sprint;
        public int JumpSequence;
        public int AttackSequence;
        public int SkillSequence;
        public int SlamSequence;
        public int DodgeSequence;
        public NetworkBool InteractHeld;
    }
}
