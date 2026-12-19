namespace Game.Gameplay.Player
{
    // 本 tick 的控制指令。实际速度由碰撞、加速和制动共同决定。
    public enum PlayerMotorCommand
    {
        Stop,
        WaitForInput,
        Walk,
        Sprint,
        Dodge,
        Slam,
        BasicAttack
    }
}
