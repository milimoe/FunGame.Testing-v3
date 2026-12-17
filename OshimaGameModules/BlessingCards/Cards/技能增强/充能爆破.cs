using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 技能增强型：技能命中敌人叠加充能，满层缩短非爆发类主动技能冷却。
    /// 充能层数存 Skill 本体，复活后迁移。
    /// </summary>
    public sealed class 充能爆破 : 祝福卡
    {
        public const int 满层 = 5;

        public override long Id => (long)BlessingCardID.充能爆破;
        public override string Name => "充能爆破";
        public override string Description => $"每层使技能命中敌人时叠加 1 层充能（满 {满层} 层触发），触发时使所有战技/魔法的剩余冷却减少 2 秒，最多 {最大层数} 层。";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Magic | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public int 充能 { get; set; } = 0;

        public override string 状态说明 => $"当前充能 {充能}/{满层}，满层缩减冷却 {层数 * 2} 秒";

        public 充能爆破()
        {
            Effects.Add(new 充能爆破特效(this));
        }

        public override void OnCharacterRespawn(Skill newSkill)
        {
            if (newSkill is 充能爆破 card)
            {
                card.充能 = 充能;
            }
            base.OnCharacterRespawn(newSkill);
        }
    }

    public sealed class 充能爆破特效 : Effect
    {
        public 充能爆破特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 充能爆破 卡 => (充能爆破)Skill;

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            if (ctx.Trigger is not Character actor) return;
            if (Skill.Character != actor || ctx.IsNormalAttack || ctx.ActualDamage <= 0) return;

            卡.充能++;
            if (卡.充能 < 充能爆破.满层) return;
            卡.充能 = 0;

            double 缩减 = 2.0 * 卡.层数;
            foreach (Skill skill in actor.Skills)
            {
                if (skill.SkillType is SkillType.Skill or SkillType.Magic && skill.CurrentCD > 0)
                {
                    skill.CurrentCD -= 缩减;
                    if (skill.CurrentCD <= 0)
                    {
                        skill.CurrentCD = 0;
                        skill.Enable = true;
                    }
                }
            }
            WriteLine($"[ {actor} ] 的【充能爆破】触发，战技/魔法冷却缩短 {缩减:0.##} 秒！");
        }
    }
}
