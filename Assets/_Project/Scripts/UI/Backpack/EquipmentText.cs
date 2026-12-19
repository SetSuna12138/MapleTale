using System.Text;
using Game.Core.Config;
using Game.Gameplay.Inventory;

namespace Game.UI
{
    internal static class EquipmentText
    {
        internal static readonly string[] Slots = { "武器", "头部", "上衣", "手套", "鞋子", "饰品" };

        internal static string Describe(IConfigService config, int itemId, int equippedId = 0)
        {
            var gear = config.Tables.TbEquipment.Get(itemId);
            var text = new StringBuilder();
            text.Append($"{Slots[gear.Slot - 1]}  ·  Lv. {gear.MinLevel}  ·  职业{gear.RequiredJob}");
            if (equippedId != 0)
                text.Append("\n对比 ").Append(config.Tables.TbItem.Get(equippedId).Name).Append("  ·  括号内为词条变化");
            foreach (var entry in EquipmentComparison.Compare(config, itemId, equippedId))
            {
                string name = entry.Key switch
                {
                    "BaseAttack" => "基础攻击", "MaxHp" => "生命上限", "MaxMp" => "魔力上限",
                    "Defense" => "防御", "Strength" => "力量", "Intelligence" => "智力",
                    "Agility" => "敏捷", "CritPercent" => "暴击率", "CritDamagePercent" => "暴击伤害",
                    "Attack" => "普攻伤害", "SkillDamage" => "主动技能伤害", "SlamDamage" => "下砸伤害",
                    "WalkSpeed" => "移动速度", "SprintSpeed" => "冲刺速度", "DodgeSpeed" => "闪避速度",
                    _ => entry.Key
                };
                string unit = entry.Key == "CritPercent" || entry.Key == "CritDamagePercent" ? " 个百分点" : "";
                text.Append('\n').Append(name);
                var t = entry.Value;
                if (t.flat != 0 || t.delta != 0)
                    Value(text, t.flat, t.delta, unit, equippedId != 0);
                if (t.points != 0 || t.pointsDelta != 0)
                    Value(text, t.points / 100d, t.pointsDelta / 100d, "%", equippedId != 0);
            }
            return text.ToString();
        }

        private static void Value(StringBuilder text, double value, double delta, string unit, bool compare)
        {
            text.Append($"  {value:+0.##;-0.##;0}{unit}");
            if (!compare || delta == 0) return;
            var color = delta > 0 ? "#9CE3A6" : "#FF9990";
            text.Append($" <color={color}>({delta:+0.##;-0.##}{unit})</color>");
        }
    }
}
