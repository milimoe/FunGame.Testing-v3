using System;
using System.Collections.Generic;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards
{
    /// <summary>祝福卡增幅状态：由卡侧 Effect 传给技能实现类，技能自己决定如何翻译。</summary>
    public sealed record 祝福增幅状态(int 层数, BlessingRarity 稀有度, long 来源卡Id);

    /// <summary>
    /// 定点增幅契约。想被祝福卡增幅的技能必须实现此接口（显式登记，不会被误伤）。
    /// <para/>状态由卡侧持有；复活时技能实例被 Copy 重建、字段回默认值，卡侧 Effect 会在 OnTimeElapsed 懒重绑再次调用施加增幅。
    /// </summary>
    public interface I祝福卡增幅目标
    {
        void 施加增幅(祝福增幅状态 state);

        void 撤销增幅();
    }

    /// <summary>祝福卡特效统一刷新入口：供层数为化 / 复活迁移后立即补齐。</summary>
    public interface I祝福卡特效
    {
        void 强制刷新(Character character);
    }

    /// <summary>
    /// 祝福卡公共基类：必须是被动 Skill 载体。
    /// <para/>复活延续原理：<see cref="Character.Respawn"/> 会无条件清空 <c>Effects</c>，
    /// 但会从死亡时的 Skills 快照逐个 <c>Copy()</c> 并重新赋值 Level，触发 <see cref="Skill.OnLevelUp"/>，
    /// 由 <see cref="AddPassiveEffectToCharacter"/> 自动把 Effect 重新挂回角色。
    /// <para/>层数状态存在 Skill 本体，通过 <see cref="OnCharacterRespawn"/> 迁移给新实例。
    /// </summary>
    public abstract class 祝福卡 : Skill
    {
        protected 祝福卡() : base(SkillType.Passive) { }

        public abstract BlessingRarity 稀有度 { get; }
        public abstract BlessingTag 标签 { get; }
        public abstract int 最大层数 { get; }

        private int _层数 = 1;

        /// <summary>当前层数。重复抽到同一张卡时 +1，上限由 <see cref="最大层数"/> 决定。</summary>
        public int 层数
        {
            get => _层数;
            set => _层数 = Math.Clamp(value, 1, 最大层数);
        }

        /// <summary>
        /// 供状态栏动态展示的运行时状态；子类按需覆写（如当前计数、充能、已使用次数）。
        /// 状态栏每次刷新都会重新读取 <see cref="Effect.Description"/>，因此这里返回实时值即可。
        /// </summary>
        public virtual string 状态说明 => "";

        /// <summary>把当前层数与运行时状态附加到基础描述后。</summary>
        public string 附加状态文本(string 基础文本)
        {
            List<string> parts = [];
            if (最大层数 > 1) parts.Add($"当前 {层数}/{最大层数} 层");
            string state = 状态说明;
            if (!string.IsNullOrWhiteSpace(state)) parts.Add(state);
            return parts.Count > 0 ? $"{基础文本}（{string.Join("，", parts)}）" : 基础文本;
        }

        /// <summary>卡面完整描述（含动态状态），状态栏/技能描述统一展示。</summary>
        public string 状态化描述 => 附加状态文本(Description);

        /// <summary>增加一层并立即刷新属性，不依赖下一次时间流逝。</summary>
        public void 增加层数()
        {
            if (层数 >= 最大层数 || Character == null) return;
            层数++;
            foreach (Effect effect in Effects)
            {
                if (effect is I祝福卡特效 refresh) refresh.强制刷新(Character);
            }
        }

        public override IEnumerable<Effect> AddPassiveEffectToCharacter() => Effects;

        public override void OnCharacterRespawn(Skill newSkill)
        {
            if (newSkill is not 祝福卡 card) return;
            card.层数 = 层数;
            // Level setter 先于本回调触发 OnEffectGained，此时新卡仍用默认层数；立即按迁移后的层数补齐
            if (card.Character == null) return;
            foreach (Effect effect in card.Effects)
            {
                if (effect is I祝福卡特效 refresh) refresh.强制刷新(card.Character);
            }
        }
    }

    /// <summary>
    /// 卡片设计指南的字段适配工具：
    /// 普攻攻速 → NormalAttack.ExHardnessTime2；技能后摇 → Skill.ExHardnessTime2；
    /// 适应之力 → 按 PrimaryAttribute 写入 ExSTR2/ExAGI2/ExINT2；攻击距离 → ExATR。
    /// </summary>
    public static class 祝福卡工具
    {
        /// <summary>按角色核心属性施加固定点数（适应之力）。</summary>
        public static void 施加核心属性(Character character, double delta)
        {
            switch (character.PrimaryAttribute)
            {
                case PrimaryAttribute.AGI:
                    character.ExAGI2 += delta;
                    break;
                case PrimaryAttribute.INT:
                    character.ExINT2 += delta;
                    break;
                default:
                    character.ExSTR2 += delta;
                    break;
            }
        }

        /// <summary>
        /// 减少全部主动技能的硬直比例（技能后摇提速）。
        /// <para/>delta 为正表示减少：Skill.ExHardnessTime2 正数会增加硬直，故取负号。
        /// 与模组已有的 SkillHardTimeReduce2 保持同样的作用范围（角色技能 + 物品主动技能）。
        /// </summary>
        public static void 减少技能硬直(Character character, double delta)
        {
            foreach (Skill skill in character.Skills) skill.ExHardnessTime2 -= delta;
            foreach (Skill? skill in character.Items.Select(item => item.Skills.Active))
            {
                if (skill != null) skill.ExHardnessTime2 -= delta;
            }
        }
    }

    /// <summary>
    /// 通用属性祝福特效：以"目标值 - 已应用值"做幂等刷新。
    /// <para/>这样即使 <c>OnEffectGained</c> 早于 <c>OnCharacterRespawn</c> 拿到旧层数，
    /// 后续任意一次 <c>OnTimeElapsed</c> 都会把差值补齐，不会漏加也不会重复叠加。
    /// </summary>
    public sealed class 属性祝福特效 : Effect, I祝福卡特效
    {
        private readonly Func<祝福卡, double> _目标;
        private readonly Action<Character, double> _施加;
        private double _已应用;

        public 属性祝福特效(祝福卡 skill, Func<祝福卡, double> 目标, Action<Character, double> 施加) : base(skill)
        {
            _目标 = 目标;
            _施加 = 施加;
        }

        public override string Name => Skill.Name;

        /// <summary>状态栏展示用文本：卡的分层说明 + 实时层数/累计值。</summary>
        public override string Description => 卡.状态化描述;

        private 祝福卡 卡 => (祝福卡)Skill;

        public override void OnEffectGained(HookContext ctx)
        {
            if (ctx.Trigger is Character character) 刷新(character);
        }

        public override void OnTimeElapsed(TimeLapseContext ctx)
        {
            if (ctx.Trigger is Character character) 刷新(character);
        }

        public override void OnTurnStart(TurnContext ctx)
        {
            if (ctx.Trigger is Character character) 刷新(character);
        }

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            if (ctx.Trigger is Character character) 刷新(character);
        }

        public override void OnEffectLost(HookContext ctx)
        {
            if (ctx.Trigger is not Character character || Math.Abs(_已应用) < 1e-9) return;
            _施加(character, -_已应用);
            _已应用 = 0;
        }

        /// <summary>
        /// 复活时序补偿：<c>OnCharacterRespawn</c> 晚于 Level setter 触发的 OnEffectGained，
        /// 迁移后的层数必须立即刷新，否则要等到下一次时间流逝才生效。
        /// </summary>
        public void 强制刷新(Character character) => 刷新(character);

        private void 刷新(Character character)
        {
            double target = _目标(卡);
            double delta = target - _已应用;
            if (Math.Abs(delta) < 1e-9) return;
            _施加(character, delta);
            _已应用 = target;
        }
    }
}
