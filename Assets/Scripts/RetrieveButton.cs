using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class RetrieveButton : MonoBehaviour
{
    [SerializeField] StorageBox box;
    [SerializeField] string itemId = "PD1";

    void Awake()
    {
        if (box == null) box = GetComponentInParent<StorageBox>();
        GetComponent<XRSimpleInteractable>()
            .selectEntered.AddListener(_ => box.Retrieve(itemId));
    }
}