using UnityEngine;

// The copy carries the same village scatter and a 40 m hole in its grass/fern retention map.
[ExecuteAlways,DisallowMultipleComponent]
public sealed class EastStreamCoverSwitch : MonoBehaviour
{
    public Behaviour original;
    public bool originalEnabled;
    void OnEnable() { if(original)original.enabled=false; }
    void OnDisable() { if(original)original.enabled=originalEnabled; }
}
