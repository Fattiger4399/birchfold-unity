using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using UnityEngine;
using static Sin.BattleUnity.UnitySpatialQuery;

namespace Sin.BattleUnity
{
    // South of house_13: original GN stubble to the west, the existing low rail and shallow creek bank to the northeast.
    internal sealed class HarvestCreek
    {
        const string Encounter = "encounter.harvest_creek";
        readonly UnitySpatialQuery nav;
        readonly Terrain terrain;
        readonly Bounds[] buildings;
        static readonly float CameraSlope = Mathf.Tan(32f * Mathf.Deg2Rad);
        readonly JObject release;
        JObject EncounterData => (JObject)release["encounters"][Encounter];
        public readonly Dictionary<string, Vector3> Enemies;
        public readonly Vector3 Entry;

        public HarvestCreek(Terrain terrain, UnitySpatialQuery spatial, Vector3 explorer)
        {
            this.terrain = terrain; nav = spatial;
            using var source = File.OpenRead(Path.Combine(Application.streamingAssetsPath, "chapter1_release.json"));
            release = new PackLoader().Load(source).ToJson();
            if (!nav.TrySnap(explorer, 2f, out var spawn)) throw new InvalidDataException("探索者未能连接到主场景导航面。");
            var architecture = terrain.transform.parent.parent.Find("02_Architecture");
            buildings = architecture ? architecture.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).ToArray() : Array.Empty<Bounds>();
            if (buildings.Length == 0) throw new InvalidDataException("缺少主场景建筑投影，无法验证露天站位。");
            Entry = Seat(324, 23, spawn);
            Enemies = new Dictionary<string, Vector3> {
                ["farmer_a"] = Seat(313.5f, 22, Entry), ["farmer_b"] = Seat(329, 24, Entry), ["spitter"] = Seat(338, 34, Entry)
            };
            foreach (var node in EncounterData["surfaces"])
            {
                switch ((string)node["id"])
                {
                    case "creek.shallows": node["a"] = Point(Ground(340.40f, 40.63f)); break;
                    case "creek.bend": node["a"] = Point(Ground(344.77f, 38.87f)); break;
                    case "creek.ford": node["a"] = Point(Ground(348.81f, 37.68f)); break;
                    case "wheat.edge": node["a"] = Point(Ground(311.64f, 21.12f)); break;
                    case "wheat.row": node["a"] = Point(Ground(311.61f, 20.40f)); node["b"] = Point(Ground(311.53f, 18.13f)); break;
                    default: throw new InvalidDataException("未标定的地表：" + node["id"]);
                }
            }
        }

        static JArray Point(Vector3 p) => new JArray(p.x, p.y, p.z);
        Vector3 Ground(float x, float z)
        {
            var p = new Vector3(x, 0, z); p.y = terrain.SampleHeight(p) + terrain.GetPosition().y; return p;
        }
        bool Open(Vector3 feet)
        {
            if (Mathf.Abs(feet.y - Ground(feet.x, feet.z).y) > .35f) return false;
            // At minimum pitch (32°), even the nearest corner of a rendered shell must clear the chest-to-camera ray at every yaw.
            foreach (var box in buildings) {
                var level = new Vector3(feet.x, box.center.y, feet.z);
                float gap = Vector3.Distance(level, box.ClosestPoint(level)) - .52f;
                if (gap <= 0 || box.max.y >= feet.y + .8f + gap * CameraSlope) return false;
            }
            return true;
        }
        Vector3 Seat(float x, float z, Vector3 from)
        {
            // Never trade the surveyed field for a distant or disconnected navigation island.
            for (int r = 0; r <= 2; r++) for (int i = 0; i < (r == 0 ? 1 : 16); i++) {
                float a = i * Mathf.PI / 8;
                if (nav.TrySnap(Ground(x+r*Mathf.Cos(a),z+r*Mathf.Sin(a)),1f,out var p) &&
                    Open(p) && nav.Fits(p,.52f) && nav.CalculateMovePath(Core(from),Core(p)).Complete) return p;
            }
            throw new InvalidDataException($"麦田遭遇没有连通的安全落点：{from} → ({x}, {z})");
        }

        public BattleEngine Start(Vector3 hero, string classId = StartingOrigins.Default)
        {
            if (!Open(hero)) return null;
            var placements = EncounterData["units"].ToArray();
            var taken = new List<SpatialUnit>();
            float Radius(JToken u) => (float)release["units"][(string)u["unitId"]]["collisionRadius"];
            foreach (var u in placements.Where(u => (string)u["id"] != "warden"))
            {
                string id = (string)u["id"]; var p = id == "protagonist" ? hero : Enemies[id];
                if (!nav.Fits(p, Radius(u)) || taken.Any(other => Vec3.DistanceXZ(Core(p), other.Position) < Radius(u) + other.Radius)) return null;
                u["position"] = Point(p); taken.Add(new SpatialUnit(id, Core(p), Radius(u)));
            }
            var spirit = placements.Single(p => (string)p["id"] == "warden");
            Vector3 center = Enemies.Values.Aggregate(Vector3.zero, (a,b) => a+b) / Enemies.Count;
            if (!BattleDeployPlanner.TryFind(nav, hero, center, Radius(spirit), taken,
                SurfaceGraph.Load((JArray)EncounterData["surfaces"]), out var seat, Open)) return null;
            spirit["position"] = Point(seat);
            return new BattleEngine(OriginSelection.Select(PackLoader.Parse(release.ToString()),Encounter,classId), Encounter, 0xC1EECu, nav);
        }
    }
}
