using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed class ExprAndPackTests
    {
        static JObject Literal(object v) => new JObject { ["t"]=v is string ? "str" : v is bool ? "bool" : "num",["v"]=JToken.FromObject(v) };
        static JObject Var(string v) => new JObject{["t"]="var",["name"]=v};
        static JObject Op(string op,JToken l,JToken r) => new JObject{["t"]="bin",["op"]=op,["l"]=l,["r"]=r};
        static JObject Fn(string fn,params JToken[] args) => new JObject{["t"]="call",["fn"]=fn,["args"]=new JArray(args)};
        static JObject Cast(string id) => new JObject{["op"]="castSkill",["target"]="target",["skillId"]=id};
        static JObject Root() => ChapterOneReplayTests.LoadPack().ToJson();
        [Test] public void ArithmeticIsTypedAndUsesJsTieRounding()
        {
            var e=new JObject(); Assert.AreEqual(-1,Expr.Number(Fn("round",Literal(-1.5)),e));Assert.AreEqual(3,Expr.Number(Fn("round",Literal(2.5)),e));
            Assert.AreEqual(2,Expr.Number(Fn("min",Literal(2),Literal(3)),e));Assert.AreEqual(3,Expr.Number(Fn("max",Literal(2),Literal(3)),e));
            Assert.AreEqual(2,Expr.Number(Fn("ceil",Literal(1.2)),e));Assert.AreEqual(1,Expr.Number(Fn("floor",Literal(1.7)),e));Assert.AreEqual(2,Expr.Number(Fn("abs",Literal(-2)),e));
            Assert.AreEqual(10,Expr.Number(Fn("sum",Literal(2),Literal(3),Literal(5)),e));Assert.AreEqual(.125,Expr.Number(Op("^",Literal(2),Literal(-3)),e));
            Assert.AreEqual(7,Expr.Number(Fn("div0",Literal(1),Literal(0),Literal(7)),e));Assert.AreEqual(2,Expr.Number(Fn("tier",Literal(10),Literal(3),Literal(10),Literal(12)),e));
            Assert.Throws<InvalidDataException>(()=>Expr.Number(Op("/",Literal(1),Literal(0)),e));Assert.Throws<InvalidDataException>(()=>Expr.Number(Op("+",Literal(true),Literal(1)),e));
            Assert.Throws<InvalidDataException>(()=>Expr.Number(Op("^",Literal(4),Literal(.5)),e));Assert.Throws<InvalidDataException>(()=>Expr.Number(Fn("tier",Literal(5),Literal(4),Literal(4)),e));
            Assert.IsTrue(Expr.Bool(Op("==",Literal(1),Literal(1.0)),e));Assert.IsFalse(Expr.Bool(Op("==",Literal("1"),Literal(1)),e));
            Assert.IsTrue(Expr.Bool(Op("||",Literal(true),Var("notBound")),e));Assert.IsFalse(Expr.Bool(Op("&&",Literal(false),Var("notBound")),e));
            Assert.Throws<InvalidDataException>(()=>Expr.Check(Op("||",Literal(true),Var("notBound")),new Dictionary<string,string>(),"boolean"));
        }
        [Test] public void SnapshotFunctionsAndDistanceUseExplicitCoordinates()
        {
            var s=JObject.Parse(@"{ 'id':'h','position':[0,0,0],'collisionRadius':1,'tags':['hero'],'statusIds':['Wet'],'statusValues':{'Wet':{'level':2}},'skills':{'zap':3},'ownedByTemplate':{'wolf':2},'ownedByTag':{'beast':2},'ownedPositions':{'wolf':8},'ownedStatusValues':{'wolf':{'Wet':{'power':5}}},'items':[{'slot':'hand','tags':['blade'],'usesLeft':null}] }");
            var env=new JObject{["self"]=s,["target"]=new JObject{["position"]=new JArray(3,99,4),["collisionRadius"]=.5}};
            JToken Run(string name,params object[] args) => Expr.Eval(Fn(name,new[]{(JToken)Var("self")}.Concat(args.Select(Literal)).ToArray()),env);
            Assert.AreEqual(3.5,Expr.Number(Fn("distance",Var("self"),Var("target")),env));Assert.AreEqual(true,(bool)Run("hasTag","hero"));Assert.AreEqual(true,(bool)Run("hasStatus","Wet"));
            Assert.AreEqual(2,(double)Run("statusValue","Wet","level"));Assert.AreEqual(0,(double)Run("statusValue","nope","missing"));
            Assert.AreEqual(2,(double)Run("ownedCount","wolf"));Assert.AreEqual(2,(double)Run("ownedCount","beast"));Assert.AreEqual(5,(double)Run("ownedStatusValue","wolf","Wet","power"));
            Assert.AreEqual(8,(double)Run("ownedPos","wolf"));Assert.Throws<InvalidDataException>(()=>Run("ownedPos","absent"));Assert.AreEqual(3,(double)Run("skillLevelOf","zap"));
            Assert.IsTrue((bool)Run("hasUsableItem","hand",100,"blade"));Assert.Throws<InvalidDataException>(()=>Run("hasUsableItem","hand",0));
            Assert.AreEqual("h",(string)Expr.Eval(new JObject{["t"]="field",["name"]="id",["obj"]=Var("self")},env));
        }
        [Test] public void LoaderRejectsDuplicateFieldsTrailingDataAndDetachedChanges()
        {
            Assert.Throws<InvalidDataException>(()=>PackLoader.Parse("{\"version\":1,\"version\":2}"));var root=Root();
            Assert.Throws<InvalidDataException>(()=>PackLoader.Parse(root.ToString(Formatting.None)+"{}"));
            using var data=new MemoryStream(Encoding.UTF8.GetBytes(root.ToString(Formatting.None)));var loaded=new PackLoader().Load(data);Assert.IsTrue(data.CanRead);
            var copy=loaded.ToJson();copy["texts"]["skill.strike"]="not shared";Assert.AreNotEqual("not shared",loaded.Text("skill.strike"));
        }
        [Test] public void StaticTypesReferencesAndClosedObjectsAreCheckedBeforeBattle()
        {
            void Reject(Action<JObject> change){var p=Root();change(p);Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(p));}
            Reject(p=>p["encounters"].First.First["units"][0]["controlMode"]="Robot");
            Reject(p=>p["encounters"].First.First["surfaces"][0]["kind"]="Fire");
            Reject(p=>p["formulas"]["strike"]=Fn("ownedPos",Var("self"),Literal("enemy.crazed_farmer")));
            Reject(p=>p["skills"]["skill.strike"]["damage"]=12);Reject(p=>p["skills"]["skill.strike"]["steps"][0]["damaeg"]=12);
            Reject(p=>p["rules"]["steamRadius"]=double.PositiveInfinity);Reject(p=>p["skills"]["skill.strike"]["range"]="2");
            Reject(p=>p["skills"]["skill.strike"]["steps"][0]["damageFormula"]="absent");Reject(p=>p["skills"]["skill.strike"]["textKey"]="absent");
            Reject(p=>p["formulas"]["turnOrder"]=Var("floatRoll"));Reject(p=>p["formulas"]["strike"]=Literal(true));
            Reject(p=>p["skills"]["skill.strike"]["steps"][0]["if"]=Fn("hasStatus",Var("self"),Literal("not-a-status")));
            Reject(p=>p["skills"]["skill.strike"]["steps"][0]["if"]=Op("==",Literal(1),Literal(true)));
            Reject(p=>p["formulas"]["turnOrder"]=Op("^",Literal(1e300),Literal(2)));
            Reject(p=>p["skills"]["skill.strike"]["steps"][0]["if"]=Fn("hasTag",Literal("not-an-object"),Literal("x")));
        }
        [Test] public void TriggerVariablesAndWritableFieldsAreWindowSpecific()
        {
            var root=Root();var set=new JObject{["op"]="ctx.set",["key"]="rawDamage",["value"]=Op("+",new JObject{["t"]="field",["obj"]=Var("ctx"),["name"]="rawDamage"},Literal(1))};
            var trigger=new JObject{["id"]="bonus",["point"]="pre:damage",["effects"]=new JArray(set)};root["statuses"]["Wet"]["triggers"]=new JArray(trigger);
            Assert.DoesNotThrow(()=>PackValidator.Validate(root));set["key"]="sourceId";Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(root));
            set["key"]="rawDamage";trigger["point"]="post:damage";Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(root));
            trigger["point"]="on:nonexistent";Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(root));
            trigger["point"]="pre:damage";set["op"]="ctx.addInput";Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(root));
        }
        [Test] public void CastBudgetCountsEdgesNotNodesAndRejectsCycles()
        {
            var p=Root();var skills=(JObject)p["skills"];var template=(JObject)skills["skill.strike"];
            for(int i=8;i>=0;i--){var def=(JObject)template.DeepClone();def["id"]="chain"+i;def["steps"]= i==8 ? new JArray() : new JArray(Cast("chain"+(i+1)));skills["chain"+i]=def;}
            Assert.DoesNotThrow(()=>PackValidator.Validate(p));skills["skill.strike"]["steps"]=new JArray(Cast("chain0"));
            StringAssert.Contains("8 hops",Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(p)).Message);
            skills["chain8"]["steps"]=new JArray(Cast("chain0"));StringAssert.Contains("cycle",Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(p)).Message);
        }
        [Test] public void ExpandedBudgetCountsBothSaveBranchesAndEachCallSite()
        {
            var p=Root();var baseSkill=p["skills"]["skill.strike"];baseSkill["steps"]=new JArray(Enumerable.Range(0,126).Select(_=>new JObject{["op"]="damage",["target"]="target",["damageType"]="fire",["amount"]=Literal(1)}));
            var cast=Cast("skill.strike");var branch=new JObject{["op"]="save",["target"]="target",["chance"]=Literal(0.5),["onFail"]=new JArray(cast),["onPass"]=new JArray(cast.DeepClone())};
            var counted=new JArray(branch,new JObject{["op"]="interrupt"}); // 1 save + 2*(1 cast + 126 steps) + 1 = 256.
            p["skills"]["skill.fireball"]["enabled"]=false;
            p["skills"]["skill.fireball"]["steps"]=counted;Assert.DoesNotThrow(()=>PackValidator.Validate(p));counted.Add(new JObject{["op"]="interrupt"});
            StringAssert.Contains("256",Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(p)).Message);
            counted.RemoveAt(counted.Count-1);var itemSteps=(JArray)counted.DeepClone();p["items"]=new JObject{["potion"]=new JObject{["id"]="potion",["useSteps"]=itemSteps}};
            Assert.DoesNotThrow(()=>PackValidator.Validate(p));itemSteps.Add(new JObject{["op"]="interrupt"});
            StringAssert.Contains("useSteps",Assert.Throws<InvalidDataException>(()=>PackValidator.Validate(p)).Message);
        }
    }
}
