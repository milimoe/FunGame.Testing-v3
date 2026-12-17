using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「歌利亚巨人」：生命与适应之力。适应之力映射为核心属性。</summary>
    public sealed class 歌利亚之血 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.歌利亚之血;
        public override string Name => "歌利亚之血";
        public override string Description => $"每层使最大生命值 +15%、核心属性 +2 点，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计最大生命值 +{层数 * 15}%、核心属性 +{层数 * 2} 点";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 歌利亚之血()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数, (c, d) =>
            {
                c.ExHPPercentage += d * 0.15;
                祝福卡工具.施加核心属性(c, d * 2.0);
            }));
        }
    }
}
