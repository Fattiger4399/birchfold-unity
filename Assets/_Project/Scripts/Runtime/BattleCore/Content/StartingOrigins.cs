using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public static class StartingOrigins
    {
        public const string Default = "class.gatekeeper";
        public static readonly System.Collections.Generic.IReadOnlyList<string> Ids = Array.AsReadOnly(new[] {
            Default, "class.bailiff", "class.woodsman", "class.ash_penitent"
        });

        // Compose detached tables so legacy chapter packs and simultaneous simulations retain their identities.
        public static ChapterPack Select(ChapterPack chapter, JObject tables, string encounterId, string classId)
        {
            if (!Ids.Contains(classId)) throw new ArgumentException("Unknown starting class: " + classId, nameof(classId));
            var data = chapter.ToJson();
            foreach (var table in new[] { "units", "skills", "statuses", "formulas", "texts" })
            {
                if (!(tables[table] is JObject rows)) throw new InvalidDataException("Missing origin table: " + table);
                foreach (var row in rows.Properties()) ((JObject)data[table]).Add(row.Name, row.Value.DeepClone());
            }
            var hero = data["encounters"][encounterId]["units"].Single(u => (string)u["id"] == "protagonist");
            hero["unitId"] = classId;
            PackValidator.Validate(data);
            return new ChapterPack(data);
        }
    }
}
