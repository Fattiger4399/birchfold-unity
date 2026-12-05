using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public static class Expr
    {
        static InvalidDataException Error(JToken at, string message) => new InvalidDataException($"{at?.Path ?? "Expr"}: {message}");
        internal static bool Numeric(JToken t) => t?.Type == JTokenType.Integer || t?.Type == JTokenType.Float;
        internal static double Num(JToken t)
        {
            if (!Numeric(t)) throw Error(t, "Expected a number");
            var n = (double)t;
            if (double.IsNaN(n) || double.IsInfinity(n)) throw Error(t, "Expected a finite number");
            return n;
        }
        static bool Truth(JToken t) => t?.Type == JTokenType.Boolean ? (bool)t : throw Error(t,"Expected a boolean");
        static string Str(JToken t) => t?.Type == JTokenType.String ? (string)t : throw Error(t,"Expected a string");
        static JToken Field(JToken o, string key) => (o as JObject)?[key] ?? throw Error(o, "Unknown field or variable: " + key);
        static string Name(JToken t) => !string.IsNullOrEmpty(Str(t)) ? (string)t : throw Error(t,"Empty name");
        static JArray ArrayField(JToken o,string key) => Field(o,key) as JArray ?? throw Error(o,"Expected array: " + key);
        static JObject Map(JToken o,string key) => Field(o,key) as JObject ?? throw Error(o,"Expected object: " + key);
        static double Finite(double d, JToken at) => !double.IsNaN(d) && !double.IsInfinity(d) ? d : throw Error(at, "Non-finite expression result");
        static bool Equal(JToken a,JToken b) => Numeric(a) && Numeric(b) ? Num(a) == Num(b) : a is JValue && b is JValue ? a.Type == b.Type && JToken.DeepEquals(a,b) : ReferenceEquals(a,b);
        static double Pow(double b,double e)
        {
            if (Math.Truncate(e) != e) throw new InvalidDataException("Exponent is not an integer");
            bool invert = e < 0; double r = 1;
            for (e = Math.Abs(e); e > 0; e = Math.Floor(e/2)) { if (e % 2 == 1) r *= b; b *= b; }
            return invert ? 1/r : r;
        }
        static double JsRound(double n)
        {
            if (n == 0 || n == Math.Truncate(n)) return n;
            if (n >= -.5 && n < 0) return -0.0;
            double lo = Math.Floor(n);
            return n - lo < .5 ? lo : lo + 1;
        }
        // Signature entries: required argument types, optional ones and the last variadic type.
        sealed class Sig
        {
            public readonly string Result; public readonly string[] Types; public readonly int Min; public readonly bool Variadic;
            public Sig(string result, string types, int min = -1, bool variadic = false)
            { Result=result; Types=types.Split(' '); Min=min < 0 ? Types.Length : min; Variadic=variadic; }
            public void Arity(JToken at, int n) { if (n < Min || (!Variadic && n > Types.Length)) throw Error(at,"Incorrect argument count"); }
        }
        static readonly Dictionary<string,Sig> Functions = new Dictionary<string,Sig>(StringComparer.Ordinal) {
            ["min"]=new Sig("number","number",1,true), ["max"]=new Sig("number","number",1,true), ["sum"]=new Sig("number","number",1,true),
            ["round"]=new Sig("number","number"), ["ceil"]=new Sig("number","number"), ["floor"]=new Sig("number","number"), ["abs"]=new Sig("number","number"),
            ["div0"]=new Sig("number","number number number"), ["tier"]=new Sig("number","number number",2,true),
            ["ownsStatus"]=new Sig("boolean","unit unit string"), ["hasFlag"]=new Sig("boolean","unit string"), ["hasStatus"]=new Sig("boolean","unit string"), ["hasTag"]=new Sig("boolean","tagged string"), ["statusValue"]=new Sig("number","unit string string"),
            ["ownedCount"]=new Sig("number","unit string"), ["ownedStatusValue"]=new Sig("number","unit string string string"), ["ownedPos"]=new Sig("number","unit string"),
            ["hasUsableItem"]=new Sig("boolean","unit string number string",2), ["skillLevelOf"]=new Sig("number","unit string"), ["distance"]=new Sig("number","unit unit")
        };
        static Sig Function(string fn,JToken at) => Functions.TryGetValue(fn,out var s) ? s : throw Error(at,"Unknown function: " + fn);
        static double Lookup(JObject root, params string[] keys)
        {
            JToken v = root;
            foreach (var key in keys) { v=(v as JObject)?[key]; if(v==null) return 0; }
            return Num(v);
        }
        static double Distance(JToken a,JToken b)
        {
            var p=Field(a,"position"); var q=Field(b,"position");
            if (Numeric(p) && Numeric(q)) {
                double x=Num(p), z=Num(q); int sa=(double?)a["size"]==2 ? 1 : 0, sb=(double?)b["size"]==2 ? 1 : 0;
                return Math.Max(0,Math.Max(x-z-sb,z-x-sa));
            }
            double Axis(JToken pos,string key,int i) => Num(pos is JArray arr && arr.Count==3 ? arr[i] : Field(pos,key));
            double dx=Axis(p,"x",0)-Axis(q,"x",0), dz=Axis(p,"z",2)-Axis(q,"z",2);
            return Math.Max(0,Math.Sqrt(dx*dx+dz*dz)-Num(Field(a,"collisionRadius"))-Num(Field(b,"collisionRadius")));
        }
        static JToken Call(string fn, JToken[] a,JToken at)
        {
            Function(fn,at).Arity(at,a.Length);
            double N(int i) => Num(a[i]); string S(int i) => Str(a[i]);
            switch(fn) {
                case "min": return a.Min(Num); case "max": return a.Max(Num);
                case "sum": return Finite(a.Length==1 && a[0] is JArray arr ? arr.Sum(Num) : a.Sum(Num), at);
                case "round": return JsRound(N(0)); case "ceil":return Math.Ceiling(N(0)); case "floor":return Math.Floor(N(0)); case "abs":return Math.Abs(N(0));
                case "div0": { double n=N(0), d=N(1), f=N(2); return d==0 ? f : Finite(n/d,at); }
                case "tier": { double x=N(0), last=double.NegativeInfinity; int count=0;
                    for(int i=1;i<a.Length;i++){var v=N(i); if (v<=last) throw Error(at,"Thresholds must increase"); last=v; if(x>=v) count++;} return count; }
                case "ownsStatus":return a[0]["statusSources"]?[S(2)]?.Values<string>().Contains((string)a[1]["id"])==true;
                case "hasFlag":return ArrayField(a[0],"flags").Values<string>().Contains(S(1));
                case "hasStatus":return ArrayField(a[0],"statusIds").Values<string>().Contains(S(1));
                case "hasTag":return ArrayField(a[0],"tags").Values<string>().Contains(S(1));
                case "statusValue":return Lookup(Map(a[0],"statusValues"),S(1),S(2));
                case "ownedStatusValue":return Lookup(Map(a[0],"ownedStatusValues"),S(1),S(2),S(3));
                case "ownedPos":return Num(Field(Map(a[0],"ownedPositions"),S(1)));
                case "ownedCount": { var byTemplate=Map(a[0],"ownedByTemplate")[S(1)]; return byTemplate!=null ? Num(byTemplate) : a[0]["ownedByTag"] is JObject tags ? Lookup(tags,S(1)) : 0; }
                case "skillLevelOf":return Lookup(Map(a[0],"skills"),S(1));
                case "distance":return Distance(a[0],a[1]);
                case "hasUsableItem": {
                    var slot=S(1); double n=a.Length>2 ? N(2) : 1; string tag=a.Length>3 ? S(3) : null;
                    if(n<1 || n!=Math.Truncate(n)) throw Error(at,"Item quantity must be a positive integer");
                    return ArrayField(a[0],"items").Any(it=>Str(Field(it,"slot"))==slot && (tag==null || ArrayField(it,"tags").Values<string>().Contains(tag)) && (Field(it,"usesLeft").Type==JTokenType.Null || Num(it["usesLeft"])>=n)); }
                default: throw Error(at,"Unknown function: "+fn);
            }
        }
        public static double Number(JToken expression,JObject env) => Num(Eval(expression,env));
        public static bool Bool(JToken expression,JObject env) => Truth(Eval(expression,env));
        public static JToken Eval(JToken expression,JObject env)
        {
            if (!(expression is JObject e)) throw Error(expression,"Expected expression object");
            switch (Str(e["t"])) {
                case "num":return Num(e["v"]); case "str":return Str(e["v"]); case "bool":return Truth(e["v"]);
                case "var":return Field(env,Name(e["name"])); case "field":return Field(Eval(e["obj"],env),Name(e["name"]));
                case "choose":return Eval(e[Bool(e["condition"],env)?"yes":"no"],env);
                case "not":return !Bool(e["e"],env);
                case "call":return Call(Name(e["fn"]), ArrayField(e,"args").Select(v=>Eval(v,env)).ToArray(),e);
                case "bin": {
                    var l=Eval(e["l"],env); var op=Str(e["op"]);
                    if(op=="&&") return Truth(l) && Bool(e["r"],env); if(op=="||") return Truth(l) || Bool(e["r"],env);
                    var r=Eval(e["r"],env); if(op=="==" || op=="!=") return Equal(l,r)==(op=="==");
                    double x=Num(l), y=Num(r);
                    switch(op){case "+":return Finite(x+y,e);case "-":return Finite(x-y,e);case "*":return Finite(x*y,e);
                        case "/":return y==0 ? throw Error(e,"Division by zero") : Finite(x/y,e);case "^":return Finite(Pow(x,y),e);
                        case "<":return x<y;case "<=":return x<=y;case ">":return x>y;case ">=":return x>=y;default:throw Error(e,"Unknown operator: "+op);}
                }
                default:throw Error(e,"Unknown Expr kind");
            }
        }

        // Scope contains variable names and shape-qualified fields (e.g. self→unit and unit.hp→number).
        public static void Check(JToken expression, IReadOnlyDictionary<string,string> scope, string expected, JObject pack = null)
        {
            string Resolve(string name,JToken node) => scope.TryGetValue(name,out var type) ? type : throw Error(node,"Unknown variable or field: "+name);
            void Want(string actual,string wanted,JToken node) {
                if(actual==wanted || (wanted=="tagged" && (actual=="unit" || actual=="skill" || actual=="status" || actual=="item"))) return;
                throw Error(node,$"Expected {wanted}, got {actual}");
            }
            (string type,bool constant) Infer(JToken node)
            {
                if(!(node is JObject e)) throw Error(node,"Expected expression object");
                void Keys(params string[] keys) { if(e.Count!=keys.Length+1 || keys.Any(k=>e.Property(k)==null)) throw Error(e,"Unknown or missing expression field"); }
                switch(Str(e["t"])) {
                    case "num": Keys("v"); Num(e["v"]); return ("number",true);
                    case "bool": Keys("v"); Truth(e["v"]); return ("boolean",true);
                    case "str": Keys("v"); Str(e["v"]); return ("string",true);
                    case "var": Keys("name"); return (Resolve(Name(e["name"]),e),false);
                    case "field": Keys("obj","name"); return (Resolve(Infer(e["obj"]).type+"."+Name(e["name"]),e),false);
                    case "choose": {Keys("condition","yes","no");Want(Infer(e["condition"]).type,"boolean",e);var left=Infer(e["yes"]);var right=Infer(e["no"]);Want(right.type,left.type,e);return(left.type,false);}
                    case "not": Keys("e"); var inner=Infer(e["e"]); Want(inner.type,"boolean",e); return ("boolean",inner.constant);
                    case "bin": {
                        Keys("op","l","r"); var l=Infer(e["l"]);var r=Infer(e["r"]);var op=Str(e["op"]); bool constant=l.constant && r.constant;
                        if(op=="&&" || op=="||") { Want(l.type,"boolean",e); Want(r.type,"boolean",e); return ("boolean",constant); }
                        if(op=="==" || op=="!=") { Want(l.type,r.type,e); if(l.type!="string" && l.type!="number" && l.type!="boolean") throw Error(e,"Cannot compare objects"); return ("boolean",constant); }
                        Want(l.type,"number",e);Want(r.type,"number",e);
                        switch(op) {
                            case "<": case "<=": case ">": case ">=": return ("boolean",constant);
                            case "^": if(r.constant && Math.Truncate(Number(e["r"],null))!=Number(e["r"],null)) throw Error(e,"Exponent is not an integer"); goto case "+";
                            case "+":case "-":case "*":case "/": if(constant && expected=="number") Number(e,null); return ("number",constant);
                            default: throw Error(e,"Unknown operator: "+op);
                        }
                    }
                    case "call": {
                        Keys("fn","args"); string fn=Name(e["fn"]);var sig=Function(fn,e);var args=ArrayField(e,"args");sig.Arity(e,args.Count);
                        if (pack!=null && fn=="ownedPos") throw Error(e,"ownedPos returns a scalar board cell, not a 3D chapter position");
                        double last=double.NegativeInfinity;bool constant=true;
                        for(int i=0;i<args.Count;i++) {
                            var result=Infer(args[i]); constant &= result.constant; Want(result.type,sig.Types[Math.Min(i,sig.Types.Length-1)],args[i]);
                            if(fn=="tier" && i>0 && result.constant) {double v=Number(args[i],null);if(v<=last)throw Error(args[i],"Thresholds must increase");last=v;}
                            if(fn=="hasUsableItem" && i==2 && result.constant){double n=Number(args[i],null);if(n<1 || n!=Math.Truncate(n))throw Error(args[i],"Invalid item quantity");}
                            if(pack!=null && (string)args[i]["t"]=="str") CheckReference(pack,fn,args,i);
                        }
                        if(constant && expected=="number" && sig.Result=="number") Number(e,null);
                        return (sig.Result,constant);
                    }
                    default:throw Error(e,"Unknown Expr kind");
                }
            }
            Want(Infer(expression).type,expected,expression);
        }
        static void CheckReference(JObject p,string fn,JArray args,int i)
        {
            string key=(string)args[i]["v"];
            bool Has(string table) => (p[table] as JObject)?.Property(key)!=null;
            bool Tag() => (p["tags"] as JArray)?.Values<string>().Contains(key)==true;
            bool ok=true;
            if(fn=="ownsStatus" && i==2 || (fn=="hasStatus" || fn=="statusValue") && i==1 || fn=="ownedStatusValue" && i==2) ok=Has("statuses");
            else if(fn=="skillLevelOf" && i==1) ok=Has("skills");
            else if((fn=="ownedCount" || fn=="ownedPos" || fn=="ownedStatusValue") && i==1) ok=Has("units") || Tag();
            else if(fn=="hasTag" && i==1 || fn=="hasUsableItem" && i==3) ok=Tag();
            else if(fn=="hasUsableItem" && i==1) ok=(p["items"] as JObject)?.Properties().Any(v=>(string)v.Value["slot"]==key)==true;
            else if((fn=="statusValue" && i==2 || fn=="ownedStatusValue" && i==3) && (string)args[i-1]["t"]=="str") {
                var status=p["statuses"]?[(string)args[i-1]["v"]]; ok=key=="level" || (status?["values"] as JObject)?.Property(key)!=null;
            }
            if(!ok)throw Error(args[i],"Unknown content reference: "+key);
        }
    }
}
