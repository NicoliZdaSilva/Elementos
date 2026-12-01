using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class PieceSocket : XRSocketInteractor
{
    [Header("Parede")]
    [SerializeField] string expectedId = "Passaro";

    public event Action Changed;
    public string CurrentId { get; private set; }
    public bool IsCorrect => CurrentId == expectedId;

    protected override void Awake()
    {
        base.Awake();
        selectEntered.AddListener(args => SetCurrent(PieceId(args.interactableObject)));
        selectExited.AddListener(_ => SetCurrent(null));
    }

    static string PieceId(IXRInteractable interactable)
    {
        var piece = interactable.transform.GetComponentInParent<PuzzlePiece>();
        return piece != null ? piece.id : null;
    }

    bool Accepts(IXRInteractable interactable) => PieceId(interactable) != null;

    public override bool CanHover(IXRHoverInteractable interactable) =>
        base.CanHover(interactable) && Accepts(interactable);

    public override bool CanSelect(IXRSelectInteractable interactable) =>
        base.CanSelect(interactable) && Accepts(interactable);

    void SetCurrent(string id)
    {
        CurrentId = id;
        Changed?.Invoke();
    }
}