using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>地图专属：远射天资。非地图模式没有攻击距离概念，由卡池过滤。</summary>
    public sealed class 远射天资 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.远射天资;
        public override string Name => "远射天资";
        public override string Description => $"每层使移动距离 +1 格、攻击距离 +1 格，最多 {最大层数} 层（仅地图模式）。";
        public override string 状态说明 => $"累计移动距离 +{层数} 格、攻击距离 +{层数} 格";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Map;
        public override int 最大层数 => 3;

        public 远射天资()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数, (c, d) =>
            {
                c.ExMOV += (int)d;
                c.ExATR += (int)d;
            }));
        }
    }
}
