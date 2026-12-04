using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Impede que a cabeça (câmera) atravesse paredes e obstáculos.
///
/// Por que é necessário: no XR Interaction Simulator o WASD move o HMD simulado (a câmera
/// dentro do XR Origin), e não o CharacterController. Por isso a câmera atravessa tudo.
/// O mesmo acontece no óculos real quando a pessoa anda fisicamente.
///
/// Como funciona: a cada frame, uma esfera do tamanho da cabeça é testada contra os
/// colisores das camadas escolhidas. Se a cabeça entrou em algo, o XR Origin inteiro é
/// empurrado de volta (só na horizontal), o que faz a pessoa "deslizar" ao longo da parede.
/// Movimentos rápidos também são checados com SphereCast para não atravessar paredes finas.
///
/// Coloque este script no GameObject "XR Origin (XR Rig)".
/// </summary>
[DefaultExecutionOrder(1000)] // roda depois da locomoção e do simulador
public class HeadCollisionBlocker : MonoBehaviour
{
    [Tooltip("XR Origin do jogador. Se vazio, procura neste objeto.")]
    [SerializeField] XROrigin xrOrigin;

    [Tooltip("Transform da cabeça. Se vazio, usa a câmera do XR Origin.")]
    [SerializeField] Transform head;

    [Tooltip("Camadas que bloqueiam a cabeça (ex.: Default para paredes e Obstaculo).")]
    [SerializeField] LayerMask obstacleLayers = (1 << 0) | (1 << 3);

    [Tooltip("Raio da 'cabeça' em metros.")]
    [SerializeField] float headRadius = 0.2f;

    [Tooltip("Ignora objetos com Rigidbody dinâmico (itens que podem ser pegos, porta destrancada).")]
    [SerializeField] bool ignoreDynamicRigidbodies = true;

    [Tooltip("Deslocamentos da cabeça maiores que isso em um único frame são tratados como teleporte.")]
    [SerializeField] float teleportThreshold = 0.75f;

    const float Skin = 0.01f;
    readonly Collider[] overlaps = new Collider[16];
    SphereCollider probe;
    Transform originRoot;
    Vector3 lastHeadPos;
    bool hasLast;

    void Awake()
    {
        if (xrOrigin == null) xrOrigin = GetComponentInParent<XROrigin>();
        if (xrOrigin == null) xrOrigin = FindFirstObjectByType<XROrigin>();
        originRoot = xrOrigin != null ? xrOrigin.transform : transform;
        if (head == null && xrOrigin != null && xrOrigin.Camera != null) head = xrOrigin.Camera.transform;

        // Esfera usada só para cálculo de penetração (trigger, camada Ignore Raycast).
        var probeGo = new GameObject("HeadCollisionProbe");
        probeGo.hideFlags = HideFlags.HideInHierarchy;
        probeGo.layer = 2; // Ignore Raycast
        probe = probeGo.AddComponent<SphereCollider>();
        probe.isTrigger = true;
        probe.radius = headRadius;
    }

    void OnDestroy()
    {
        if (probe != null) Destroy(probe.gameObject);
    }

    void OnEnable() => hasLast = false;

    void LateUpdate()
    {
        if (head == null) return;

        Vector3 headPos = head.position;
        probe.radius = headRadius;

        // 1) Movimento grande num frame só: evita atravessar paredes finas.
        if (hasLast)
        {
            Vector3 delta = headPos - lastHeadPos;
            float dist = delta.magnitude;
            // Saltos maiores que teleportThreshold são teleporte: não bloqueia.
            if (dist > headRadius * 0.5f && dist < teleportThreshold &&
                Physics.SphereCast(lastHeadPos, headRadius * 0.9f, delta / dist, out RaycastHit hit, dist,
                                   obstacleLayers, QueryTriggerInteraction.Ignore) &&
                !ShouldIgnore(hit.collider))
            {
                Vector3 allowed = lastHeadPos + delta / dist * Mathf.Max(0f, hit.distance - Skin);
                Vector3 correction = allowed - headPos;
                correction.y = 0f;
                ShiftOrigin(correction);
                headPos += correction;
            }
        }

        // 2) Resolve penetração (permite deslizar ao longo da parede).
        for (int iteration = 0; iteration < 3; iteration++)
        {
            int count = Physics.OverlapSphereNonAlloc(headPos, headRadius, overlaps, obstacleLayers,
                                                      QueryTriggerInteraction.Ignore);
            Vector3 push = Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                Collider col = overlaps[i];
                if (col == null || ShouldIgnore(col)) continue;

                if (Physics.ComputePenetration(probe, headPos, Quaternion.identity,
                                               col, col.transform.position, col.transform.rotation,
                                               out Vector3 dir, out float depth))
                {
                    Vector3 p = dir * (depth + Skin);
                    p.y = 0f;
                    push += p;
                }
            }

            if (push.sqrMagnitude < 1e-8f) break;
            ShiftOrigin(push);
            headPos += push;
        }

        lastHeadPos = headPos;
        hasLast = true;
    }

    bool ShouldIgnore(Collider col)
    {
        if (col == probe) return true;
        if (col.transform.IsChildOf(originRoot)) return true; // mãos, CharacterController etc.
        // Itens soltos são ignorados, mas objetos presos por junta (portas) continuam bloqueando.
        if (ignoreDynamicRigidbodies && col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic &&
            col.attachedRigidbody.GetComponent<Joint>() == null)
            return true;
        return false;
    }

    void ShiftOrigin(Vector3 offset)
    {
        if (offset.sqrMagnitude < 1e-10f) return;
        originRoot.position += offset;
    }

    void OnDrawGizmosSelected()
    {
        Transform h = head;
        if (h == null)
        {
            var o = xrOrigin != null ? xrOrigin : GetComponentInParent<XROrigin>();
            if (o != null && o.Camera != null) h = o.Camera.transform;
        }
        if (h == null) return;
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);
        Gizmos.DrawWireSphere(h.position, headRadius);
    }
}
