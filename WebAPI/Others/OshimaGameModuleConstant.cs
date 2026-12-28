namespace Milimoe.FunGameTesting.Others
{
    public class OshimaGameModuleConstant
    {
        public const string General = "oshima-studios";
        public const string WebAPI = "oshima.fungame.webapi";
        public const string FastAuto = "oshima.fungame.fastauto";
        public const string Character = "oshima.fungame.characters";
        public const string Skill = "oshima.fungame.skills";
        public const string Item = "oshima.fungame.items";
        public const string Description = "Oshima Studios Presents";
        public const string Version = "1.0.0";
        public const string Author = "Oshima Studios";
        public const string FastAutoMap = "oshima.fungame.fastauto.map";
        public const string Anonymous = "oshima.fungame.anonymous";
        public const string AnonymousMap = "oshima.fungame.anonymous.map";
        public const string Server = "oshima.fungame.server";

        // TRPG 数值档专属内容命名空间：与 Oshima 存量内容隔离，模组 JSON 放在 modules/<TrpgGeneral>/ 下
        public const string TrpgGeneral = "trpg";
        public const string TrpgCharacter = "trpg.fungame.characters";
        public const string TrpgSkill = "trpg.fungame.skills";
        public const string TrpgItem = "trpg.fungame.items";

        /// <summary>
        /// 临时调试开关：启用后在模块加载期应用 TRPG 数值档（正式接入由宿主加载期调用 OshimaBalanceProfiles.Apply 决定）。
        /// </summary>
        public static bool TRPGNumericMode { get; set; } = false;
    }
}
