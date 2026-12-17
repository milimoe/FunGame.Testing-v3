using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 原表「屹立不倒」：基于已损失生命值获得生命偷取与攻击速度。
    /// <para/>回合制映射：生命偷取 → <see cref="Character.Lifesteal"/>；攻速 → 普攻硬直减少（<see cref="NormalAttack.ExHardnessTime2"/>，负数减少）。
    /// 加成为动态值，随 HP 变化在回合开始/受伤后/时间流逝时幂等刷新。
    /// </summary>
    public sealed class 屹立不倒 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.屹立不倒;
        public override string Name => "屹立不倒";
        public override string Description => $"每层基于已损失生命值比例，最多获得 8% 生命偷取与 6% 普攻硬直减少，最多 {最大层数} 层。";
        public override string 状态说明
        {
            get
            {
                double ratio = 已损比例(this);
                return $"已损生命 {ratio * 100:0.##}%，当前生命偷取 +{ratio * 层数 * 8:0.##}%、普攻硬直减少 {ratio * 层数 * 6:0.##}%";
            }
        }
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 屹立不倒()
        {
            // 目标值随当前已损生命比例线性缩放；生命偷取与硬直减少共用同一差值
            Effects.Add(new 属性祝福特效(this, s => 已损比例(s) * s.层数, (c, d) =>
            {
                c.Lifesteal += d * 0.08;
                c.NormalAttack.ExHardnessTime2 -= d * 0.06;
            }));
        }

        private static double 已损比例(祝福卡 card)
        {
            if (card.Character is not Character character || character.MaxHP <= 0) return 0;
            return Math.Clamp(1 - character.HP / character.MaxHP, 0, 1);
        }
    }
}
