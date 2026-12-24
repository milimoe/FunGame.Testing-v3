using System.Text;
using FunGame.Core.Entity;
using FunGame.Core.Interface.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Items;
using Milimoe.FunGameTesting.OshimaGameModules.Units;

namespace Milimoe.FunGameTesting.OshimaGameModules.Regions
{
    public class OshimaRegion : Region
    {
        public new HashSet<RegionCharacter> Characters { get; } = [];
        public new HashSet<RegionUnit> Units { get; } = [];
        public new HashSet<RegionItem> Crops { get; } = [];
        public Dictionary<string, QuestExploration> ContinuousQuestList { get; set; } = [];
        public Dictionary<string, QuestExploration> ImmediateQuestList { get; set; } = [];
        public Dictionary<string, QuestExploration> ProgressiveQuestList { get; set; } = [];

        public override bool Equals(IBaseEntity? other)
        {
            return other is OshimaRegion && other.GetIdName() == GetIdName();
        }

        public override string ToString()
        {
            StringBuilder builder = new();

            builder.AppendLine($"☆--- {Name} ---☆");
            builder.AppendLine($"编号：{Id}");
            builder.AppendLine($"天气：{Weather}");
            builder.AppendLine($"温度：{Temperature} ℃");
            builder.AppendLine($"{Description}");

            if (Areas.Count > 0)
            {
                builder.AppendLine($"== 区域 ==");
                builder.AppendLine(string.Join("、", Areas));
            }

            if (Characters.Count > 0)
            {
                builder.AppendLine($"== 头目 ==");
                builder.AppendLine(string.Join("、", Characters.Select(c => c.Name)));
            }

            if (Units.Count > 0)
            {
                builder.AppendLine($"== 生物 ==");
                builder.AppendLine(string.Join("、", Units.Select(u => u.Name)));
            }

            if (Crops.Count > 0)
            {
                builder.AppendLine($"== 作物 ==");
                builder.AppendLine(string.Join("、", Crops.Select(i => i.Name + "：" + i.Description + "\"" + i.BackgroundStory + "\"")));
            }

            if (NPCs.Count > 0)
            {
                builder.AppendLine($"== NPC ==");
                builder.AppendLine(string.Join("、", NPCs));
            }

            if (Items.Count > 0)
            {
                builder.AppendLine($"== 掉落 ==");
                builder.AppendLine(string.Join("、", Items.Select(i =>
                {
                    string itemquality = ItemSet.GetQualityTypeName(i.QualityType);
                    string itemtype = ItemSet.GetItemTypeName(i.ItemType) + (i.ItemType == ItemType.Weapon && i.WeaponType != WeaponType.None ? "-" + ItemSet.GetWeaponTypeName(i.WeaponType) : "");
                    if (itemtype != "") itemtype = $"|{itemtype}";
                    return $"[{itemquality + itemtype}]{i.Name}";
                })));
            }

            Dictionary<string, QuestExploration> quests = ContinuousQuestList.Union(ImmediateQuestList).Union(ProgressiveQuestList).ToDictionary();
            if (quests.Count > 0)
            {
                builder.AppendLine($"== 任务 ==");
                builder.AppendLine(string.Join("、", quests.Select(q => $"{q.Key}：{q.Value.Description}")));
            }

            builder.AppendLine($"探索难度：{CharacterSet.GetRarityTypeName(Difficulty)}");

            return builder.ToString().Trim();
        }
    }

    public class QuestExploration(string description, string item = "")
    {
        public string Description { get; set; } = description;
        public string Item { get; set; } = item;
    }
}
