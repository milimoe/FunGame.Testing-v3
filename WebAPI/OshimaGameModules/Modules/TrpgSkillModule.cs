using FunGame.Core.Api;
using FunGame.Core.Entity;
using Milimoe.FunGameTesting.Others;
using Milimoe.OshimaGameModules.Effects.OpenEffects;
using SM = FunGame.Core.Library.Module.SkillModule;

namespace FunGame.Testing.WebAPI.OshimaGameModules.Modules
{
    /// <summary>
    /// TRPG 数值档专属技能模组。
    /// <para/>与 Oshima 的 <see cref="SkillModule"/> 独立：注册的技能/效果类随适配进度逐步加入，
    /// 内容 JSON 读取 TRPG 自己的目录（<see cref="OshimaGameModuleConstant.TrpgGeneral"/> /
    /// <see cref="OshimaGameModuleConstant.TrpgSkill"/>），不读取 Oshima 的配置。
    /// </summary>
    public class TrpgSkillModule : SM
    {
        public override string Name => OshimaGameModuleConstant.TrpgSkill;
        public override string Description => OshimaGameModuleConstant.Description;
        public override string Version => OshimaGameModuleConstant.Version;
        public override string Author => OshimaGameModuleConstant.Author;
        public Dictionary<string, Skill> KnownSkills { get; } = [];

        public override Dictionary<string, Skill> Skills
        {
            get
            {
                Dictionary<string, Skill> skills = Factory.GetGameModuleInstances<Skill>(OshimaGameModuleConstant.TrpgGeneral, OshimaGameModuleConstant.TrpgSkill);
                if (KnownSkills.Count == 0 && skills.Count > 0)
                {
                    foreach (string key in skills.Keys)
                    {
                        KnownSkills[key] = skills[key];
                    }
                }
                return skills;
            }
        }

        protected override Factory.EntityFactoryDelegate<Skill> SkillFactory()
        {
            // TRPG 技能尚未适配：不注册任何 Oshima 技能，避免 Oshima 数值漏入 TRPG 档；
            // 每适配一个技能在此显式添加分支，例如：(long)MagicID.火之矢 => new 火之矢(),
            return (id, name, args) => id switch
            {
                _ => null
            };
        }

        protected override Factory.EffectFactoryDelegate EffectFactory()
        {
            // TRPG 技能/物品效果适配后在此注册对应 Effect 分支
            return (id, name, skill, args) => (EffectID)id switch
            {
                _ => null
            };
        }
    }
}
