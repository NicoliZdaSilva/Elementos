using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ChestLid : MonoBehaviour
{
    [SerializeField] float openAngle = -110f;
    [SerializeField] float openTime = 1.5f;
    [SerializeField] XRGrabInteractable stone;   // a Pedra2

    Quaternion closedRot;
    bool opened;

    void Awake() => closedRot = transform.localRotation;

    public void Open()
    {
        if (opened) return;
        opened = true;
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        Quaternion openRot = closedRot * Quaternion.Euler(openAngle, 0f, 0f);
        for (float t = 0f; t < openTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / openTime);
            transform.localRotation = Quaternion.Slerp(closedRot, openRot, k);
            yield return null;
        }
        transform.localRotation = openRot;
        if (stone != null) stone.enabled = true;
    }
}