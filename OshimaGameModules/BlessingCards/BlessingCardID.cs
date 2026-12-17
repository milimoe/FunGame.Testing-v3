using System;
using System.Collections.Generic;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards
{
    /// <summary>
    /// 祝福卡片 ID。使用独立的 9xxx 号段，避开 Skills/Effects/Items 现有号段。
    /// <para/>注意：新卡必须同时在 <c>WebAPI/OshimaGameModules/Modules/SkillModule.cs</c> 的 SkillFactory 中注册，
    /// 否则复活时 <see cref="FunGame.Core.Entity.Skill.Copy"/> 通过工厂反射构造会失败。
    /// </summary>
    public enum BlessingCardID : long
    {
        大力 = 9001,
        尤里卡 = 9002,
        暴击律动 = 9003,
        歌利亚之血 = 9004,
        坚定意志 = 9005,
        速度恶魔 = 9006,
        家园卫士 = 9007,
        远射天资 = 9008,
        循环往复 = 9009,
        坚不可破 = 9010,
        秘术卫士 = 9011,
        渴血 = 9012,
        致命打击 = 9013,
        歼灭之锋 = 9014,
        虹吸 = 9015,
        屹立不倒 = 9016,
        自适应防护 = 9017,
        技能专精 = 9018,
        事不过三 = 9019,
        充能爆破 = 9020,
        余震护盾 = 9021,
        破甲 = 9022,
        破魔 = 9023,
        灵巧 = 9024,
        终极唤醒 = 9025,
        俯冲爆炸 = 9026,
    }

    public enum BlessingRarity
    {
        Silver = 0,
        Gold = 1,
        Prismatic = 2,
    }

    [Flags]
    public enum BlessingTag
    {
        None = 0,
        Aggression = 1,
        Defense = 2,
        Utility = 4,
        Magic = 8,
        Stack = 16,
        Map = 32,
    }

    /// <summary>
    /// 祝福卡池条目。仅描述元数据，实际效果由对应 <see cref="祝福卡"/> 子类实现。
    /// </summary>
    public sealed class BlessingCardDefinition
    {
        public BlessingCardDefinition(long id, string name, BlessingRarity rarity, BlessingTag tags, bool requiresMap)
        {
            Id = id;
            Name = name;
            Rarity = rarity;
            Tags = tags;
            RequiresMap = requiresMap;
        }

        public long Id { get; }
        public string Name { get; }
        public BlessingRarity Rarity { get; }
        public BlessingTag Tags { get; }

        /// <summary>仅在加载地图的模式中可抽到；非地图模式抽卡时必须过滤掉。</summary>
        public bool RequiresMap { get; }
    }

    /// <summary>
    /// 祝福卡池。卡池按 Id 排序，保证同一随机种子下候选序列可复现。
    /// <para/>机制适配说明：原表为 MOBA 即时制符文，此处只保留能在回合制中低成本落地的属性/节奏类效果；
    /// 依赖召唤师技能、地形碰撞、拾取物、体型判定的符文暂不实现。
    /// </summary>
    public static class BlessingCardPool
    {
        public static readonly IReadOnlyList<BlessingCardDefinition> All = new List<BlessingCardDefinition>
        {
            new((long)BlessingCardID.大力, "大力", BlessingRarity.Silver, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.尤里卡, "尤里卡", BlessingRarity.Prismatic, BlessingTag.Magic | BlessingTag.Utility, false),
            new((long)BlessingCardID.暴击律动, "暴击律动", BlessingRarity.Gold, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.歌利亚之血, "歌利亚之血", BlessingRarity.Gold, BlessingTag.Defense | BlessingTag.Stack, false),
            new((long)BlessingCardID.坚定意志, "坚定意志", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Stack, false),
            new((long)BlessingCardID.速度恶魔, "速度恶魔", BlessingRarity.Silver, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.循环往复, "循环往复", BlessingRarity.Gold, BlessingTag.Magic | BlessingTag.Utility | BlessingTag.Stack, false),
            new((long)BlessingCardID.坚不可破, "坚不可破", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Stack, false),
            new((long)BlessingCardID.秘术卫士, "秘术卫士", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.渴血, "渴血", BlessingRarity.Silver, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.致命打击, "致命打击", BlessingRarity.Gold, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.歼灭之锋, "歼灭之锋", BlessingRarity.Prismatic, BlessingTag.Aggression | BlessingTag.Magic, false),
            new((long)BlessingCardID.虹吸, "虹吸", BlessingRarity.Silver, BlessingTag.Utility | BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.屹立不倒, "屹立不倒", BlessingRarity.Gold, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.自适应防护, "自适应防护", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.技能专精, "技能专精", BlessingRarity.Gold, BlessingTag.Magic | BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.事不过三, "事不过三", BlessingRarity.Prismatic, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.充能爆破, "充能爆破", BlessingRarity.Silver, BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.余震护盾, "余震护盾", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Stack, false),
            new((long)BlessingCardID.破甲, "破甲", BlessingRarity.Silver, BlessingTag.Aggression | BlessingTag.Stack, false),
            new((long)BlessingCardID.破魔, "破魔", BlessingRarity.Silver, BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.灵巧, "灵巧", BlessingRarity.Silver, BlessingTag.Defense | BlessingTag.Stack, false),
            new((long)BlessingCardID.终极唤醒, "终极唤醒", BlessingRarity.Prismatic, BlessingTag.Magic | BlessingTag.Stack, false),
            new((long)BlessingCardID.俯冲爆炸, "俯冲爆炸", BlessingRarity.Gold, BlessingTag.Aggression | BlessingTag.Magic, false),
            // 以下两张只在地图模式生效：非地图模式没有移动格/攻击距离概念，必须过滤
            new((long)BlessingCardID.家园卫士, "家园卫士", BlessingRarity.Silver, BlessingTag.Utility | BlessingTag.Map, true),
            new((long)BlessingCardID.远射天资, "远射天资", BlessingRarity.Gold, BlessingTag.Aggression | BlessingTag.Map, true),
        }.AsReadOnly();

        /// <summary>按模式过滤卡池。非地图模式永远不会返回 RequiresMap=true 的卡。</summary>
        public static IEnumerable<BlessingCardDefinition> ForMode(bool hasMap)
        {
            foreach (BlessingCardDefinition def in All)
            {
                if (!hasMap && def.RequiresMap) continue;
                yield return def;
            }
        }
    }
}
