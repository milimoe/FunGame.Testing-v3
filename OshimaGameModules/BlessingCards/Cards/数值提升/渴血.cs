using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Skills;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「渴血」：生命偷取。注意 Core 字段名为 Lifesteal（非 ExLifesteal）。</summary>
    public sealed class 渴血 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.渴血;
        public override string Name => "渴血";
        public override string Description => $"每层使生命偷取 +8%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计生命偷取 +{层数 * 8}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 渴血()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.08, (c, d) => c.Lifesteal += d));
        }
    }
}
