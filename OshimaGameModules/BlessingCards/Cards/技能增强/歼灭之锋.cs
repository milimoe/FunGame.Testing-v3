using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using Milimoe.FunGameTesting.OshimaGameModules.Skills;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 定点增幅试点：「歼灭」伤害按比例放大。
    /// <para/>目标技能必须实现 <see cref="I祝福卡增幅目标"/>；本卡不直接改技能字段，
    /// 由 技能增幅特效 按 Skill.Id 懒重绑，复活后自动重新施加。
    /// </summary>
    public sealed class 歼灭之锋 : 祝福卡
    {
        public override long Id => (long)BlessingCardID.歼灭之锋;
        public override string Name => "歼灭之锋";
        public override string Description => $"每层使【歼灭】造成的伤害 +30%，最多 {最大层数} 层。";
        public override string 状态说明 => $"累计【歼灭】伤害 +{层数 * 30}%";
        public override BlessingRarity 稀有度 => BlessingRarity.Prismatic;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Magic;
        public override int 最大层数 => 3;

        public 歼灭之锋()
        {
            Effects.Add(new 技能增幅特效(this, (long)SuperSkillID.歼灭));
        }
    }
}
