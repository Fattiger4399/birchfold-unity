using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Birchfold
{
    internal static class BirchfoldInteriorNavigation
    {
        const string Profile = "Birchfold Interior Explorer";

        internal static void Configure(NavMeshSurface surface, CharacterController body)
        {
            // The default 1 m diameter Humanoid cannot fit the scaled farmhouse door (0.97 m).
            int index = Enumerable.Range(0, NavMesh.GetSettingsCount()).FirstOrDefault(i =>
                NavMesh.GetSettingsNameFromID(NavMesh.GetSettingsByIndex(i).agentTypeID) == Profile);
            var settings = NavMesh.GetSettingsByIndex(index);
            if (NavMesh.GetSettingsNameFromID(settings.agentTypeID) != Profile)
            {
                settings = NavMesh.CreateSettings();
                try
                {
                    var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
                    var list = so.FindProperty("m_Settings"); var names = so.FindProperty("m_SettingNames");
                    index = Enumerable.Range(0,list.arraySize).Single(i => list.GetArrayElementAtIndex(i).FindPropertyRelative("agentTypeID").intValue == settings.agentTypeID);
                    names.GetArrayElementAtIndex(index).stringValue = Profile;
                    var agent = list.GetArrayElementAtIndex(index);
                    agent.FindPropertyRelative("agentRadius").floatValue = body.radius;
                    agent.FindPropertyRelative("agentHeight").floatValue = body.height;
                    agent.FindPropertyRelative("agentClimb").floatValue = body.stepOffset;
                    agent.FindPropertyRelative("agentSlope").floatValue = body.slopeLimit;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    settings = NavMesh.GetSettingsByID(settings.agentTypeID);
                }
                catch { NavMesh.RemoveSettings(settings.agentTypeID); throw; }
            }
            if (!Mathf.Approximately(settings.agentRadius,body.radius) || !Mathf.Approximately(settings.agentClimb,body.stepOffset) ||
                !Mathf.Approximately(settings.agentHeight,body.height) || !Mathf.Approximately(settings.agentSlope,body.slopeLimit))
                throw new InvalidDataException("导航体型与探索者胶囊不符；请检查专用代理类型：" + Profile);
            surface.agentTypeID = settings.agentTypeID;
            surface.overrideVoxelSize = true; surface.voxelSize = .065f;
            surface.buildHeightMesh = true;
        }

        static void CheckThreshold(DoorInteractable door, NavMeshBuildSettings body)
        {
            var link=door.thresholdLink;
            if (!link.startTransform || !link.endTransform) throw new InvalidDataException("农舍门槛缺少导航端点");
            var start=link.startTransform.position; var end=link.endTransform.position;
            float length=Vector3.Distance(start,end);
            if (!(length>.1f && length<3f)) throw new InvalidDataException("农舍门槛导航端点不在门洞附近");
            int steps=Mathf.CeilToInt(length/.05f), mask=LayerMask.GetMask("WalkableFloor");
            float radius=body.agentRadius, up=Mathf.Cos(body.agentSlope*Mathf.Deg2Rad), lift=radius/up+.02f;
            for (int i=0;i<=steps;i++) {
                var p=Vector3.Lerp(start,end,(float)i/steps);
                // The sphere spans plank seams. Follow the actual rising sill, not the straight chord below it.
                if (!Physics.SphereCast(p+Vector3.up*.6f,.04f,Vector3.down,out var hit,1f,mask,QueryTriggerInteraction.Ignore) ||
                    !hit.collider.transform.IsChildOf(door.transform) || hit.normal.y<up || Mathf.Abs(hit.point.y-p.y)>body.agentClimb)
                    throw new InvalidDataException($"农舍门槛缺少可行走的连续支撑：{p:F2}");
                p.y=hit.point.y;
                foreach (var c in Physics.OverlapCapsule(p+Vector3.up*lift,p+Vector3.up*(body.agentHeight-radius),radius,Physics.AllLayers,QueryTriggerInteraction.Ignore))
                    if (c!=door.blocker) throw new InvalidDataException($"农舍门洞被 {c.name} 挡住：{p:F2}");
            }
        }

        internal static void CheckDoors(BirchfoldGeneratedWorld world, Vector3 spawn, NavMeshQueryFilter filter)
        {
            var arch = world.transform.Find("02_Architecture"); var path = new NavMeshPath();
            foreach (string id in new[]{"church_01","house_01"})
            {
                var room = arch.Find(id).GetComponentsInChildren<EnterableBuilding>().Single();
                var door = room.GetComponent<DoorInteractable>(); var floor = room.floor;
                Vector3 Sample(Vector3 probe, float radius)
                {
                    if (!NavMesh.SamplePosition(probe,out var hit,radius,filter) || Mathf.Abs(hit.position.y - probe.y) > .36f)
                        throw new InvalidDataException($"{id} 的门槛或地板无导航面：{probe:F2}");
                    return hit.position;
                }
                void Route(Vector3 a,Vector3 b)
                {
                    if (!NavMesh.CalculatePath(a,b,filter,path) || path.status != NavMeshPathStatus.PathComplete)
                        throw new InvalidDataException($"导航没有连通 {id} 的石阶、门洞与地板：{a:F2} → {b:F2}");
                }
                var outside = Sample(door.outsideApproach.position,.55f); var inside = Sample(door.insideApproach.position,.55f);
                Route(spawn,outside);
                void ThroughDoor(Vector3 from,Vector3 to) {
                    Route(from,to);
                    // Reject a path through a window or over the roof even if CalculatePath says Complete.
                    var corners=path.corners;
                    for (int i=1;i<corners.Length;i++) {
                        Vector3 a=corners[i-1]+Vector3.up*.85f, d=corners[i]-corners[i-1];
                        if (door.blocker.bounds.Contains(a) || (d.sqrMagnitude>1e-6f && door.blocker.Raycast(new Ray(a,d.normalized),out _,d.magnitude+.005f))) return;
                    }
                    throw new InvalidDataException("完整路径绕过实际门洞："+id);
                }
                var link=door.thresholdLink;
                if (link) {
                    CheckThreshold(door,NavMesh.GetSettingsByID(filter.agentTypeID));
                    link.agentTypeID=filter.agentTypeID;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(link);
                }
                try {
                    if (link) link.enabled=true;
                    ThroughDoor(outside,inside); ThroughDoor(inside,outside);
                } finally { if (link) link.enabled=false; }
                Vector3 Plank() {
                    var volume=room.interiorVolume;var middle=volume.center-Vector3.up*volume.size.y*.5f;
                    // The centre of the church aisle is a real seam between two planks.
                    foreach (var offset in new[]{Vector3.zero,Vector3.forward,Vector3.back,Vector3.right,Vector3.left}) {
                        var probe=volume.transform.TransformPoint(middle+offset*.12f);
                        if (floor.Raycast(new Ray(probe+Vector3.up*.28f,Vector3.down),out var plank,.6f) && plank.normal.y>.9f && Mathf.Abs(plank.point.y-probe.y)<.08f) return plank.point;
                    }
                    throw new InvalidDataException("中线及两侧均未命中实际木地板："+id);
                }
                Route(inside,Sample(Plank(),.55f));
            }
        }
    }
}
