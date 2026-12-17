using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「循环往复」：技能命中获得技能急速。回合制映射为技能硬直减少（后摇提速）。</summary>
    public sealed class 循环往复 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.循环往复;
        public override string Name => "循环往复";
        public override string Description => $"每层使所有主动技能硬直时间减少 6%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计主动技能硬直时间减少 {层数 * 6}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Magic | BlessingTag.Utility | BlessingTag.Stack;
        public override int 最大层数 => 3;

        public 循环往复()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数 * 0.06, 祝福卡工具.减少技能硬直));
        }
    }
}
