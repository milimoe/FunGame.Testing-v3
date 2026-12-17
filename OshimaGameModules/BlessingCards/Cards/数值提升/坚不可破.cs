using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Skills;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「坚不可破」：护甲与额外护甲提升。回合制映射为物理减伤。</summary>
    public sealed class 坚不可破 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.坚不可破;
        public override string Name => "坚不可破";
        public override string Description => $"每层使物理伤害减免 +8%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计物理伤害减免 +{层数 * 8}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 坚不可破()
        {
            // ExPDR 并入 PDR，PDR 自带 Math.Min(1, ...) 上限
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.08, (c, d) => c.ExPDR += d));
        }
    }
}
