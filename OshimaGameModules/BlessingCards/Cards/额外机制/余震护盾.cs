using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>额外机制型：受到伤害后，将伤害的一部分转化为自身混合护盾。</summary>
    public sealed class 余震护盾 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.余震护盾;
        public override string Name => "余震护盾";
        public override string Description => $"每层使受到伤害后获得相当于该次伤害 8% 的混合护盾，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计护盾比例 +{层数 * 8}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 余震护盾()
        {
            Effects.Add(new 余震护盾特效(this));
        }
    }

    public sealed class 余震护盾特效 : Effect
    {
        public 余震护盾特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 祝福卡 卡 => (祝福卡)Skill;

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            if (ctx.Enemy is not Character self || Skill.Character != self) return;
            if (ctx.ActualDamage <= 0) return;
            if (ctx.Trigger is Character attacker && attacker == self) return;

            double shield = ctx.ActualDamage * 0.08 * 卡.层数;
            if (shield <= 0) return;
            self.Shield.Mix += shield;
            GamingQueue?.AddApplyEffects(self, EffectType.Shield);
        }
    }
}
