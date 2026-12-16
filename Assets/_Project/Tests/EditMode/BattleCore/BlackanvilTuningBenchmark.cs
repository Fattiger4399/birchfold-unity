using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore.Tests
{
    public static class BlackanvilTuningBenchmark
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Sin/Combat/Chapter 2/Export paired tuning samples")]
        static void Export()
        {
            string path = UnityEditor.EditorUtility.SaveFilePanel("导出第二章逐场样本", "", "ch2-paired-samples", "csv");
            if (string.IsNullOrEmpty(path)) return;
            using var writer = File.CreateText(path);
            WriteSamples(writer, PackLoader.Parse(File.ReadAllText(BlackanvilBalanceReport.Data)),
                JObject.Parse(File.ReadAllText(BlackanvilBalanceReport.Origins)), 1, 128);
        }
#endif

        public static void WriteSamples(TextWriter writer, ChapterPack chapter, JObject origins, int firstSeed, int count)
        {
            if (firstSeed < 1 || count < 1) throw new ArgumentOutOfRangeException();
            writer.WriteLine("encounter,arm,origin,seed,winner,rounds,phaseRound,floodCasts,whistleCasts,reactions");
            foreach (string encounter in BlackanvilSimulation.Encounters)
            {
                string surface = encounter == "encounter.ch2_east_barricade" ? "LampOil" :
                    encounter == Blackanvil.Mine ? "CinderAsh" : null;
                var arms = encounter == Blackanvil.Furnace ? new[] { "closed", "flood", "whistle", "both" } :
                    surface != null ? new[] { "field", "withoutInitialSurface" } : new[] { "field" };
                foreach (string arm in arms)
                {
                    var variant = chapter;
                    if (arm == "withoutInitialSurface")
                    {
                        var data = chapter.ToJson();
                        foreach (var node in data["encounters"][encounter]["surfaces"]
                            .Where(s => (string)s["kind"] == surface).ToArray()) node.Remove();
                        variant = PackLoader.Parse(data.ToString());
                    }
                    foreach (string origin in StartingOrigins.Ids)
                    {
                        bool whistle = arm == "whistle" || arm == "both";
                        var pack = Blackanvil.Select(variant, origins, encounter, origin,
                            whistle ? new[] { Blackanvil.WhistleFlag } : null);
                        var rows = new string[count];
                        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
                        {
                            int seed = checked(firstSeed + i);
                            int floods = 0, whistles = 0;
                            bool openGate = arm == "flood" || arm == "both";
                            var game = BlackanvilSimulation.Run(pack, encounter, (uint)seed, (engine, step) =>
                            {
                                foreach (var ev in step.Events)
                                {
                                    if (ev.Kind != "SkillCast") continue;
                                    if (ev.Detail == Blackanvil.Flood) floods++;
                                    if (ev.Detail == Blackanvil.Whistle) whistles++;
                                }
                            }, engine => BlackanvilSimulation.Choose(engine, openGate && floods == 0
                                ? BlackanvilSimulation.SluicePolicy.FinishExposedBoss
                                : BlackanvilSimulation.SluicePolicy.Closed));
                            var reactions = string.Join("+", game.Reactions.OrderBy(k => k, StringComparer.Ordinal));
                            rows[i] = string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}",
                                encounter, arm, origin, seed, game.Winner, game.Rounds, game.PhaseRound, floods, whistles, reactions);
                        });
                        foreach (var row in rows) writer.WriteLine(row);
                    }
                }
            }
        }
    }
}
