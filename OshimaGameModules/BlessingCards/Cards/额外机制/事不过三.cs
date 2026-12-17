using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 额外机制型：每第 3 次普通攻击附加真实伤害，且每次触发后永久提升该真伤。
    /// 计数与累计提升存 Skill 本体，复活后迁移保留。
    /// </summary>
    public sealed class 事不过三 : 祝福卡
    {
        public const int 触发间隔 = 3;

        public override long Id => (long)BlessingCardID.事不过三;
        public override string Name => "事不过三";
        public override string Description => $"每层使每第 {触发间隔} 次普通攻击的基础真实伤害 +15（初始 20），且每次触发后永久提升 +5（最多 {最大层数} 层）。";
        public override BlessingRarity 稀有度 => BlessingRarity.Prismatic;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public int 攻击计数 { get; set; } = 0;

        /// <summary>已永久累计的真伤提升值。</summary>
        public double 累计提升 { get; set; } = 0;

        public override string 状态说明 => $"攻击计数 {攻击计数}/{触发间隔}，累计真伤提升 {累计提升:0.##}，下一次真伤 {20 + 层数 * 15 + 累计提升:0.##}";

        public 事不过三()
        {
            Effects.Add(new 事不过三特效(this));
        }

        public override void OnCharacterRespawn(Skill newSkill)
        {
            if (newSkill is 事不过三 card)
            {
                card.攻击计数 = 攻击计数;
                card.累计提升 = 累计提升;
            }
            base.OnCharacterRespawn(newSkill);
        }
    }

    public sealed class 事不过三特效 : Effect
    {
        public 事不过三特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 事不过三 卡 => (事不过三)Skill;

        public override void AfterDamageCalculation(DamageContext ctx)
        {
            if (ctx.Trigger is not Character actor || ctx.Enemy is not Character enemy) return;
            if (Skill.Character != actor || !ctx.IsNormalAttack || ctx.ActualDamage <= 0) return;
            if (ctx.DamageResult is not (DamageResult.Normal or DamageResult.Critical)) return;
            if (enemy.HP <= 0) return;

            卡.攻击计数++;
            if (卡.攻击计数 < 事不过三.触发间隔) return;
            卡.攻击计数 = 0;

            double 伤害 = 20 + 卡.层数 * 15 + 卡.累计提升;
            卡.累计提升 += 5 * 卡.层数;
            WriteLine($"[ {actor} ] 发动了【事不过三】！对 [ {enemy} ] 造成 {伤害:0.##} 点真实伤害（已累计提升 {卡.累计提升:0.##} 点）。");
            DamageToEnemy(actor, enemy, DamageType.True, MagicType.None, 伤害, new DamageCalculationOptions(actor)
            {
                TriggerEffects = false
            });
        }
    }
}
