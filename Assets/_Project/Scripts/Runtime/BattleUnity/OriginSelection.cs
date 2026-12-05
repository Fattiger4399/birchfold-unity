using System.IO;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using UnityEngine;

namespace Sin.BattleUnity
{
    public static class OriginSelection
    {
        public static ChapterPack Select(ChapterPack chapter,string encounterId,string classId)
        {
            var asset=Resources.Load<TextAsset>("Combat/StartingOrigins");
            if(!asset) throw new FileNotFoundException("Combat/StartingOrigins");
            return StartingOrigins.Select(chapter,JObject.Parse(asset.text),encounterId,classId);
        }
    }
}
