using System;

namespace Game.Gameplay.Inventory
{
    public interface IPlayerSaveStore
    {
        PlayerData Load(Func<PlayerData, bool> validate);
        void Save(PlayerData data);
    }
}
