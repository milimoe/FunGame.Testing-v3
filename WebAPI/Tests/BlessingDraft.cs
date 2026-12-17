using System;
using System.Collections.Generic;
using System.Linq;
using FunGame.Core.Api;
using FunGame.Core.Entity;
using FunGame.Core.Interface.Base;
using Milimoe.FunGameTesting.OshimaGameModules.BlessingCards;

namespace Milimoe.FunGameTesting.Tests
{
    /// <summary>
    /// 祝福卡抽卡服务（纯模拟器层，不修改 FunGame.Core）。
    /// <para/>抽卡机会按回合发放：第 1 / 50 / 100 / 150 回合，每人最多 4 次。
    /// 击杀奖励暂不实现，避免滚雪球。
    /// </summary>
    public static class BlessingDraft
    {
        /// <summary>发放抽卡机会的回合号。</summary>
        public static readonly int[] 发放回合 = [1, 50, 100, 150];

        /// <summary>单个角色最多获得的抽卡次数。</summary>
        public const int 每人上限 = 4;

        /// <summary>每次抽卡展示的候选数量。</summary>
        public const int 候选数 = 3;

        public static bool ShouldDraft(int round) => Array.IndexOf(发放回合, round) >= 0;

        /// <summary>
        /// 从卡池抽取候选。非地图模式使用 <see cref="BlessingCardPool.ForMode"/> 过滤掉地图专属卡。
        /// <para/>随机源必须是队列的 <c>Random</c>，保证整局可复现。
        /// </summary>
        public static List<BlessingCardDefinition> 抽取候选(Random random, bool hasMap)
        {
            List<BlessingCardDefinition> pool = [.. BlessingCardPool.ForMode(hasMap)];
            return [.. pool.OrderBy(_ => random.Next()).Take(候选数)];
        }

        /// <summary>
        /// AI 选卡：优先已有标签协同，其次稀有度，最后用队列随机源打破平局。
        /// 重复抽到已有卡时会由 <see cref="发放"/> 增加层数（不超过上限）。
        /// </summary>
        public static BlessingCardDefinition AI选择(Character character, List<BlessingCardDefinition> choices, Random random)
        {
            BlessingTag owned = BlessingTag.None;
            foreach (Skill skill in character.Skills)
            {
                if (skill is 祝福卡 card) owned |= card.标签;
            }

            return choices
                .OrderByDescending(def =>
                {
                    int synergy = Enum.GetValues<BlessingTag>().Count(tag =>
                        tag != BlessingTag.None && (owned & tag) != 0 && (def.Tags & tag) != 0);
                    int rarity = def.Rarity switch
                    {
                        BlessingRarity.Prismatic => 3,
                        BlessingRarity.Gold => 2,
                        _ => 1,
                    };
                    return synergy * 2 + rarity + random.NextDouble() * 0.5;
                })
                .First();
        }

        /// <summary>
        /// 发放一张祝福卡到角色身上。全部使用 Core 公开 API，不改 Core。
        /// <para/>顺序要点：先设 Character 再设 Level（触发 OnLevelUp），加入 Skills 后调用 OnSkillGained 注入 GamingQueue。
        /// 被动技能不会由 AddSkillToCharacter 自动加入 Skills，因此这里显式 Add。
        /// </summary>
        public static Skill? 发放(Character character, IGamingQueue queue, BlessingCardDefinition def)
        {
            // 重复获得同一张卡：只增加层数，不重复挂 Effect。
            // Effect 会在下一次 OnTimeElapsed 自愈刷新到新层数（不会重复叠加）。
            foreach (Skill existing in character.Skills.Where(s => s.Id == def.Id && s is 祝福卡))
            {
                if (existing is 祝福卡 card && card.层数 < card.最大层数)
                {
                    card.增加层数();
                    return existing;
                }
                return null; // 已满层
            }

            Skill skill = Factory.OpenFactory.GetInstance<Skill>(def.Id, def.Name, new Dictionary<string, object>());
            skill.Character = character;
            skill.Level = 1;
            character.Skills.Add(skill);
            skill.OnSkillGained(queue);
            return skill;
        }
    }
}
