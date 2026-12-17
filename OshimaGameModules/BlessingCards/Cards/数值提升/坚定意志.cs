using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    public sealed class 坚定意志 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.坚定意志;
        public override string Name => "坚定意志";
        public override string Description => $"每层使防御力 +20%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计防御力 +{层数 * 20}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 坚定意志()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.20, (c, d) => c.ExDEFPercentage += d));
        }
    }
}
