using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>地图专属：家园卫士。非地图模式没有移动距离概念，由卡池过滤。</summary>
    public sealed class 家园卫士 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.家园卫士;
        public override string Name => "家园卫士";
        public override string Description => $"每层使移动距离 +1 格、行动速度 +15，最多 {最大层数} 层（仅地图模式）。";
        public override string 状态说明 => $"累计移动距离 +{层数} 格、速度 +{层数 * 15}";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Utility | BlessingTag.Map;
        public override int 最大层数 => 3;

        public 家园卫士()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数, (c, d) =>
            {
                c.ExMOV += (int)d;
                c.ExSPD += d * 15;
            }));
        }
    }
}
