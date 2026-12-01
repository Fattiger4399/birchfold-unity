using UnityEngine;

namespace Birchfold
{
    // Ownership marker: a coincidentally named user object must never be removed by the importer.
    [DisallowMultipleComponent]
    public sealed class BirchfoldGeneratedWorld : MonoBehaviour
    {
        [HideInInspector] public Transform[] generated;
        [HideInInspector] public Transform densityDressing;
        [HideInInspector] public bool externalTreesInstalled, seamlessInteriorsInstalled;
        public int staticPlacements, buildings, stationObjects, groundProbeHits;
        public float maxPivotToGroundMetres;
        public string worstPivot;
    }
}
