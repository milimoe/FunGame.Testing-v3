using FunGame.Core.Api;
using FunGame.Core.Entity;
using Milimoe.FunGameTesting.Others;
using IM = FunGame.Core.Library.Module.ItemModule;

namespace FunGame.Testing.WebAPI.OshimaGameModules.Modules
{
    /// <summary>
    /// TRPG 数值档专属物品模组。
    /// <para/>不读取 Oshima 的 <c>modules/oshima-studios/oshima.fungame.items.json</c>，
    /// 而是读取 TRPG 自己的物品数值 JSON（<see cref="OshimaGameModuleConstant.TrpgGeneral"/> /
    /// <see cref="OshimaGameModuleConstant.TrpgItem"/>）；注册的物品类按适配进度逐步加入。
    /// </summary>
    public class TrpgItemModule : IM
    {
        public override string Name => OshimaGameModuleConstant.TrpgItem;
        public override string Description => OshimaGameModuleConstant.Description;
        public override string Version => OshimaGameModuleConstant.Version;
        public override string Author => OshimaGameModuleConstant.Author;
        public Dictionary<string, Item> KnownItems { get; } = [];

        public override Dictionary<string, Item> Items
        {
            get
            {
                Dictionary<string, Item> items = Factory.GetGameModuleInstances<Item>(OshimaGameModuleConstant.TrpgGeneral, OshimaGameModuleConstant.TrpgItem);
                if (KnownItems.Count == 0 && items.Count > 0)
                {
                    foreach (string key in items.Keys)
                    {
                        KnownItems[key] = items[key];
                    }
                }
                return items;
            }
        }

        protected override Factory.EntityFactoryDelegate<Item> ItemFactory()
        {
            // TRPG 物品尚未适配：不注册任何 Oshima 物品，避免 Oshima 数值 JSON / 代码物品漏入 TRPG 档；
            // 每适配一个物品在此显式添加分支。
            return (id, name, args) => id switch
            {
                _ => null
            };
        }
    }
}
