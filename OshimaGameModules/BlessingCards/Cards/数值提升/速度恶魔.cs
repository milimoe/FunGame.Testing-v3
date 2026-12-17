using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「速度恶魔」：攻速映射为普攻硬直减少（比例版，随武器基础硬直缩放）。</summary>
    public sealed class 速度恶魔 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.速度恶魔;
        public override string Name => "速度恶魔";
        public override string Description => $"每层使普攻硬直时间减少 6%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计普攻硬直时间减少 {层数 * 6}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Silver;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 速度恶魔()
        {
            // NormalAttack.ExHardnessTime2 正数增加硬直，负数减少；最终 RealHardnessTime 有 Math.Max(0, ...) 兜底
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.06, (c, d) => c.NormalAttack.ExHardnessTime2 -= d));
        }
    }
}
