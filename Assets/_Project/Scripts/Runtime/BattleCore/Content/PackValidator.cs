using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class PackValidator
    {
        readonly JObject pack;
        readonly Dictionary<string,string> action = new Dictionary<string,string>(StringComparer.Ordinal);
        readonly HashSet<string> checkedFormulas = new HashSet<string>(StringComparer.Ordinal);
        static readonly IReadOnlyDictionary<string,string> StatusStats = new Dictionary<string,string>{ ["skillLevel"]="number", ["SL"]="number", ["strength"]="number", ["linkedStrength"]="number", ["linkedStat"]="number", ["conditionActive"]="number", ["equippedBonus"]="number", ["weaponDamage"]="number" };
        PackValidator(JObject p) { pack=p; }
        public static void Validate(JObject root) => new PackValidator(root ?? throw new ArgumentNullException(nameof(root))).Run();
        static InvalidDataException Bad(JToken v,string msg) => new InvalidDataException($"{v?.Path ?? "release"}: {msg}");
        static JObject Obj(JToken v) => v as JObject ?? throw Bad(v,"Expected object");
        static JArray Arr(JToken v) => v as JArray ?? throw Bad(v,"Expected array");
        static string Text(JToken v) => v?.Type==JTokenType.String && !string.IsNullOrWhiteSpace((string)v) ? (string)v : throw Bad(v,"Expected non-empty string");
        static bool Bool(JToken v) => v?.Type==JTokenType.Boolean ? (bool)v : throw Bad(v,"Expected boolean");
        static string One(JToken v,string options) { var s=Text(v); return options.Split(' ').Contains(s) ? s : throw Bad(v,"Unexpected value: "+s); }
        static double Positive(JToken v,bool allowZero=false) { double n=Expr.Num(v); if(allowZero ? n<0 : n<=0) throw Bad(v,"Value out of range"); return n; }
        static int Int(JToken v,int min=int.MinValue) { double n=Expr.Num(v); return n==Math.Truncate(n) && n>=min && n<=int.MaxValue ? (int)n : throw Bad(v,"Expected bounded integer >= "+min); }
        static JObject Shape(JToken v,string required,string optional="")
        {
            var o=Obj(v); var req=required.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);var allowed=new HashSet<string>(req.Concat(optional.Split(' ')),StringComparer.Ordinal);
            foreach(var p in o.Properties()) if(!allowed.Contains(p.Name)) throw Bad(p,"Unknown field");
            foreach(var k in req) if(o[k]==null) throw Bad(o,"Missing field: "+k); return o;
        }
        static void Vector(JToken v) {var a=Arr(v); if(a.Count!=3)throw Bad(v,"Expected [x,y,z]"); foreach(var x in a) Expr.Num(x);}
        static HashSet<string> Ids(JToken v) {var ids=new HashSet<string>(StringComparer.Ordinal);foreach(var t in Arr(v)) if(!ids.Add(Text(t)))throw Bad(t,"Duplicate identifier");return ids;}
        static void FiniteTree(JToken v,int depth=0)
        {
            if(depth>256)throw Bad(v,"Release nesting exceeds 256");
            if(v is JObject o){foreach(var p in o.Properties())FiniteTree(p.Value,depth+1);} else if(v is JArray arr){foreach(var t in arr)FiniteTree(t,depth+1);}
            else if(Expr.Numeric(v))Expr.Num(v);else if(v.Type!=JTokenType.Null && v.Type!=JTokenType.String && v.Type!=JTokenType.Boolean)throw Bad(v,"Not a JSON value");
        }
        JObject Table(string name) => Obj(pack[name]);
        string Ref(JToken v,string table) {string id=Text(v);if((pack[table] as JObject)?.Property(id)==null)throw Bad(v,"Unknown "+table+" identifier: "+id);return id;}
        void Tags(JToken list) {if(list==null)return;var tags=Ids(list);var declared=(pack["tags"] as JArray)?.Values<string>()??Enumerable.Empty<string>();if(!tags.IsSubsetOf(declared))throw Bad(list,"Unregistered tag");}
        IEnumerable<JObject> Entities(string table)
        {
            foreach(var p in Table(table).Properties()) {var o=Obj(p.Value);if(Text(o["id"])!=p.Name)throw Bad(o,"Table key does not match id: "+p.Name);yield return o;}
        }
        void Run()
        {
            FiniteTree(pack);Shape(pack,"version skills statuses units formulas rules encounters texts","items tags");
            if(Int(pack["version"])!=1)throw Bad(pack["version"],"Unsupported release version");
            foreach(var n in new[]{"skills","statuses","units","formulas","rules","encounters","texts"})Table(n);
            if(pack["items"]!=null)Table("items"); if(pack["tags"]!=null)Ids(pack["tags"]);
            foreach(var t in Table("texts").Properties()){if(t.Name.Length==0)throw Bad(t,"Empty text key");Text(t.Value);}
            BuildScope(); Rules();
            foreach(var e in Entities("units")) Unit(e);
            foreach(var e in Entities("skills")) Skill(e);
            foreach(string required in new[]{"Burning","Wet","Shocked"})if(Table("statuses").Property(required)==null)throw Bad(Table("statuses"),"Missing surface status: "+required);
            foreach(var e in Entities("statuses")) Status(e);
            if(pack["items"]!=null)foreach(var e in Entities("items")) Item(e);
            foreach(var e in Entities("encounters")) Encounter(e);
            foreach(var p in Table("formulas").Properties())if(!checkedFormulas.Contains(p.Name))Check(p.Value,"number",action);
            Budgets();
        }
        void BuildScope()
        {
            foreach(var u in Entities("units")) foreach(var p in Obj(u["stats"]).Properties()){
                if(!System.Text.RegularExpressions.Regex.IsMatch(p.Name,@"\A[A-Z][A-Z0-9_]*\z"))throw Bad(p,"Expected an uppercase stat code");
                if(!p.Name.EndsWith("_PCT",StringComparison.Ordinal)){action[p.Name]="number";action["unit."+p.Name]="number";}
            }
            foreach(string v in "self source target unit owner".Split(' '))action[v]="unit";
            foreach(string v in "hp maxHp mp maxMp damage mpSpent collisionRadius initiative order primary secondary reaction moveMeters".Split(' '))action["unit."+v]="number";
            foreach(string v in "id templateId ownerId factionId controlMode".Split(' '))action["unit."+v]="string";
            foreach(string v in "alive dying".Split(' '))action["unit."+v]="boolean";
            foreach(string k in new[]{"SL","strength","weaponDamage","typedDamage","castLevel","targetIndex","formationDepth","actorLevel","initialDistance","hitCount","incomingDamage","sacrificed","sacrificeLevel","sacrificeHp","lastDamage","lastDisplacement","itemLevel"})action[k]="number"; action["studyFactor"]=action["aimDistance"]="number";action["mainHandFocused"]=action["focusedAttack"]=action["isAttack"]=action["redirectItem"]=action["weaponRanged"]=action["hitTarget"]="boolean"; action["sacrificeElement"]="string"; action["weaponType"]="string"; action["weaponSlot"]="string";  action["inOwnedZone"]=action["inLight"]=action["lastCritical"]="boolean";action["zoneDamageType"]=action["incomingType"]="string";action["ownedZoneLevel"]="number";action["skillLevel"]="number";action["round"]="number";action["skill"]="skill";action["skill.id"]="string";
        }
        void Check(JToken v,string want="number",IReadOnlyDictionary<string,string> scope=null) => Expr.Check(v,scope??action,want,pack);
        void Unit(JObject o)
        {
            Shape(o,"id collisionRadius stats skills presets","reactionSkillId tags triggers equipment passive skillLevels element"); if(o["element"]!=null)One(o["element"],DamageKinds); Tags(o["tags"]); Positive(o["collisionRadius"]);
            if(o["triggers"]!=null)Triggers(o["triggers"]);
            if(o["passive"]!=null) Passive(o["passive"]);
            if(o["equipment"]!=null){var seen=new HashSet<string>();foreach(var v in Arr(o["equipment"])){var eq=Shape(v,"itemId","count");var itemId=Ref(eq["itemId"],"items");if(!seen.Add(itemId))throw Bad(eq,"Duplicate equipped item");var item=pack["items"][itemId];if(item["consumable"]!=null && Bool(item["consumable"]))Int(eq["count"],1);else if(eq["count"]!=null)throw Bad(eq,"Only consumables have counts");}}
            var stats=Obj(o["stats"]);foreach(string k in "MAX_HP MAX_MP INITIATIVE AGI MAIN_ACTION_COUNT SUB_ACTION_COUNT REACTION_COUNT MOVE_METERS".Split(' '))if(stats[k]==null)throw Bad(stats,"Missing stat: "+k);
            foreach(var p in stats.Properties())Expr.Num(p.Value);
            Int(stats["MAX_HP"],1);Int(stats["MAX_MP"],0);Positive(stats["MOVE_METERS"],true);
            foreach(var k in new[]{"MAIN_ACTION_COUNT","SUB_ACTION_COUNT","REACTION_COUNT"})Int(stats[k],0);
            var known=Ids(o["skills"]); if(o["skillLevels"] is JObject levels)foreach(var p in levels.Properties()){if(!known.Contains(p.Name) || Int(p.Value,1)>100)throw Bad(p,"Invalid learned rank");}foreach(var id in o["skills"])Ref(id,"skills");
            if(o["reactionSkillId"]!=null && !known.Contains(Ref(o["reactionSkillId"],"skills")))throw Bad(o,"Reaction skill is not learned");
            foreach(var row in Arr(o["presets"])){
                var r=Obj(row);bool end=r["end"]!=null;
                Shape(r,end?"end gates":"skillId gates",end?"execution":"execution approach");
                if(end)One(r["end"],"fast slow round");else if(!known.Contains(Ref(r["skillId"],"skills")))throw Bad(r,"Preset skill is not learned");
                if(r["execution"]!=null)One(r["execution"],"once repeat");if(r["approach"]!=null)Bool(r["approach"]);
                var gates=Arr(r["gates"]); if(gates.Count>2)throw Bad(gates,"At most 2 gates");
                foreach(var gate in gates){var g=Obj(gate);var kind=One(g["kind"],"hpRatio mpRatio nearestEnemyDistance enemyCount selfHasStatus selfNotHasStatus");
                    if(kind=="selfHasStatus"||kind=="selfNotHasStatus"){Shape(g,"kind statusId");Ref(g["statusId"],"statuses");}
                    else {Shape(g,"kind op value");One(g["op"],"< <= == != > >=");double n=Positive(g["value"],true);if((kind=="hpRatio"||kind=="mpRatio")&&n>100)throw Bad(g,"Ratio exceeds 100%");if(kind=="enemyCount")Int(g["value"],0);}
                }
            }
        }
        void Passive(JToken token)
        {
            string id = One(token["id"], "passive.lantern_boundary passive.unforgiven_debt passive.first_frost_instinct passive.vessel_of_burden");
            switch (id) {
                case "passive.lantern_boundary":
                    Shape(token, "id reactionMp shortenOoze"); Int(token["reactionMp"], 1); Int(token["shortenOoze"], 1); break;
                case "passive.unforgiven_debt":
                    Shape(token, "id heal nextMove"); Int(token["heal"], 1); Positive(token["nextMove"]); break;
                case "passive.first_frost_instinct":
                    Shape(token, "id firstInitiative freeDisengage"); Positive(token["firstInitiative"]); Bool(token["freeDisengage"]); break;
                default:
                    Shape(token, "id magPerKind burdens immune"); Positive(token["magPerKind"]); StatusList(token["burdens"]); Ref(token["immune"], "statuses"); break;
            }
        }
        void StatusList(JToken token)
        {
            if (Ids(token).Count == 0) throw Bad(token, "Empty status list");
            foreach (var id in token) Ref(id, "statuses");
        }
        const string Surfaces="Fire Water ElectrifiedWater PurpleOoze DryWheat SteamCloud ThinIce LampOil MoltenSlag CinderAsh";
        void Encounter(JObject o)
        {
            Shape(o,"id coreUnitIds hostilities units surfaces","sluice");
            if(o["sluice"] is JToken gate){var g=Shape(gate,"handle outlet end radius reach");Vector(g["handle"]);Vector(g["outlet"]);Vector(g["end"]);Positive(g["radius"]);Positive(g["reach"]);} var ids=new HashSet<string>();var owners=new Dictionary<string,string>();var eligible=new HashSet<string>();
            foreach(var placement in Arr(o["units"])) {var u=Shape(placement,"id unitId factionId controlMode position","ownerUnitId despawnOnOwnerDeath nonCombatant startingStatuses initialDamage");
                if(u["initialDamage"]!=null)Int(u["initialDamage"],0); if(u["startingStatuses"]!=null)StatusList(u["startingStatuses"]);var id=Text(u["id"]);if(!ids.Add(id))throw Bad(u,"Duplicate instance id");
                Ref(u["unitId"],"units");string f=Text(u["factionId"]);One(u["controlMode"],"Manual AIPreset");Vector(u["position"]);
                if(u["ownerUnitId"]!=null && u["ownerUnitId"].Type!=JTokenType.Null)owners[id]=Text(u["ownerUnitId"]);
                if(u["despawnOnOwnerDeath"]!=null && Bool(u["despawnOnOwnerDeath"]) && !owners.ContainsKey(id))throw Bad(u,"despawnOnOwnerDeath requires owner");
                bool civilian=u["nonCombatant"]!=null && Bool(u["nonCombatant"]); if(f=="Player" && !civilian)eligible.Add(id);
            }
            foreach(var id in owners.Keys){var seen=new HashSet<string>();string p=id;while(owners.TryGetValue(p,out var parent)){if(!seen.Add(p)||!ids.Contains(parent))throw Bad(o["units"],"Missing or cyclic owner: "+parent);p=parent;}}
            var core=Ids(o["coreUnitIds"]); if(core.Count==0 || !core.IsSubsetOf(eligible))throw Bad(o["coreUnitIds"],"Core unit must be a participating Player instance");
            foreach(var pair in Arr(o["hostilities"])) {var a=Arr(pair);if(a.Count!=2 || Text(a[0])==Text(a[1]))throw Bad(a,"Expected two distinct factions");}
            var nodes=new HashSet<string>();foreach(var node in Arr(o["surfaces"])) {var s=Shape(node,"id kind a radius","b remaining isStatic barrel");
                if(s["barrel"]!=null && Bool(s["barrel"]) && (string)s["kind"]!="LampOil")throw Bad(s,"Expected an oil barrel");if(!nodes.Add(Text(s["id"])))throw Bad(s,"Duplicate surface id");
                One(s["kind"],Surfaces);Vector(s["a"]);if(s["b"]!=null)Vector(s["b"]);Positive(s["radius"]);bool st=s["isStatic"]!=null && Bool(s["isStatic"]);
                if(st && (string)s["kind"]!="DryWheat" && (string)s["kind"]!="Water")throw Bad(s,"Only DryWheat and Water may be permanent");
                if(!st || s["remaining"]!=null){if(s["remaining"]?.Type!=JTokenType.Integer)throw Bad(s,"Expected integer remaining turns");Int(s["remaining"],1);}
            }
        }
        void Skill(JObject s)
        {
            var shape=One(s["shape"],"Circle Capsule Cone Chain Melee Single");
            string geometry=shape=="Circle" ? "radius" : shape=="Capsule" ? "length width" : shape=="Cone" ? "angleDegrees" : shape=="Chain" ? "bounceRange bounces" : "";
            Shape(s,"id actionKind actionCost mpCost range shape trajectory presentationId steps textKey "+geometry,"triggers tags enabled targetSide skill_code source maxTargets mpPerLevel secondaryCost rangeBonus requires dyingOnly initiative passiveRule recipe casterCentered randomSelection randomBounces targetCapacity adaptiveWeapon itemCast aimedMove radiusBonus targetFilter rangeStatus territory formStatus hpCostFraction mpCostFraction extraMp");
            RosterSkill(s);
            if(s["targetSide"]!=null)One(s["targetSide"], "enemy ally self all");
            if(s["enabled"]!=null)Bool(s["enabled"]);
            Tags(s["tags"]); if(s["triggers"]!=null)Triggers(s["triggers"]);
            One(s["actionKind"],"primary secondary reaction");Int(s["actionCost"],s["skill_code"]==null?1:0);Int(s["mpCost"],0);Positive(s["range"],true);
            One(s["trajectory"],"Linear Parabolic");Text(s["presentationId"]);Ref(s["textKey"],"texts");
            foreach(var k in new[]{"radius","length","width","bounceRange"})if(s[k]!=null)Positive(s[k]);
            if(shape=="Chain")Int(s["bounces"],0);
            if(shape=="Cone" && Positive(s["angleDegrees"])>360)throw Bad(s,"Cone angle must be <= 360 degrees");
            Steps(s["steps"]);
        }
        static Dictionary<string,string> Numbers(string keys) => keys.Split(' ').ToDictionary(k=>k,k=>"number",StringComparer.Ordinal);
        void Rules()
        {
            var r=Shape(pack["rules"],"initiativeFloatMin initiativeFloatMax initiativeThreshold statusDecay steamTurns electrifiedTurns steamRadius waterTurns fireTurns oozeTurns electrifyDamage oozeExplosionDamage fireStepDamage burningDamage steamDodgeBonus shockMoveMultiplier","critMultiplier");
            if(r["critMultiplier"]!=null && Expr.Num(r["critMultiplier"])<1)throw Bad(r["critMultiplier"],"Critical multiplier must be >= 1");
            foreach(var k in "steamTurns electrifiedTurns waterTurns fireTurns oozeTurns".Split(' ')){if(r[k].Type!=JTokenType.Integer)throw Bad(r[k],"Expected integer turn count");Int(r[k],1);}
            foreach(var k in "initiativeThreshold steamRadius".Split(' '))Positive(r[k]);
            foreach(var k in "electrifyDamage oozeExplosionDamage fireStepDamage burningDamage".Split(' '))Positive(r[k],true);
            foreach(var k in "statusDecay steamDodgeBonus shockMoveMultiplier".Split(' '))if(Positive(r[k],true)>1)throw Bad(r[k],"Expected value in [0,1]");
            if(Expr.Num(r["initiativeFloatMin"])>Expr.Num(r["initiativeFloatMax"]))throw Bad(r,"Inverted initiative range");
            var formulas=Table("formulas");foreach(var k in "maxHp maxMp initiative turnOrder".Split(' '))if(formulas[k]==null)throw Bad(formulas,"Missing formula: "+k);
            foreach(var p in formulas.Properties()){
                var scope=new Dictionary<string,string>(action,StringComparer.Ordinal);
                if(p.Name=="maxHp" || p.Name=="maxMp")scope=Numbers("base panel item status flats skillLevel");
                else if(p.Name=="defense")scope=Numbers("base skillLevel panel item status flats");
                else if(p.Name=="reduction")scope=Numbers("damage defense resist panel item status flats");
                else if(p.Name=="saveChance")scope=Numbers("save accuracy adjust");
                else if(p.Name=="turnOrder")scope=Numbers("initiative threshold adjust");
                else if(p.Name=="initiative"){scope=scope.Where(kv=>!kv.Key.Contains(".") && kv.Value=="number" && char.IsUpper(kv.Key[0])).ToDictionary(v=>v.Key,v=>v.Value);scope["base"]="number";scope["floatRoll"]="number";}
                else continue;
                Check(p.Value,"number",scope);checkedFormulas.Add(p.Name);
            }
        }
        void Status(JObject s)
        {
            Shape(s,"id stacking duration","textKey flags tags values stats triggers blockedStat decoy advantageCharges capacityLock strengthFrom forcedFailStat accuracyStat levels capacityTag capacityMode refreshTempo shieldEfficiency requiredTags forbiddenTags exclusiveSource boundStatus conditionalStatus statRequiresStatus requireFocus retainInDungeon pairedStatus wardDistance pushBonus requiresStrength depletedStatus perSource formGroup appearance onExit statEquipment actionFailure rollMode manaOnAbsorb damageFromMana"); One(s["stacking"],"refresh stack");if(s["duration"].Type!=JTokenType.Null)Int(s["duration"],1);
            if(s["levels"]!=null)LevelModifiers(s["levels"]);
            foreach(var key in new[]{"conditionalStatus","statRequiresStatus","pairedStatus"})if(s[key]!=null)Ref(s[key],"statuses");
            ValidateFormState(s);
            if(s["pushBonus"]!=null)Check(s["pushBonus"],"number",StatusStats);
            if(s["retainInDungeon"]!=null)Bool(s["retainInDungeon"]);
            if(s["requireFocus"]!=null)Bool(s["requireFocus"]);if(s["wardDistance"]!=null)Positive(s["wardDistance"]);
            if(s["exclusiveSource"]!=null)Bool(s["exclusiveSource"]);if(s["boundStatus"]!=null)Ref(s["boundStatus"],"statuses");if(s["capacityMode"]!=null)One(s["capacityMode"],"count level");if(s["refreshTempo"]!=null)Bool(s["refreshTempo"]);if(s["capacityTag"]!=null)Tags(new JArray(s["capacityTag"]));Tags(s["requiredTags"]);Tags(s["forbiddenTags"]);if(s["shieldEfficiency"] is JObject protection)foreach(var entry in protection.Properties())Positive(entry.Value);
            if(s["textKey"]!=null)Ref(s["textKey"],"texts");if(s["flags"]!=null){Ids(s["flags"]);foreach(var flag in s["flags"])One(flag,"noActing noReacting noMoving dying tempHp noCleanse noHealing hidden blinkMove manaLife");}
            Tags(s["tags"]);
            if((s["flags"] as JArray)?.Values<string>().Contains("tempHp")==true && (!(s["values"]?["hp"] is JObject hp) || ((string)hp["agg"]??"sum")!="sum"))throw Bad(s,"tempHp requires a declared hp value with sum aggregation");
            if(s["stats"]!=null)foreach(var p in Obj(s["stats"]).Properties()){if(p.Value is JObject)Check(p.Value,"number",StatusStats);else Expr.Num(p.Value);}
            if(s["values"]!=null)foreach(var p in Obj(s["values"]).Properties()){var v=Shape(p.Value,"initial","min max agg");double n=Expr.Num(v["initial"]);
                if(v["min"]!=null && Expr.Num(v["min"])>n || v["max"]!=null && Expr.Num(v["max"])<n)throw Bad(v,"Initial value outside bounds");if(v["agg"]!=null)One(v["agg"],"sum max");}
            if(s["triggers"]!=null)Triggers(s["triggers"]);
        }
        void Item(JObject o)
        {
            Shape(o,"id useSteps","slot tags consumable battleUses weapon stats triggers useTriggers castRange castRadius castMp level");
            foreach(string key in new[]{"castRange","castRadius","castMp","level"})if(o[key]!=null)Positive(o[key],true);
            if(o["weapon"] is JToken weapon){Shape(weapon,"damage damageType");if(weapon["damage"] is JObject)Check(weapon["damage"],"number",StatusStats);else Positive(weapon["damage"],true);One(weapon["damageType"],DamageKinds);}
            if(o["stats"] is JObject itemStats)foreach(var p in itemStats.Properties())Expr.Num(p.Value);
            foreach(string k in new[]{"triggers","useTriggers"})if(o[k]!=null)Triggers(o[k]);if(o["slot"]!=null)Text(o["slot"]);Tags(o["tags"]);
            if(o["consumable"]!=null)Bool(o["consumable"]);if(o["battleUses"]!=null)Int(o["battleUses"],1);Steps(o["useSteps"]);
        }
        static readonly Dictionary<string,string> ProcessKeys=new Dictionary<string,string>(StringComparer.Ordinal) {
            ["damage"]="rawDamage damageType",["attack"]="chance critChance",["move"]="distance",["displace"]="distance",["applyStatus"]="statusId",["modifyOrder"]="delta setTo",["save"]="advantage disadvantage adjust passed",["summon"]="actImmediately"
        };
        void Point(string point,JToken at)
        {
            var p=point.Split(':'); if(p.Length!=2 || !new[]{"pre","on","post"}.Contains(p[0]))throw Bad(at,"Unknown trigger point: "+point);
            string name=p[1]; if("action skill attack accuracyCheck damage lethal defeat displace move pathStep arrive applyStatus removeStatus modifyOrder roundStart roundEnd fastTurn slowTurn save summon invokeItem".Split(' ').Contains(name))return;
            if(name.StartsWith("phase.",StringComparison.Ordinal) && "initiative effect sort recover fast slow end".Split(' ').Contains(name.Substring(6)))return;
            if(name.StartsWith("calc.",StringComparison.Ordinal) && "damage precision evade defense reduction".Split(' ').Contains(name.Substring(5)))return;
            throw Bad(at,"Unknown trigger process: "+name);
        }
        IEnumerable<string> CalcInputs(string proc) => proc=="calc.defense" ? new[]{"base","skillLevel"} : proc=="calc.reduction" ? new[]{"base","defense","damage","resist"} : action.Where(v=>v.Value=="number" && !v.Key.Contains(".") && v.Key!="round").Select(v=>v.Key).Concat(new[]{"base"});
        Dictionary<string,string> ScopeAt(string point)
        {
            var scope=new Dictionary<string,string>(action,StringComparer.Ordinal); string proc=point?.Split(':')[1];
            scope["ctx"]="ctx";
            foreach(var k in "sourceId targetId skillId".Split(' '))scope["ctx."+k]="string";
            if(proc!=null && ProcessKeys.TryGetValue(proc,out var keys))foreach(var k in keys.Split(' '))scope["ctx."+k]=k=="damageType" || k=="statusId" ? "string" : "number";
            if(proc=="save"){
                scope["ctx.kind"]="string";if(point.StartsWith("pre:",StringComparison.Ordinal))scope.Remove("ctx.passed");
                else{scope["ctx.chance"]="number";scope["ctx.roll"]="number";}
            }
            if(proc=="summon"){scope["ctx.unitId"]="string";scope["ctx.position"]="vector";}
            if(proc=="invokeItem"){scope["ctx.itemId"]="string";scope["ctx.slot"]="string";}
            if(proc?.StartsWith("calc.",StringComparison.Ordinal)==true) {
                foreach(var k in CalcInputs(proc))scope["ctx."+k]="number";
                foreach(var k in "panel item status flats".Split(' '))scope["ctx."+k]="number";
            }
            if(proc=="attack" && point=="post:attack"){scope["ctx.hit"]="number";scope["ctx.critical"]="number";}
            if(proc=="damage"){scope["ctx.retreated"]="number";scope["ctx.hpBefore"]="number";}
            if(proc=="damage" && point.StartsWith("post:",StringComparison.Ordinal))scope["ctx.final"]="number";
            if(proc=="accuracyCheck"){scope["ctx.chance"]=scope["ctx.passed"]="number";}
            if(proc=="removeStatus")scope["ctx.statusId"]="string";
            if(proc=="pathStep"){scope["ctx.from"]="vector";scope["ctx.to"]="vector";}

            return scope;
        }
        void Triggers(JToken triggers)
        {
            var seen=new HashSet<string>();foreach(var node in Arr(triggers)){var t=Shape(node,"id point effects","window condition");if(!seen.Add(Text(t["id"])))throw Bad(t,"Duplicate trigger");
                var point=Text(t["point"]);Point(point,t["point"]);
                if(t["window"]!=null){var w=Text(t["window"]);Point(w,t["window"]);if(!w.StartsWith("on:",StringComparison.Ordinal))throw Bad(t,"Window must be on:process");}
                if(t["condition"]!=null)Check(t["condition"],"boolean",ScopeAt(point));Steps(t["effects"],point);}
        }
        void Steps(JToken instructions,string point=null,bool nested=false)
        {
            var scope=ScopeAt(point);var phase=point?.Split(':')[0];var proc=point?.Split(':')[1]; bool calc=proc?.StartsWith("calc.",StringComparison.Ordinal)==true;
            foreach(var entry in Arr(instructions)) {var ins=Obj(entry);string op=Text(ins["op"]);void Fields(string req,string opt="")=>Shape(ins,"op "+req,"if independent "+opt);
                if(ins["if"]!=null)Check(ins["if"],"boolean",scope);
                bool calcOp=op=="ctx.addFlat" || op=="ctx.addPercent" || op=="ctx.addInput" || op=="ctx.setInput";
                if(calcOp!=calc || calc && (nested || phase=="post" || ((op=="ctx.addInput"||op=="ctx.setInput") && phase!="pre")))throw Bad(ins,"Invalid calculation instruction window");
                if((op=="castSkill"||op=="invokeItem") && point!=null)throw Bad(ins,"Invocation is not legal in trigger effects");
                if(nested && (op.StartsWith("ctx.",StringComparison.Ordinal)||op=="cancel"||op=="echoAttack"))throw Bad(ins,"Invalid instruction inside save branch");
                switch(op){
                    case "attack":Fields("target damageType attackKind damageFormula","requireReach inheritElement damageBase precisionBase evadeBase precisionFormula evadeFormula damageParams precisionParams evadeParams splitDamage useWeaponType exploit critBonus critScale critFactor critMultiplierAdd followHit accuracyScale damageScale autoHit");
                        if(ins["inheritElement"]!=null)Bool(ins["inheritElement"]);if(ins["followHit"]!=null)Bool(ins["followHit"]);
                        if(ins["splitDamage"] is JObject split){Shape(split,"type fraction");One(split["type"],DamageKinds);if(Positive(split["fraction"])>1)throw Bad(split,"Invalid split");}
                        if(ins["critBonus"]!=null && Positive(ins["critBonus"],true)>1)throw Bad(ins,"critBonus out of range");
                        if(ins["exploit"] is JToken exploit){ Shape(exploit,"","statuses extra ignoreDefense anyAilment steamEdge mpOnHit");
                            if(exploit["statuses"]!=null)StatusList(exploit["statuses"]); if(exploit["anyAilment"]!=null)Bool(exploit["anyAilment"]);
                            foreach(var k in new[]{"extra","steamEdge","ignoreDefense"})if(exploit[k]!=null)Positive(exploit[k],true);
                            if((double?)exploit["ignoreDefense"]>1)throw Bad(exploit,"Invalid defense fraction"); if(exploit["mpOnHit"]!=null)Int(exploit["mpOnHit"],1); }
                        One(ins["attackKind"],"melee ranged magic");break;
                    case "damage":Fields("target amount damageType","unmitigated");if(ins["unmitigated"]!=null)Bool(ins["unmitigated"]);break;
                    case "gainResource":Fields("target resource amount","overflowStatusId");if(ins["overflowStatusId"]!=null)Ref(ins["overflowStatusId"],"statuses");break;
                    case "loseResource":Fields("target resource amount");break;
                    case "applyStatus":Fields("target statusId","duration strength accumulate");break;
                    case "removeStatus":Fields("target","tag statusId belowLevel");if((ins["statusId"]==null)==(ins["tag"]==null))throw Bad(ins,"Choose one of statusId / tag");break;
                    case "modifyStatusValue":Fields("target statusId name delta");if((pack["statuses"]?[(string)ins["statusId"]]?["values"] as JObject)?.Property(Text(ins["name"]))==null)throw Bad(ins,"Undeclared status value");break;
                    case "modifyOrder":case "modifyInitiative":Fields("target delta");break;
                    case "setOrder":Fields("target value");break;
                    case "endPhase":Fields("scope");One(ins["scope"],"fast slow round");break;
                    case "move":Fields("target distance","direction interruptible avoidBelowLevel avoidAdvantage blockBonus alongAllies limitFrontAt");
                        if(ins["alongAllies"]!=null)Steps(ins["alongAllies"],point,true);
                        if(ins["limitFrontAt"]!=null)Int(ins["limitFrontAt"],1);if(ins["blockBonus"]!=null)Check(ins["blockBonus"],"number",scope);
                        if(ins["avoidBelowLevel"]!=null)Check(ins["avoidBelowLevel"],"number",scope);
                        if(ins["avoidAdvantage"]!=null)Check(ins["avoidAdvantage"],"boolean",scope);break;
                    case "displace":Fields("target distance","direction distanceMax");break;
                    case "react":Fields("skillId");break;
                    case "castSkill":Fields("skillId target","level");break;
                    case "summon":Fields("unitId","duration actImmediately position despawnOnOwnerDeath usePresets level count atCaster immediateAt stats clearOwnerStatus");Ref(ins["unitId"],"units");
                        if(ins["count"]!=null)Check(ins["count"],"number",scope);
                        if(ins["immediateAt"]!=null)Int(ins["immediateAt"],1);
                        if(ins["usePresets"]!=null)Bool(ins["usePresets"]);
                        if(ins["atCaster"]!=null)Bool(ins["atCaster"]);
                        if(ins["clearOwnerStatus"]!=null)Ref(ins["clearOwnerStatus"],"statuses");
                        if(ins["stats"] is JObject summonStats)foreach(var p in summonStats.Properties())Check(p.Value,"number",scope);
                        if(ins["position"]!=null)Vector(ins["position"]);if(ins["despawnOnOwnerDeath"]!=null)Bool(ins["despawnOnOwnerDeath"]);break;
                    case "removeUnit":Fields("target","reason");break;
                    case "invokeItem":Fields("slot","tag optional amount random");Text(ins["slot"]);break;
                    case "cancel":Fields("");if(point?.StartsWith("pre:")!=true)throw Bad(ins,"cancel requires pre window");break;
                    case "interrupt":Fields("");break;
                    case "echoAttack":Fields("");if(point!="post:attack")throw Bad(ins,"echoAttack requires post:attack");break;
                    case "ctx.set":Fields("key value");var key=Text(ins["key"]);if(proc==null || phase=="post" || !ProcessKeys.TryGetValue(proc,out var writable) || !writable.Split(' ').Contains(key) || proc=="save" && ((phase=="on")!=(key=="passed")))throw Bad(ins,"Not writable at "+point);break;
                    case "ctx.addInput":case "ctx.setInput":Fields("key value");if(!CalcInputs(proc).Contains(Text(ins["key"])))throw Bad(ins,"Unknown calculation input");break;
                    case "ctx.addPercent":case "ctx.addFlat":Fields("value");break;
                    case "ctx.addTerrain":Fields("statusId");if(!(point=="pre:pathStep"||point=="on:pathStep"))throw Bad(ins,"Invalid terrain window");break;
                    case "save":
                        if(ins["chance"]!=null){Fields("target onFail chance","onPass");if((string)Obj(ins["chance"])["t"]=="num" && (Positive(ins["chance"]["v"],true)>1))throw Bad(ins,"Expected save chance in [0,1]");}
                        else {Fields("target onFail kind debuffAccuracyFormula debuffAccuracyBase saveFormula saveBase","debuffAccuracyParams saveParams onPass againstStatus disadvantage");One(ins["kind"],"body mental magic environment");if(Table("formulas")["saveChance"]==null)throw Bad(ins,"Missing saveChance formula");}
                        Steps(ins["onFail"],point,true);if(ins["disadvantage"]!=null)Check(ins["disadvantage"],"boolean",scope);if(ins["onPass"]!=null)Steps(ins["onPass"],point,true);break;
                    case "sin_transference":Fields("target statuses bonusStatus perKind"); One(ins["target"],"target"); StatusList(ins["statuses"]); var bonus=Ref(ins["bonusStatus"],"statuses");
                        if(pack["statuses"][bonus]["values"]?["shadow"]==null)throw Bad(ins,"Missing shadow charge"); Int(ins["perKind"],1);break;
                    case "surface":Fields("kind","onHit");One(ins["kind"],"Fire Water Lightning PurpleOoze Quicklime Impact Ember ThinIce LampOil MoltenSlag CinderAsh");if(ins["onHit"]!=null)Bool(ins["onHit"]);if(point!=null && proc!="skill" && proc!="action")throw Bad(ins,"Surface needs an aimed skill");break;
                    default:RosterStep(ins,op,point,scope);break;
                }
                if(ins["target"]!=null)One(ins["target"],"self source target targets owner unit summoned");
                if(ins["resource"]!=null)One(ins["resource"],"hp mp primary secondary reaction");
                if(ins["damageType"]!=null)One(ins["damageType"],"slash pierce blunt fire cold lightning arcane shadow holy water");
                if(ins["direction"]!=null)One(ins["direction"],"away toward forward back random");if(ins["reason"]!=null)Text(ins["reason"]);
                if(ins["tag"]!=null && (pack["tags"] as JArray)?.Values<string>().Contains(Text(ins["tag"]))!=true)throw Bad(ins["tag"],"Unknown tag");
                if(ins["overflowStatusId"]!=null && ((string)ins["resource"]!="hp" || (pack["statuses"][(string)ins["overflowStatusId"]]["values"] as JObject)?.Property("hp")==null))throw Bad(ins,"HP overflow requires a declared shield hp value");
                if(ins["againstStatus"]!=null)Ref(ins["againstStatus"],"statuses");
                if(ins["skillId"]!=null)Ref(ins["skillId"],"skills");if(ins["statusId"]!=null)Ref(ins["statusId"],"statuses");
                foreach(var stem in new[]{"damage","precision","evade","save","debuffAccuracy"}){
                    if(ins[stem+"Formula"]==null)continue;string id=Ref(ins[stem+"Formula"],"formulas");
                    var supplied=new Dictionary<string,string>(scope,StringComparer.Ordinal);
                    if(ins[stem+"Params"]!=null)foreach(var p in Obj(ins[stem+"Params"]).Properties()){Check(p.Value,"number",scope);supplied[p.Name]="number";}
                    if(ins[stem+"Base"]!=null)Check(ins[stem+"Base"],"number",supplied);
                    foreach(var k in "base panel item status flats".Split(' '))supplied[k]="number";
                    Check(Table("formulas")[id],"number",supplied);checkedFormulas.Add(id);
                }
                foreach(var k in new[]{"delta","value","amount","distance","distanceMax","level","belowLevel","duration","chance","strength","damageScale","accuracyScale","critScale","critFactor","critMultiplierAdd"})if(ins[k]!=null){if(op=="invokeItem" && k=="amount")Int(ins[k],1);else if(op=="ctx.set" && k=="value")Check(ins[k],scope["ctx."+(string)ins["key"]],scope);else Check(ins[k],"number",scope);}
                foreach(var stem in new[]{"damage","precision","evade"})if(ins[stem+"Formula"]==null && (ins[stem+"Base"]!=null || ins[stem+"Params"]!=null))throw Bad(ins,"Missing "+stem+"Formula for override");
                foreach(var k in new[]{"autoHit","independent","accumulate","optional","actImmediately","random","useWeaponType","interruptible"})if(ins[k]!=null)Bool(ins[k]);
            }
        }
        // Process dependencies from leaves upwards: a cycle is diagnosed before hop/step limits, even in a very deep malicious graph.
        void Budgets()
        {
            var skills=Table("skills");var parents=skills.Properties().ToDictionary(p=>p.Name,p=>new List<string>());
            var totals=new Dictionary<string,int>();var deps=new Dictionary<string,int>();var hops=new Dictionary<string,int>();
            (int count,List<string> edges) Inspect(JToken list) {
                int n=0;var edges=new List<string>();void Walk(JToken rows){foreach(var ins in Arr(rows)){n=Math.Min(257,n+1);
                    if((string)ins["op"]=="castSkill")edges.Add((string)ins["skillId"]);
                    if(ins["steps"] is JArray inner)Walk(inner);if(ins["alongAllies"] is JArray crossed)Walk(crossed);
                    if(ins["branches"] is JArray branches)foreach(var branch in branches)Walk(branch["steps"]);
                    foreach(string branch in new[]{"onEnter","onTick","onExpire","onCast","otherwise"})if(ins[branch]!=null)Walk(ins[branch]);
                    if((string)ins["op"]=="save"){if(ins["onPass"]!=null)Walk(ins["onPass"]);if(ins["onFail"]!=null)Walk(ins["onFail"]);}
                }} Walk(list);return(n,edges);
            }
            foreach(var skill in skills.Properties()){var x=Inspect(skill.Value["steps"]);totals[skill.Name]=x.count;deps[skill.Name]=x.edges.Count;hops[skill.Name]=0;
                foreach(var target in x.edges)parents[target].Add(skill.Name);}
            var queue=new Queue<string>(deps.Where(p=>p.Value==0).Select(p=>p.Key));int done=0;
            while(queue.Count!=0){var id=queue.Dequeue();done++;foreach(var pid in parents[id]){hops[pid]=Math.Max(hops[pid],hops[id]+1);totals[pid]=Math.Min(257,totals[pid]+totals[id]);if(--deps[pid]==0)queue.Enqueue(pid);}}
            if(done!=skills.Count)throw Bad(skills[deps.First(p=>p.Value!=0).Key],"castSkill cycle");
            foreach(var p in hops)if(p.Value>8)throw Bad(skills[p.Key],"castSkill chain exceeds 8 hops");
            foreach(var p in totals)if(p.Value>256)throw Bad(skills[p.Key]["steps"],"Expanded instruction count exceeds 256");
            if(pack["items"]!=null)foreach(var item in Entities("items")){var x=Inspect(item["useSteps"]);int n=x.count;foreach(var id in x.edges)n=Math.Min(257,n+totals[id]);if(n>256)throw Bad(item["useSteps"],"Expanded instruction count exceeds 256");}
        }
    }
}
