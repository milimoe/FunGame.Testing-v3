using System;
using System.Collections.Generic;
using System.Linq;
using FunGame.Core.Entity;
using FunGame.Core.Model.EffectContext;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards
{
    /// <summary>
    /// 定点技能增幅特效：按 Skill.Id 找到实现 <see cref="I祝福卡增幅目标"/> 的目标技能并施加增幅。
    /// <para/>复活后技能实例会被 Copy 重建、增幅字段回默认值；本 Effect 在 OnTimeElapsed 懒重绑，
    /// 因此不要在 OnCharacterRespawn 中扫描 Skills（此时列表尚未装完）。
    /// </summary>
    public sealed class 技能增幅特效 : Effect, I祝福卡特效
    {
        private readonly long _目标技能Id;
        private Skill? _已绑定;
        private int _已应用层数;

        public 技能增幅特效(祝福卡 skill, long 目标技能Id) : base(skill)
        {
            _目标技能Id = 目标技能Id;
        }

        public override string Name => $"{Skill.Name}·增幅";

        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        private 祝福卡 卡 => (祝福卡)Skill;

        public override void OnEffectGained(HookContext ctx)
        {
            if (ctx.Trigger is Character character) 强制刷新(character);
        }

        public override void OnTimeElapsed(TimeLapseContext ctx)
        {
            if (ctx.Trigger is Character character) 强制刷新(character);
        }

        public override void OnEffectLost(HookContext ctx) => 撤销();

        public void 强制刷新(Character character)
        {
            // 复活中间态：Skills 可能还没装完；找不到目标就先撤销，等下一次时间流逝重绑
            Skill? target = character.Skills.FirstOrDefault(s =>
                s.Id == _目标技能Id && s is I祝福卡增幅目标);

            if (target == null)
            {
                撤销();
                return;
            }

            int layers = 卡.层数;
            if (ReferenceEquals(target, _已绑定) && _已应用层数 == layers) return;

            撤销();
            ((I祝福卡增幅目标)target).施加增幅(new 祝福增幅状态(layers, 卡.稀有度, Skill.Id));
            _已绑定 = target;
            _已应用层数 = layers;
        }

        private void 撤销()
        {
            if (_已绑定 is I祝福卡增幅目标 target) target.撤销增幅();
            _已绑定 = null;
            _已应用层数 = 0;
        }
    }
}
