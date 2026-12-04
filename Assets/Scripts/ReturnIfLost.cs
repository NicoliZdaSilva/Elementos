using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Proteções para itens que podem ser pegos (pedras/bolas):
/// 1) Se a mão passar através de uma parede, o item é SOLTO antes de ser arrastado junto
///    (quando a mão se afasta demais do item, sinal de que algo está entre os dois).
/// 2) Se o item ficar preso dentro de uma parede/objeto, cair do mapa ou ficar longe demais,
///    ele volta para a última posição segura.
/// Também liga a detecção de colisão Continuous Dynamic.
/// </summary>
public class ReturnIfLost : MonoBehaviour
{
    [Header("Soltar ao atravessar parede")]
    [Tooltip("Distância (m) entre o item e a mão para soltar automaticamente.")]
    [SerializeField] float breakDistance = 15f;

    [Header("Item perdido")]
    [Tooltip("Abaixo desta altura (Y) o item é considerado perdido.")]
    [SerializeField] float minY = -3f;
    [Tooltip("Distância máxima da última posição segura (0 = não usar). Cair de alto não conta como perdido.")]
    [SerializeField] float maxDistance = 0f;
    [Tooltip("Segundos perdido/preso antes de voltar.")]
    [SerializeField] float lostSeconds = 1f;

    Rigidbody rb;
    XRGrabInteractable grab;
    Collider ownCollider;
    Transform player;
    Vector3 safePos;
    Quaternion safeRot;
    float lostTime;
    readonly Collider[] hits = new Collider[8];
    bool reachedHand;   // só solta depois que o item já chegou na mão (permite puxar de longe com o raio)

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        ownCollider = GetComponent<Collider>();
        if (rb != null) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (grab != null) grab.selectEntered.AddListener(_ => reachedHand = false);
    }

    void Start()
    {
        var origin = FindFirstObjectByType<XROrigin>();
        if (origin != null)
        {
            player = origin.transform;
            // O item não colide com o corpo do jogador nem com o saco/caixa de itens preso nele
            // (senão ele bate no saco, não acompanha a mão e é solto).
            if (ownCollider != null)
                foreach (Collider c in origin.GetComponentsInChildren<Collider>(true))
                    if (!c.isTrigger) Physics.IgnoreCollision(ownCollider, c, true);
        }
    }

    void OnEnable() => SaveSafe();   // posição inicial / ao sair do baú

    void SaveSafe()
    {
        safePos = transform.position;
        safeRot = transform.rotation;
        lostTime = 0f;
    }

    void FixedUpdate()
    {
        if (grab == null || !grab.isSelected || grab.interactorsSelecting.Count == 0) return;

        var interactor = grab.interactorsSelecting[0];
        if (interactor is XRSocketInteractor) return;   // encaixado no totem/socket: não soltar
        Transform hand = interactor.GetAttachTransform(grab);
        Transform itemAttach = grab.GetAttachTransform(interactor);
        if (hand == null || itemAttach == null) return;

        float dist = Vector3.Distance(hand.position, itemAttach.position);

        // Pegando de longe (raio): espera o item chegar até a mão antes de vigiar.
        if (!reachedHand)
        {
            if (dist <= breakDistance) reachedHand = true;
            return;
        }

        // Já estava na mão, mas a mão se afastou e o item não acompanhou: tem algo no caminho. Solta.
        if (dist > breakDistance && grab.interactionManager != null)
        {
            grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }
    }

    void Update()
    {
        bool held = grab != null && grab.isSelected;
        if (held) { lostTime = 0f; return; }

        bool lost = transform.position.y < minY ||
                    (maxDistance > 0f && Vector3.Distance(transform.position, safePos) > maxDistance) ||
                    IsInsideSomething();

        if (!lost)
        {
            // Posição segura = último lugar onde o item ficou PARADO e apoiado (não onde estava na mão).
            bool resting = rb == null || rb.isKinematic || rb.linearVelocity.sqrMagnitude < 0.0025f;
            if (resting) SaveSafe();
            lostTime = 0f;
            return;
        }

        lostTime += Time.deltaTime;
        if (lostTime < lostSeconds) return;

        if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        transform.SetPositionAndRotation(safePos + Vector3.up * 0.05f, safeRot);
        if (rb != null) { rb.position = transform.position; rb.rotation = transform.rotation; }
        lostTime = 0f;
        Debug.Log($"[{name}] Item perdido/preso devolvido para {safePos}");
    }

    // O item está realmente ENTERRADO em algum colisor sólido (parede, rocha)?
    // Encostar/estar apoiado no chão não conta: exige penetração de boa parte do tamanho do item.
    bool IsInsideSomething()
    {
        if (ownCollider == null) return false;
        Bounds ob = ownCollider.bounds;
        float minExtent = Mathf.Min(ob.extents.x, ob.extents.y, ob.extents.z);
        float maxExtent = Mathf.Max(ob.extents.x, ob.extents.y, ob.extents.z);
        int n = Physics.OverlapSphereNonAlloc(ob.center, maxExtent, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i];
            if (c == null || c == ownCollider) continue;
            if (rb != null && c.attachedRigidbody == rb) continue;
            if (player != null && c.transform.IsChildOf(player)) continue;
            if (Physics.ComputePenetration(ownCollider, ownCollider.transform.position, ownCollider.transform.rotation,
                                           c, c.transform.position, c.transform.rotation, out _, out float depth)
                && depth > Mathf.Max(0.02f, minExtent * 0.8f))
                return true;
        }
        return false;
    }
}
