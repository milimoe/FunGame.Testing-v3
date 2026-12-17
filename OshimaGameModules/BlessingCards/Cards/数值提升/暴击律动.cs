using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>原表「暴击律动」：暴击率 + 攻速叠加。回合制中攻速映射为 SPD。</summary>
    public sealed class 暴击律动 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.暴击律动;
        public override string Name => "暴击律动";
        public override string Description => $"每层使暴击率 +10%、行动速度 +8，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计暴击率 +{层数 * 10}%、速度 +{层数 * 8}";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Stack;
        public override int 最大层数 => 4;

        public 暴击律动()
        {
            Effects.Add(new 属性祝福特效(this, s => s.层数, (c, d) =>
            {
                c.ExCritRate += d * 0.10;
                c.ExSPD += d * 8;
            }));
        }
    }
}
