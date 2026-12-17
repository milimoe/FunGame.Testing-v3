using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.EffectResult;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>数值提升型：闪避率。</summary>
    public sealed class 灵巧 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.灵巧;
        public override string Name => "灵巧";
        public override string Description => $"每层使闪避率 +4%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计闪避率 +{层数 * 4}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 灵巧()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.04, (c, d) => c.ExEvadeRate += d));
        }
    }
}
