using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「尤里卡」：法强转技能急速。回合制中简化为固定冷却缩减。</summary>
    public sealed class 尤里卡 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.尤里卡;
        public override string Name => "尤里卡";
        public override string Description => $"每层使冷却缩减 +15%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计冷却缩减 +{层数 * 15}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Prismatic;
        public override BlessingTag 标签 => BlessingTag.Magic | BlessingTag.Utility;
        public override int 最大层数 => 3;

        public 尤里卡()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.15, (c, d) => c.ExCDR += d));
        }
    }
}
