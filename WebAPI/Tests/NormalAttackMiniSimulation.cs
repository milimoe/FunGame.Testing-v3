using System.Globalization;
using FunGame.Core.Entity;
using FunGame.Core.Library.Constant;
using FunGame.Core.Model.Framework;
using FunGame.Core.Model.Queue;
using Milimoe.OshimaGameModules.Balance;
using Milimoe.OshimaGameModules.Characters;

namespace Milimoe.FunGameTesting.Tests
{
    /// <summary>
    /// 只含普通攻击的最小测试模拟：
    /// <para/>· 复用 Core 的 <see cref="TeamGamingQueue"/> 与标准回合驱动（NextCharacter → ProcessTurn → TimeLapse）；
    /// <para/>· 4 名角色 2v2，无技能 / 无物品 / 无地图 / 无空投 / 无祝福卡，确保数值只来自平衡常数与角色面板；
    /// <para/>· 用事件强制每次决策只选择普通攻击（不可攻击时结束回合），并输出面板、逐次伤害与统计；
    /// <para/>· 在技能与物品适配 TRPG 数值前，用于验证平衡常数与角色面板。
    /// <para/>用法：<c>WebAPI --test-mini [--mini-profile=trpg|oshima] [--mini-levels=1,6,12] [--mini-na=1] [--mini-seed=N] [--mini-verbose]</c>
    /// </summary>
    public static class NormalAttackMiniSimulation
    {
        private const int DefaultLevel = 1;
        private const int DefaultNormalAttackLevel = 1;
        private const int DefaultMaxTurns = 10000;
        private const int DefaultSeed = 20261228;

        public static int Run(string[] args)
        {
            string profileId = OptionalArg(args, "--mini-profile=") ?? OshimaBalanceProfiles.TrpgId;
            string levelsRaw = OptionalArg(args, "--mini-levels=") ?? OptionalArg(args, "--mini-level=") ?? DefaultLevel.ToString(CultureInfo.InvariantCulture);
            int naLevel = ParseInt(OptionalArg(args, "--mini-na="), DefaultNormalAttackLevel);
            int seed = ParseInt(OptionalArg(args, "--mini-seed="), DefaultSeed);
            int maxTurns = ParseInt(OptionalArg(args, "--mini-turns="), DefaultMaxTurns);
            bool verbose = args.Contains("--mini-verbose");

            if (!OshimaBalanceProfiles.TryGet(profileId, out BalanceProfile profile))
            {
                Console.WriteLine($"未知数值档：{profileId}（可用：{OshimaBalanceProfiles.OshimaId} / {OshimaBalanceProfiles.TrpgId}）");
                return 1;
            }

            List<int> levels = [];
            foreach (string part in levelsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(part, out int level) || level < 1)
                {
                    Console.WriteLine($"无效等级：{part}");
                    return 1;
                }
                levels.Add(level);
            }
            if (levels.Count == 0)
            {
                levels.Add(DefaultLevel);
            }

            // 加载期单点装配：之后构造的角色都捕获该档的平衡常数实例
            OshimaBalanceProfiles.Apply(profile);

            bool allOk = true;
            foreach (int level in levels)
            {
                if (!Simulate(profile, level, naLevel, seed, maxTurns, verbose))
                {
                    allOk = false;
                }
                Console.WriteLine();
            }
            Console.WriteLine(allOk ? "=== 普攻最小模拟：全部通过 ===" : "=== 普攻最小模拟：存在失败项 ===");
            return allOk ? 0 : 1;
        }

        private static bool Simulate(BalanceProfile profile, int level, int naLevel, int seed, int maxTurns, bool verbose)
        {
            List<Character> team1 = [new OshimaShiya(), new XinYin()];
            List<Character> team2 = [new ColdBlue(), new QingXiang()];
            List<Character> characters = [.. team1, .. team2];

            Console.WriteLine($"=== 普攻最小模拟 | 档位={profile.Id} v{profile.Version} | 角色Lv{level} | 普攻Lv{naLevel} | seed={seed} ===");
            foreach (Character c in characters)
            {
                if (c.Skills.Count > 0 || c.Items.Count > 0)
                {
                    Console.WriteLine($"  [失败] {c} 初始不应携带技能或物品（Skills={c.Skills.Count}, Items={c.Items.Count}）");
                    return false;
                }
                c.Level = level;
                c.NormalAttack.Level = naLevel;
                c.Recovery();
                Console.WriteLine($"  {c}（{(team1.Contains(c) ? "T1" : "T2")}） HP={I(c.MaxHP)} MP={I(c.MaxMP)} ATK={I(c.ATK)} 物减={I(c.FPDR)} 魔减={I(c.FMDR)} SPD={I(c.SPD)} 行动系数={I(c.ActionCoefficient * 100)}% 普攻硬直={I(c.NormalAttack.RealHardnessTime)}");
            }

            TeamGamingQueue queue = new(characters, text => { if (verbose) Console.WriteLine(text); }, seed: seed)
            {
                MaxRespawnTimes = 0,
                MaxScoreToWin = 0,
                UseQueueProtected = false
            };
            queue.AddTeam("T1", team1);
            queue.AddTeam("T2", team2);
            queue.InitActionQueue();
            queue.SetCharactersToAIControl(false, characters);

            // 强制只选普通攻击：决策点与配额允许则普攻，否则结束回合
            queue.DecideActionEvent += ctx =>
            {
                DecisionPoints? dp = ctx.DP;
                if (dp == null)
                {
                    return CharacterActionType.EndTurn;
                }
                EquilibriumConstant eq = queue.GameplayEquilibriumConstant;
                bool canAttack = dp.CurrentDecisionPoints >= eq.DecisionPointsCostNormalAttack
                    && dp.CheckActionTypeQuota(CharacterActionType.NormalAttack)
                    && ctx.Enemys.Any(e => e.HP > 0);
                return canAttack ? CharacterActionType.NormalAttack : CharacterActionType.EndTurn;
            };

            // 目标选择：可攻击敌人中当前生命最低者（确定性）
            queue.SelectNormalAttackTargetsEvent += ctx =>
            {
                Character? target = ctx.Enemys
                    .Where(e => e.HP > 0)
                    .OrderBy(e => e.HP)
                    .ThenBy(e => characters.IndexOf(e))
                    .FirstOrDefault();
                return target == null ? [] : [target];
            };

            int turns = 0;
            int attacks = 0;
            bool onlyNormalAttack = true;
            while (turns < maxTurns && !queue.GameOver)
            {
                Character? actor = queue.NextCharacter();
                if (actor == null)
                {
                    break;
                }

                bool ended = queue.ProcessTurn(actor);
                turns++;

                foreach (ActionRecord action in queue.LastRound.Actions)
                {
                    if (action.ActionType == CharacterActionType.NormalAttack)
                    {
                        attacks++;
                        string detail = action.Damages.Count > 0
                            ? string.Join("，", action.Damages.Select(kv => $"{kv.Key} 受到 {I(kv.Value)}（剩余 HP {I(kv.Key.HP)}/{I(kv.Key.MaxHP)}）"))
                            : action.Targets.Count > 0
                                ? $"{string.Join(" / ", action.Targets)} 未造成伤害（闪避或未命中）"
                                : "未造成伤害";
                        Console.WriteLine($"  R{queue.LastRound.Round} t={I(queue.TotalTime)} {action.Actor} 普攻：{detail}");
                    }
                    else if (action.ActionType != CharacterActionType.EndTurn && action.ActionType != CharacterActionType.None)
                    {
                        onlyNormalAttack = false;
                        Console.WriteLine($"  [失败] 出现非普攻行动：{action.ActionType}");
                    }
                }

                queue.TimeLapse();
                if (ended || queue.GameOver)
                {
                    break;
                }
            }

            Console.WriteLine($"--- 结束：{turns} 个行动回合 / 时间 {I(queue.TotalTime)} / 普攻 {attacks} 次 / 游戏结束={queue.GameOver} ---");
            string winners = string.Join(" / ", queue.Teams.Values.Where(t => t.IsWinner).Select(t => t.Name));
            if (winners != "")
            {
                Console.WriteLine($"  胜利队伍：{winners}");
            }
            foreach (Character c in characters)
            {
                queue.CharacterStatistics.TryGetValue(c, out CharacterStatistics? stats);
                Console.WriteLine($"  {c}（{(team1.Contains(c) ? "T1" : "T2")}） 最终 HP={I(c.HP)}/{I(c.MaxHP)}  造成伤害={I(stats?.TotalDamage ?? 0)}  承受伤害={I(stats?.TotalTakenDamage ?? 0)}  击杀={stats?.Kills ?? 0}  死亡={stats?.Deaths ?? 0}  行动回合={stats?.ActionTurn ?? 0}");
            }

            bool ok = onlyNormalAttack && attacks > 0 && queue.GameOver;
            if (!onlyNormalAttack)
            {
                Console.WriteLine("  [失败] 出现了非普通攻击行动");
            }
            if (attacks == 0)
            {
                Console.WriteLine("  [失败] 未发生任何普通攻击");
            }
            if (!queue.GameOver)
            {
                Console.WriteLine($"  [失败] {maxTurns} 个行动回合内未结束战斗");
            }
            Console.WriteLine(ok ? "  [通过] 全部行动均为普通攻击并正常结束" : "  [失败] 模拟未通过");
            return ok;
        }

        /// <summary>
        /// 显示值必须为整数（不管底层实际值，四舍五入显示）。
        /// </summary>
        private static string I(double value)
        {
            return Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        }

        private static string? OptionalArg(string[] args, string prefix)
        {
            string? arg = args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
            return arg?[prefix.Length..];
        }

        private static int ParseInt(string? value, int fallback)
        {
            return int.TryParse(value, out int result) && result > 0 ? result : fallback;
        }
    }
}
