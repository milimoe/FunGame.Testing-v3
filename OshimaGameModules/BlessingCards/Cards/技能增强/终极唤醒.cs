using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 技能增强型「终极唤醒」：施放爆发技后刷新所有基础技能（战技/魔法）冷却，每局有次数上限。
    /// 已使用次数存 Skill 本体，复活后迁移保留。
    /// </summary>
    public sealed class 终极唤醒 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.终极唤醒;
        public override string Name => "终极唤醒";
        public override string Description => $"每层使每局可触发 1 次：施放爆发技后立即刷新所有战技与魔法的冷却，最多 {最大层数} 层。";
        public override BlessingRarity 稀有度 => BlessingRarity.Prismatic;
        public override BlessingTag 标签 => BlessingTag.Magic | BlessingTag.Stack;
        public override int 最大层数 => 2;

        public int 已使用次数 { get; set; } = 0;

        public override string 状态说明 => $"已使用 {已使用次数}/{层数} 次，剩余 {Math.Max(0, 层数 - 已使用次数)} 次";

        public 终极唤醒()
        {
            Effects.Add(new 终极唤醒特效(this));
        }

        public override void OnCharacterRespawn(Skill newSkill)
        {
            if (newSkill is 终极唤醒 card)
            {
                card.已使用次数 = 已使用次数;
            }
            base.OnCharacterRespawn(newSkill);
        }
    }

    public sealed class 终极唤醒特效 : Effect
    {
        public 终极唤醒特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 终极唤醒 卡 => (终极唤醒)Skill;

        public override void AfterCharacterCastSkill(SkillCastContext ctx)
        {
            if (ctx.Trigger is not Character caster || caster != Skill.Character) return;
            if (ctx.Skill is not Skill castSkill || castSkill.SkillType != SkillType.SuperSkill) return;
            if (卡.已使用次数 >= 卡.层数) return;

            卡.已使用次数++;
            int refreshed = 0;
            foreach (Skill skill in caster.Skills)
            {
                if (skill.SkillType is SkillType.Skill or SkillType.Magic && skill.CurrentCD > 0)
                {
                    skill.CurrentCD = 0;
                    skill.Enable = true;
                    refreshed++;
                }
            }
            WriteLine($"[ {caster} ] 的【终极唤醒】触发，刷新了 {refreshed} 个基础技能冷却（本局第 {卡.已使用次数}/{卡.层数} 次）。");
        }
    }
}
