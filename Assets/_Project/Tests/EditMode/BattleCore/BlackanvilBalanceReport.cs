using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore.Tests
{
    public static class BlackanvilBalanceReport
    {
        public const string Data = "Assets/_Project/CombatData/Chapter2/Resources/Combat/Blackanvil.json";
        public const string Origins = "Assets/_Project/CombatData/Resources/Combat/StartingOrigins.json";
        public const string Report = "Assets/_Project/CombatData/reports/ch2_encounters_balance_report.md";
        const int Seeds = 64;
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Sin/Combat/Chapter 2/Run encounter balance report")]
#endif
        public static void Write()
        {
            var release = PackLoader.Parse(File.ReadAllText(Data));
            var origins = JObject.Parse(File.ReadAllText(Origins));
            var before = release.ToJson();
            // Original playtest values. The paired revision changes only the listed enemy HP.
            var initial = new Dictionary<string,int> {
                {"enemy.lost_miner",38}, {"enemy.frost_javelin",37}, {"enemy.wrath_thug",42},
                {"enemy.oil_grenadier",45}, {"elite.mine_wraith",87}, {"enemy.ember_wraith",34},
                {Blackanvil.Boss,147}
            };
            var report = new StringBuilder("# 黑砧矿镇 · E1–E4 平衡实测\n\n");
            report.AppendLine("每版 4 职业 × 4 遭遇 × 64 种子 = 1,024 场。两版使用相同 1–64 号种子、实际 BattleEngine、原场地与敌方 AI。主角与守誓之灵由固定策略控制，优先合法多目标、避开友伤、利用反应和治疗，必要时接敌。E4 偶数种子携带 C2_08，奇数种子无铁哨。");
            report.AppendLine("\n胜率、四种连锁率的分母均为该格全部 64 场；连锁率指至少触发一次的场次占比。平均回合含败局与超时。预警沿用第一章的 60%–90% 区间。\n");
            var changes = new List<string>();
            foreach (var pair in initial) {
                int final = (int)before["units"][pair.Key]["stats"]["MAX_HP"];
                if (final!=pair.Value) changes.Add(release.DisplayName(pair.Key)+" "+pair.Value+" → "+final);
                before["units"][pair.Key]["stats"]["MAX_HP"] = pair.Value;
            }
            report.AppendLine("本轮敌方生命调整（HP）"+string.Join("，",changes)+"。\n");
            var baseline = PackLoader.Parse(before.ToString());
            foreach (var version in new[]{baseline, release}) {
                report.AppendLine(version==baseline ? "## 调整前\n" : "## 调整后\n");
                report.AppendLine("|遭遇|职业|胜 / 负 / 超时|胜率|平均回合|碎冰|燃油|淬火|灰闪|预警|\n|---|---|---|---:|---:|---:|---:|---:|---:|---|");
                var curves = new List<string>();
                foreach(var encounter in BlackanvilSimulation.Encounters)
                    foreach(var origin in StartingOrigins.Ids) {
                        var noWhistle=Blackanvil.Select(version,origins,encounter,origin);
                        var whistle=encounter==Blackanvil.Furnace ? Blackanvil.Select(version,origins,encounter,origin,new[]{Blackanvil.WhistleFlag}) : noWhistle;
                        var games=new BlackanvilSimulation.Result[Seeds];
                        Parallel.For(0,Seeds,new ParallelOptions{MaxDegreeOfParallelism=8},i=>
                            games[i]=BlackanvilSimulation.Run((i+1)%2==0?whistle:noWhistle,encounter,(uint)i+1,
                                choose: engine => BlackanvilSimulation.Choose(engine, BlackanvilSimulation.SluicePolicy.Immediate)));
                        var wins=games.Count(r=>r.Winner=="Player");
                        var losses=games.Count(r=>r.Winner=="Defeat");
                        string P(int n,int total) => total==0 ? "—" : (100.0*n/total).ToString("F1",CultureInfo.InvariantCulture)+"%";
                        var rates=new[]{"shatter_to_water","oil_ignite","quench_steam","ash_flash"}.Select(k=>P(games.Count(r=>r.Reactions.Contains(k)),Seeds));
                        var flag=wins>.9*Seeds?"偏强":wins<.6*Seeds?"偏弱":"区间内";
                        report.AppendLine(FormattableString.Invariant($"|E{Array.IndexOf(BlackanvilSimulation.Encounters,encounter)+1}|{versionName(origin)}|{wins} / {losses} / {Seeds-wins-losses}|{P(wins,Seeds)}|{games.Average(r=>r.Rounds):F2}|{string.Join("|",rates)}|{flag}|"));
                        string versionName(string id)=>noWhistle.DisplayName(id);
                        if(encounter!=Blackanvil.Furnace)continue;
                        foreach(int parity in new[]{0,1}) {
                            var reached=games.Where((r,i)=>(i+1)%2==parity && r.PhaseRound>0).ToArray();
                            var survival=Enumerable.Range(0,6).Select(t=>P(reached.Count(r=>r.Rounds-r.PhaseRound>=t || r.Winner=="Defeat"),reached.Length));
                            curves.Add($"|{versionName(origin)}|{(parity==0?"有":"无")}|{reached.Length}/32|{string.Join("|",survival)}|");
                        }
                    }
                report.AppendLine("\n### 高炉二阶段 Boss 存活曲线\n");
                report.AppendLine("按职业及铁哨分层。分母为进入二阶段的场数；第 0 列为转阶段时，第 n 列为自转阶段后第 n 个回合开始时 Boss 仍存活的比例。玩家全灭后 Boss 视为存活。\n");
                report.AppendLine("|职业|铁哨|进入二阶段|0|1|2|3|4|5|\n|---|---|---:|---:|---:|---:|---:|---:|---:|");
                foreach(var row in curves) report.AppendLine(row);
                report.AppendLine();
            }
            File.WriteAllText(Report,report.ToString(),new UTF8Encoding(false));
        }
    }
}
