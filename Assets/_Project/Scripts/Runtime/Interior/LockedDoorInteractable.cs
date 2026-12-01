using UnityEngine;

namespace Birchfold
{
    [DisallowMultipleComponent]
    public sealed class LockedDoorInteractable : MonoBehaviour
    {
        // Chosen by placement seed, not UnityEngine.Random at click time.
        [TextArea] public string message = "门从里面锁住了。";
    }
}
