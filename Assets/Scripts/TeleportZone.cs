using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Quando a cabeça do jogador entra na caixa desta zona (escala do Transform = tamanho),
/// o jogador é levado até "destination", olhando para a frente (eixo Z azul) do destino.
/// Usa a posição da câmera, então funciona com teleporte, joystick e WASD do simulador.
/// </summary>
public class TeleportZone : MonoBehaviour
{
    [SerializeField] Transform destination;
    [Tooltip("Executa só uma vez.")]
    [SerializeField] bool once = true;

    XROrigin origin;
    bool used;

    void Start() => origin = FindFirstObjectByType<XROrigin>();

    void Update()
    {
        if (destination == null || (once && used)) return;
        if (origin == null) { origin = FindFirstObjectByType<XROrigin>(); if (origin == null) return; }

        Transform cam = origin.Camera.transform;
        Vector3 local = transform.InverseTransformPoint(cam.position);
        if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f || Mathf.Abs(local.z) > 0.5f) return;

        used = true;

        // Gira para olhar na direção do destino.
        Vector3 camFwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        Vector3 dstFwd = Vector3.ProjectOnPlane(destination.forward, Vector3.up);
        if (camFwd.sqrMagnitude > 0.001f && dstFwd.sqrMagnitude > 0.001f)
            origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camFwd, dstFwd, Vector3.up));

        // Leva a câmera até o destino mantendo a altura da cabeça.
        float headHeight = cam.position.y - origin.transform.position.y;
        origin.MoveCameraToWorldLocation(destination.position + Vector3.up * headHeight);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.25f);
        Gizmos.DrawCube(Vector3.zero, Vector3.one);
        Gizmos.matrix = Matrix4x4.identity;
        if (destination != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, destination.position);
        }
    }
}
