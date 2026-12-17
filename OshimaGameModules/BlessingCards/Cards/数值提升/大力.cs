using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    public sealed class 大力 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.大力;
        public override string Name => "大力";
        public override string Description => $"每层使攻击力 +20%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计攻击力 +{层数 * 20}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 大力()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.20, (c, d) => c.ExATKPercentage += d));
        }
    }
}
