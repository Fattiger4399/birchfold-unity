using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public interface IPackLoader { ChapterPack Load(Stream source); }

    public sealed class PackLoader : IPackLoader
    {
        public ChapterPack Load(Stream source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            using var text = new StreamReader(source, new UTF8Encoding(false,true), true, 4096, true);
            return Load(text);
        }
        public static ChapterPack Parse(string json)
        {
            using var reader = new StringReader(json ?? throw new ArgumentNullException(nameof(json)));
            return Load(reader);
        }
        public static ChapterPack Load(TextReader reader)
        {
            if(reader == null) throw new ArgumentNullException(nameof(reader));
            try {
                using var json = new JsonTextReader(reader) { CloseInput=false, DateParseHandling=DateParseHandling.None, MaxDepth=256 };
                var root = JObject.Load(json,new JsonLoadSettings {DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
                if(json.Read()) throw new InvalidDataException("Unexpected data after release object");
                PackValidator.Validate(root);
                return new ChapterPack(root);
            } catch(JsonException error) { throw new InvalidDataException(error.Message,error); }
        }
    }
}
