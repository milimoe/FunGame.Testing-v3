using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 技能增强型：技能伤害提升（施法期标记法，不改技能实现。
    /// 覆盖战技 / 魔法 / 爆发技；多段技能的整段伤害都吃增幅）。
    /// </summary>
    public sealed class 技能专精 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.技能专精;
        public override string Name => "技能专精";
        public override string Description => $"每层使技能造成的伤害 +12%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计技能伤害 +{层数 * 12}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Magic | BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 技能专精()
        {
            Effects.Add(new 技能专精特效(this));
        }
    }

    public sealed class 技能专精特效 : Effect
    {
        private bool _增幅中;

        public 技能专精特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 祝福卡 卡 => (祝福卡)Skill;

        public override BeforeSkillCastedOnStatusResult BeforeSkillCastedOnStatus(SkillCastContext ctx)
        {
            if (ctx.Trigger is Character caster && caster == Skill.Character
                && ctx.Skill is not null
                && ctx.Skill.SkillType is SkillType.Skill or SkillType.SuperSkill or SkillType.Magic)
            {
                _增幅中 = true;
            }
            return default;
        }

        public override void AfterCharacterCastSkill(SkillCastContext ctx)
        {
            if (ctx.Trigger is Character caster && caster == Skill.Character)
            {
                _增幅中 = false;
            }
        }

        public override void OnTimeElapsed(TimeLapseContext ctx)
        {
            _增幅中 = false;
        }

        public override double AlterExpectedDamageBeforeCalculation(DamageContext ctx)
        {
            if (!_增幅中 || ctx.IsNormalAttack) return 0;
            if (ctx.Trigger is not Character actor || actor != Skill.Character) return 0;
            return ctx.Damage * 0.12 * 卡.层数;
        }
    }
}
