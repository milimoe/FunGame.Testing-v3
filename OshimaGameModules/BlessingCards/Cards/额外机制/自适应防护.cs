using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 原表「自适应防护」：按承受的伤害类型获得对应抗性。
    /// <para/>物理伤害叠加物理防护层数（护甲%），魔法伤害叠加魔法防护层数（全类型魔抗%）。
    /// 层数存 Skill 本体，复活时由 <see cref="OnCharacterRespawn"/> 迁移；属性加成由特效按差值幂等刷新。
    /// </summary>
    public sealed class 自适应防护 : 祝福卡
    {
        public const int 每类上限 = 6;

        public override long Id => (long)BlessingCardID.自适应防护;
        public override string Name => "自适应防护";
        public override string Description => $"受到物理/魔法伤害时对应叠加 1 层物理/魔法防护（每类上限 {每类上限} 层）；每 1 层卡牌使每层防护提供 2% 对应护甲/全魔抗，卡牌最多 {最大层数} 层。";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Magic | BlessingTag.Stack;
        public override int 最大层数 => 3;

        /// <summary>物理防护层数（受到物理伤害累积）。</summary>
        public int 物理层数 { get; set; } = 0;

        /// <summary>魔法防护层数（受到魔法伤害累积）。</summary>
        public int 魔法层数 { get; set; } = 0;

        public override string 状态说明 => $"物理防护 {物理层数}/{每类上限} 层（护甲 +{物理层数 * 2 * 层数}%），魔法防护 {魔法层数}/{每类上限} 层（全魔抗 +{魔法层数 * 2 * 层数}%）";

        public 自适应防护()
        {
            Effects.Add(new 自适应防护特效(this));
        }

        public override void OnCharacterRespawn(Skill newSkill)
        {
            if (newSkill is 自适应防护 card)
            {
                card.物理层数 = 物理层数;
                card.魔法层数 = 魔法层数;
            }
            base.OnCharacterRespawn(newSkill);
        }
    }

    public sealed class 自适应防护特效 : Effect, I祝福卡特效
    {
        private double _已应用物抗;
        private double _已应用魔抗;

        public 自适应防护特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 自适应防护 卡 => (自适应防护)Skill;

        public override void OnEffectGained(HookContext ctx)
        {
            if (ctx.Trigger is Character character) 强制刷新(character);
        }

        public override void OnTimeElapsed(TimeLapseContext ctx)
        {
            if (ctx.Trigger is Character character) 强制刷新(character);
        }

        public override void OnTurnStart(TurnContext ctx)
        {
            if (ctx.Trigger is Character character) 强制刷新(character);
        }

        public override void OnEffectLost(HookContext ctx)
        {
            if (ctx.Trigger is not Character character) return;
            if (Math.Abs(_已应用物抗) > 1e-9)
            {
                character.ExDEFPercentage -= _已应用物抗;
                _已应用物抗 = 0;
            }
            if (Math.Abs(_已应用魔抗) > 1e-9)
            {
                character.MDF.AddAllValue(-_已应用魔抗);
                _已应用魔抗 = 0;
            }
        }

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            // 受伤者是自己：ctx.Enemy 是受击方，ctx.Trigger 是攻击方
            if (ctx.Enemy is not Character self || Skill.Character != self) return;
            if (ctx.ActualDamage <= 0) return;
            if (ctx.Trigger is Character attacker && attacker == self) return;

            bool changed = false;
            switch (ctx.DamageType)
            {
                case DamageType.Physical:
                    if (卡.物理层数 < 自适应防护.每类上限) { 卡.物理层数++; changed = true; }
                    break;
                case DamageType.Magical:
                    if (卡.魔法层数 < 自适应防护.每类上限) { 卡.魔法层数++; changed = true; }
                    break;
                default:
                    return;
            }
            if (changed) 强制刷新(self);
        }

        public void 强制刷新(Character character)
        {
            double 物 = 卡.物理层数 * 0.02 * 卡.层数;
            double 魔 = 卡.魔法层数 * 0.02 * 卡.层数;

            double delta物 = 物 - _已应用物抗;
            if (Math.Abs(delta物) > 1e-9)
            {
                character.ExDEFPercentage += delta物;
                _已应用物抗 = 物;
            }

            double delta魔 = 魔 - _已应用魔抗;
            if (Math.Abs(delta魔) > 1e-9)
            {
                character.MDF.AddAllValue(delta魔);
                _已应用魔抗 = 魔;
            }
        }
    }
}
