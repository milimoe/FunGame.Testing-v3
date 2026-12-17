using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Skills;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「致命一击」方向：暴击伤害加成。</summary>
    public sealed class 致命打击 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.致命打击;
        public override string Name => "致命打击";
        public override string Description => $"每层使暴击伤害 +25%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计暴击伤害 +{层数 * 25}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 致命打击()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.25, (c, d) => c.ExCritDMG += d));
        }
    }
}
