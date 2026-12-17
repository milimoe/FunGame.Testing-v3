using System;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.EffectContext;
using FunGame.Core.Model.Framework;

namespace Milimoe.FunGameTesting.OshimaGameModules.BlessingCards.Cards
{
    /// <summary>
    /// 额外机制型「俯冲爆炸」：阵亡后爆炸。
    /// 地图模式：对身边（曼哈顿距离 ≤ 1 格）的存活敌人造成其最大生命 20% 的真实伤害；
    /// 非地图模式：无“身边”概念，随机命中最多 2 个存活敌人。
    /// </summary>
    public sealed class 俯冲爆炸 : 祝福卡
    {
        public const double 伤害比例 = 0.20;
        public const int 非地图目标数 = 2;

        public override long Id => (long)BlessingCardID.俯冲爆炸;
        public override string Name => "俯冲爆炸";
        public override string Description => $"阵亡后爆炸：对身边的敌人造成其最大生命值 {伤害比例 * 100:0.##}% 的真实伤害（非地图模式随机命中 {非地图目标数} 个敌人）。";
        public override BlessingRarity 稀有度 => BlessingRarity.Gold;
        public override BlessingTag 标签 => BlessingTag.Aggression | BlessingTag.Magic;
        public override int 最大层数 => 1;

        public 俯冲爆炸()
        {
            Effects.Add(new 俯冲爆炸特效(this));
        }
    }

    public sealed class 俯冲爆炸特效 : Effect
    {
        public 俯冲爆炸特效(祝福卡 skill) : base(skill) { }

        public override long Id => Skill.Id;
        public override string Name => Skill.Name;
        public override string Description => (Skill as 祝福卡)?.状态化描述 ?? Skill.Description;

        public override void AfterDeathCalculation(DeathContext ctx)
        {
            if (ctx.Trigger is not Character dead || Skill.Character != dead) return;
            if (GamingQueue is null) return;

            List<Character> enemies = [.. GamingQueue.AllCharacters.Where(c =>
                c != dead && c.HP > 0 && !GamingQueue.IsTeammate(dead, c))];
            if (enemies.Count == 0) return;

            List<Character> targets;
            if (GamingQueue.Map is GameMap map && map.GetCharacterCurrentGrid(dead) is Grid deadGrid)
            {
                targets = [.. enemies.Where(enemy =>
                {
                    Grid? grid = map.GetCharacterCurrentGrid(enemy);
                    return grid is not null && GameMap.CalculateManhattanDistance(deadGrid, grid) <= 1;
                })];
            }
            else
            {
                // 非地图模式没有相邻概念：用队列随机源随机选最多 2 个敌人
                targets = [.. enemies.OrderBy(_ => GamingQueue.Random.Next()).Take(俯冲爆炸.非地图目标数)];
            }

            if (targets.Count == 0) return;
            WriteLine($"[ {dead} ] 触发了【俯冲爆炸】！");
            foreach (Character enemy in targets)
            {
                double damage = enemy.MaxHP * 俯冲爆炸.伤害比例;
                WriteLine($"[ {dead} ] 的【俯冲爆炸】对 [ {enemy} ] 造成 {damage:0.##} 点真实伤害！");
                DamageToEnemy(dead, enemy, DamageType.True, MagicType.None, damage, new DamageCalculationOptions(dead)
                {
                    TriggerEffects = false
                });
            }
        }
    }
}
