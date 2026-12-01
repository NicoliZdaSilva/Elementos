using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class PokeButton : MonoBehaviour
{
    [SerializeField] UnityEvent onPressed;
    public event Action Pressed;

    Renderer rend;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ =>
        {
            Pressed?.Invoke();
            onPressed.Invoke();
        });
    }

    public void SetColor(Color c)
    {
        if (rend == null) rend = GetComponent<Renderer>();
        if (rend != null) rend.material.color = c;
    }
}