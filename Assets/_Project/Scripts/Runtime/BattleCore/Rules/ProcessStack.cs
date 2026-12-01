using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    internal sealed class ProcessFrame
    {
        internal string Type;
        internal JObject Ctx;
        internal ProcessFrame Parent;
        internal int Depth;
        internal bool Cancelled, Interrupted;
        internal object Holder = new object();
        internal Action Echo;
        internal ProcessFrame Find(string type) => Type == type ? this : Parent?.Find(type);
    }

    internal sealed class ProcessStack
    {
        internal ProcessFrame Current { get; private set; }
        readonly HashSet<(object holder, object trigger)> firing = new HashSet<(object,object)>();
        internal bool Enter(string type,JObject ctx,Action<ProcessFrame> body,Action<string,ProcessFrame> fire)
        {
            var parent = Current;
            int depth = (parent?.Depth ?? -1)+1;
            if (depth>256) throw new InvalidOperationException("Battle process depth exceeded 256: "+type);
            var frame = new ProcessFrame { Parent=parent, Depth=depth, Type=type, Ctx=ctx };
            Current=frame;
            try {
                fire("pre",frame);
                if (frame.Cancelled) return false;
                body(frame);
                if (frame.Cancelled) return false;
                fire("post",frame);
                return true;
            } finally { Current=parent; }
        }
        // A holder is the unit, distinct status instance, or the running skill frame, not its template id.
        internal bool Trigger(object holder,object trigger,Action body)
        {
            var key=(holder,trigger);
            if (!firing.Add(key)) return false;
            try { body(); return true; } finally { firing.Remove(key); }
        }
    }
}
