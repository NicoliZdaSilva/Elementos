using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class TotemSocket : XRSocketInteractor
{
    [Header("Totem")]
    [SerializeField] string requiredId = "PD1";

    public event Action Changed;
    public bool IsFilled { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        selectEntered.AddListener(_ => SetFilled(true));
        selectExited.AddListener(_ => SetFilled(false));
    }

    bool Accepts(IXRInteractable interactable)
    {
        var item = interactable.transform.GetComponentInParent<CollectibleItem>();
        return item != null && item.itemId == requiredId;
    }

    public override bool CanHover(IXRHoverInteractable interactable) =>
        base.CanHover(interactable) && Accepts(interactable);

    public override bool CanSelect(IXRSelectInteractable interactable) =>
        base.CanSelect(interactable) && Accepts(interactable);

    void SetFilled(bool value)
    {
        IsFilled = value;
        Changed?.Invoke();
    }
}