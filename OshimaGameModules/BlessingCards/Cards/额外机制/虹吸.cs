using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「虹吸」：选定技能对敌伤害的一部分转化为治疗。此处作用于所有技能伤害。</summary>
    public sealed class 虹吸 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.虹吸;
        public override string Name => "虹吸";
        public override string Description => $"每层使技能伤害的 10% 转化为自身治疗，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计技能伤害转化治疗比例 {层数 * 10}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Utility | BlessingTag.Magic | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 虹吸()
        {
            Effects.Add(new 虹吸特效(this));
        }
    }

    public sealed class 虹吸特效 : Effect
    {
        public 虹吸特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 祝福卡 卡 => (祝福卡)Skill;

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            if (ctx.Trigger is not Character actor || actor != Skill.Character) return;
            // 仅技能伤害；普攻不计入
            if (ctx.IsNormalAttack || ctx.ActualDamage <= 0) return;
            HealToTarget(actor, actor, ctx.ActualDamage * 0.10 * 卡.层数);
        }
    }
}
