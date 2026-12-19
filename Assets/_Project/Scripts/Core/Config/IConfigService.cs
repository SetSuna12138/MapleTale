using System.Threading.Tasks;
using MapleConfig;
using MapleConfig.InventoryConfig;

namespace Game.Core.Config
{
    public interface IConfigService
    {
        bool IsReady { get; }
        Task InitializeAsync();
        Tables Tables { get; }
        System.Collections.Generic.IReadOnlyList<EquipmentBonus> Bonuses(int itemId);
        bool TryGetItem(int id, out Item item);
    }
}
