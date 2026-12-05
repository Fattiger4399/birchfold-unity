using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Sin.BattleCore.Tests
{
    public static class OriginBalanceReport
    {
        const string Folder = "Assets/_Project/CombatData/reports";
        const int Games = 1000;

        [MenuItem("Sin/Combat/2. Run Four-Class Balance Report")]
        public static void Write()
        {
            var pack = PackLoader.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "chapter1_release.json")));
            var tables = JObject.Parse(Resources.Load<TextAsset>("Combat/StartingOrigins").text);
            var report = new StringBuilder("# 四职业 · 东溪离线平衡报告\n\n每职业对相同的 1–1000 号种子各跑一场，共 4,000 场。使用发布包的东溪初始站位、原敌方预设、MathSpatialQuery 平地几何。守誓之灵同行。OriginSimulation 的固定策略优先命中更多敌人、规避友伤、触发连锁和治疗，必要时接近目标。每场上限 40 回合或 1,200 个批次。\n\n伤害为主角实际扣血，含借机、持续伤害及地表。MP 为主角总施放成本，不扣除返还。连锁率为触发地表反应的主角施法批次 / 主角施法次数。胜率分母含超时。预警线为胜率高于 90% 或低于 60%。\n\n|职业|胜 / 负 / 超时|胜率|平均回合|场均伤害（按类型）|场均 MP|地表连锁率|异常|\n|---|---:|---:|---:|---|---:|---:|---|\n");
            foreach (string id in StartingOrigins.Ids) {
                var selected = StartingOrigins.Select(pack, tables, OriginSimulation.Encounter, id);
                var results = new OriginSimulation.Result[Games];
                Parallel.For(0, Games, new ParallelOptions { MaxDegreeOfParallelism = 8 },
                    i => results[i] = OriginSimulation.Run(selected, (uint)i + 1));
                int wins = results.Count(r => r.Winner == "Player");
                int losses = results.Count(r => r.Winner == "Defeat");
                double winRate = (double)wins / Games;
                var damage = results.SelectMany(r => r.Damage).GroupBy(p => p.Key)
                    .OrderBy(g => g.Key, System.StringComparer.Ordinal)
                    .Select(g => System.FormattableString.Invariant($"{g.Key} {g.Sum(k => k.Value) / (double)Games:F1}"));
                double chainRate = results.Sum(r => r.ChainCasts) / (double)results.Sum(r => r.Casts);
                string warning = winRate > .90 ? "胜率偏高" : winRate < .60 ? "胜率偏低" : "区间内";
                report.AppendLine(System.FormattableString.Invariant($"|{selected.Text(id)}|{wins} / {losses} / {Games-wins-losses}|{winRate:P1}|{results.Average(r => r.Rounds):F2}|{string.Join("，",damage)}|{results.Average(r => r.Mp):F2}|{chainRate:P1}|{warning}|"));
            }
            Directory.CreateDirectory(Folder);
            var path=Folder+"/four_classes_balance_report.md";
            File.WriteAllText(path,report.ToString());
            AssetDatabase.ImportAsset(path);
        }
    }
}
