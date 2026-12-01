using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class KeypadButton : MonoBehaviour
{
    [SerializeField] int digit = 1;

    KeypadLock keypad;

    void Awake()
    {
        keypad = GetComponentInParent<KeypadLock>();
        if (keypad == null) keypad = FindFirstObjectByType<KeypadLock>();

        GetComponent<XRSimpleInteractable>()
            .selectEntered.AddListener(_ => Press());
    }

    void Press()
    {
        Debug.Log($"Botão {digit} pressionado");
        if (keypad != null) keypad.Press(digit);
    }
}