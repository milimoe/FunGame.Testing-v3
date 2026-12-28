using FunGame.Core.Api;
using FunGame.Core.Entity;
using Milimoe.OshimaGameModules.Characters;
using Milimoe.FunGameTesting.Others;
using CM = FunGame.Core.Library.Module.CharacterModule;

namespace FunGame.Testing.WebAPI.OshimaGameModules.Modules
{
    /// <summary>
    /// 共享角色模组：Oshima 与 TRPG 两档共用同一批角色类与工厂。
    /// <para/>默认不加载任何 JSON（不再默认读取 <see cref="OshimaGameModuleConstant.General"/> 下的角色配置）；
    /// 需要角色 JSON 的宿主在构造时显式传入自己的模块目录与文件名。
    /// </summary>
    public class CharacterModule : CM
    {
        public override string Name => OshimaGameModuleConstant.Character;
        public override string Description => OshimaGameModuleConstant.Description;
        public override string Version => OshimaGameModuleConstant.Version;
        public override string Author => OshimaGameModuleConstant.Author;
        public Dictionary<string, Character> KnownCharacters { get; } = [];

        /// <summary>
        /// 角色 JSON 的模块目录名；为空表示不加载 JSON。
        /// </summary>
        public string? JsonModuleName { get; }

        /// <summary>
        /// 角色 JSON 的文件名；为空表示不加载 JSON。
        /// </summary>
        public string? JsonFileName { get; }

        public CharacterModule(string? jsonModuleName = null, string? jsonFileName = null)
        {
            JsonModuleName = jsonModuleName;
            JsonFileName = jsonFileName;
        }

        public override Dictionary<string, Character> Characters
        {
            get
            {
                if (string.IsNullOrEmpty(JsonModuleName) || string.IsNullOrEmpty(JsonFileName))
                {
                    return KnownCharacters;
                }
                Dictionary<string, Character> characters = Factory.GetGameModuleInstances<Character>(JsonModuleName, JsonFileName);
                if (KnownCharacters.Count == 0 && characters.Count > 0)
                {
                    foreach (string key in characters.Keys)
                    {
                        KnownCharacters[key] = characters[key];
                    }
                }
                return characters;
            }
        }

        protected override Factory.EntityFactoryDelegate<Character> CharacterFactory()
        {
            return (id, name, args) =>
            {
                return id switch
                {
                    1 => new OshimaShiya(),
                    2 => new XinYin(),
                    3 => new Yang(),
                    4 => new NanGanYu(),
                    5 => new NiuNan(),
                    6 => new DokyoMayor(),
                    7 => new MagicalGirl(),
                    8 => new QingXiang(),
                    9 => new QWQAQW(),
                    10 => new ColdBlue(),
                    11 => new Dddovo(),
                    12 => new Quduoduo(),
                    13 => new ShiYu(),
                    14 => new XReouni(),
                    15 => new Neptune(),
                    16 => new CHAOS(),
                    17 => new Ryuko(),
                    18 => new TheGodK(),
                    _ => null,
                };
            };
        }
    }
}
