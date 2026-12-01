using UnityEngine;

public class DebugStartInventory : MonoBehaviour
{
    [SerializeField] bool active = true;
    [SerializeField] StorageBox box;
    [SerializeField] CollectibleItem[] stones;

    void Start()
    {
        if (!active || box == null) return;
        foreach (var s in stones) box.Store(s);
    }
}