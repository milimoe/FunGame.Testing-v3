using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>数值提升型：物理穿透。</summary>
    public sealed class 破甲 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.破甲;
        public override string Name => "破甲";
        public override string Description => $"每层使物理穿透 +6%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计物理穿透 +{层数 * 6}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 破甲()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.06, (c, d) => c.PhysicalPenetration += d));
        }
    }
}
