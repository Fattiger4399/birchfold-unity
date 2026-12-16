using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using Sin.BattleVfx.Chapter2;
using UnityEngine;

namespace Sin.BattleUnity
{
    public sealed class BlackanvilBattles : ScriptableObject
    {
        public Chapter2Registry presentation;

        public static BattleEngine Start(string encounterId, string origin, uint seed, ISpatialQuery spatial,
            IEnumerable<string> storyFlags = null, int oilFlasks = 0, bool inheritedWrath = false)
        {
            var chapter = PackLoader.Parse(Resources.Load<TextAsset>("Combat/Blackanvil").text);
            var origins = JObject.Parse(Resources.Load<TextAsset>("Combat/StartingOrigins").text);
            return new BattleEngine(Blackanvil.Select(chapter,origins,encounterId,origin,storyFlags,oilFlasks,inheritedWrath),encounterId,seed,spatial);
        }
    }
}
