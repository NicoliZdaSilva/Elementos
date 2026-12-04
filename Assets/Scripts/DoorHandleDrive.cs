using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Faz a porta (HingeJoint) girar acompanhando a mão enquanto o trinco está seguro.
/// Funciona junto com o HingeDoorLock original (não altera a lógica de trancar/destrancar).
///
/// Por que: com "Velocity Tracking" o XR Grab empurra a porta em linha reta, e a dobradiça
/// com as travas do Rigidbody não converte isso em giro (a porta fica parada).
/// Aqui o giro é calculado diretamente em volta do eixo da dobradiça.
/// Coloque no mesmo objeto da porta (Espelho).
/// </summary>
[DefaultExecutionOrder(100)]
public class DoorHandleDrive : MonoBehaviour
{
    [Tooltip("Quão rápido a porta alcança a mão (1/s).")]
    [SerializeField] float followStrength = 10f;
    [Tooltip("Velocidade máxima de giro (rad/s).")]
    [SerializeField] float maxSpeed = 4f;
    [Tooltip("Força mínima da mola quando a porta é aberta por botão (a mola original é fraca para portas grandes).")]
    [SerializeField] float minOpenSpring = 2000f;
    [SerializeField] float minOpenDamper = 100f;

    XRGrabInteractable grab;
    HingeJoint hinge;
    Rigidbody rb;
    Transform hand;
    Vector3 localGrabPoint;
    bool reapplyRelease;
    Vector3 releaseVelocity;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        hinge = GetComponent<HingeJoint>();
        rb = GetComponent<Rigidbody>();

        if (grab != null)
        {
            // Quem gira a porta é este script; o XR Grab só detecta o "pegar".
            grab.trackPosition = false;
            grab.trackRotation = false;
            grab.trackScale = false;
            grab.throwOnDetach = false;
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }
    }


    void Start()
    {
        if (rb != null) rb.maxAngularVelocity = Mathf.Max(rb.maxAngularVelocity, maxSpeed);

        // O jogador (corpo, mãos e a caixa de itens presa nele) não deve travar a porta.
        var origin = FindFirstObjectByType<XROrigin>();
        if (origin != null)
        {
            Collider[] door = GetComponentsInChildren<Collider>();
            foreach (Collider p in origin.GetComponentsInChildren<Collider>(true))
                foreach (Collider c in door)
                    Physics.IgnoreCollision(c, p, true);
        }
    }

    void OnDestroy()
    {
        if (grab == null) return;
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        hand = args.interactorObject.GetAttachTransform(grab);
        if (hand == null) hand = args.interactorObject.transform;
        localGrabPoint = transform.InverseTransformPoint(hand.position);
        reapplyRelease = false;
        if (hinge != null && Mathf.Abs(hinge.spring.targetPosition) > 1f) hinge.useSpring = false; // mão manda, não a mola
    }

    void OnRelease(SelectExitEventArgs args)
    {
        hand = null;
        if (rb != null && !rb.isKinematic)
        {
            // Mantém o embalo ao soltar (o XR Grab pode zerar a velocidade).
            releaseVelocity = rb.angularVelocity;
            reapplyRelease = true;
        }
    }

    void FixedUpdate()
    {
        if (rb == null || hinge == null || rb.isKinematic) return;

        if (reapplyRelease)
        {
            rb.angularVelocity = releaseVelocity;
            reapplyRelease = false;
        }

        // Abertura por botão (mola com alvo diferente de 0): garante força suficiente.
        if (hinge.useSpring && Mathf.Abs(hinge.spring.targetPosition) > 1f && hinge.spring.spring < minOpenSpring)
        {
            JointSpring sp = hinge.spring;
            sp.spring = minOpenSpring;
            sp.damper = Mathf.Max(sp.damper, minOpenDamper);
            hinge.spring = sp;
        }

        if (hand == null || !grab.isSelected) return;

        Vector3 axis = transform.TransformDirection(hinge.axis).normalized;
        Vector3 pivot = transform.TransformPoint(hinge.anchor);

        Vector3 current = Vector3.ProjectOnPlane(transform.TransformPoint(localGrabPoint) - pivot, axis);
        Vector3 target = Vector3.ProjectOnPlane(hand.position - pivot, axis);
        if (current.sqrMagnitude < 0.01f || target.sqrMagnitude < 0.01f) return;

        float angle = Vector3.SignedAngle(current, target, axis);
        if (Mathf.Abs(angle) < 0.3f) angle = 0f;

        float speed = Mathf.Clamp(angle * Mathf.Deg2Rad * followStrength, -maxSpeed, maxSpeed);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = axis * speed;
    }
}
