using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Skills;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「秘术卫士」：魔抗与额外魔抗提升。按全魔法类型桶加值。</summary>
    public sealed class 秘术卫士 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.秘术卫士;
        public override string Name => "秘术卫士";
        public override string Description => $"每层使全类型魔法抗性 +8%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计全类型魔法抗性 +{层数 * 8}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Defense | BlessingTag.Magic | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 秘术卫士()
        {
            // MDF 的桶 setter 自带 Math.Min(1, value) 上限；AddAllValue(负数) 可对称回滚
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.08, (c, d) => c.MDF.AddAllValue(d)));
        }
    }
}
