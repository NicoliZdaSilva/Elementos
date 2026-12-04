using UnityEngine;

/// <summary>
/// Som ambiente que fica mais forte quanto mais perto o jogador está de uma "zona".
///
/// Zonas são GameObjects vazios cuja ESCALA define o tamanho de uma caixa
/// (ex.: escala 6 x 3 x 40 cobre um trecho de rio de 6 m de largura e 40 m de comprimento).
/// A cada frame o script acha o ponto mais próximo do jogador dentro dessas caixas,
/// coloca o AudioSource lá (para o som vir da direção certa) e ajusta o volume pela distância.
///
/// Exemplos de uso:
///  - Passarinhos: uma zona cobrindo a área das frutas, baseVolume baixo para ouvir um pouco
///    em toda a sala e maxVolume alto perto das frutas.
///  - Rio: várias zonas cobrindo o leito do rio. Perto das margens = distância ~0 = volume máximo.
///  - Morcegos: uma zona cobrindo a sala, maxVolume baixo.
///
/// Sem zonas configuradas, a posição deste próprio objeto é usada como fonte pontual.
/// </summary>
public class AmbientSoundZone : MonoBehaviour
{
    [Header("Áudio")]
    [SerializeField] AudioClip clip;
    [Tooltip("Opcional: grupo do Audio Mixer.")]
    [SerializeField] UnityEngine.Audio.AudioMixerGroup mixerGroup;
    [Range(0f, 1f)] [SerializeField] float maxVolume = 0.8f;
    [Tooltip("Volume mínimo enquanto o jogador estiver dentro do raio de 'Silêncio a partir de'. 0 = some totalmente.")]
    [Range(0f, 1f)] [SerializeField] float baseVolume = 0f;
    [Tooltip("Varia levemente o tom para os loops não soarem idênticos.")]
    [SerializeField] Vector2 pitchRange = new Vector2(0.97f, 1.03f);

    [Header("Zonas (a escala de cada Transform = tamanho da caixa)")]
    [SerializeField] Transform[] zones;

    [Header("Distâncias (m, medidas a partir da borda da zona)")]
    [Tooltip("Até essa distância o volume é máximo.")]
    [SerializeField] float fullVolumeDistance = 2f;
    [Tooltip("A partir dessa distância o volume é baseVolume (ou silêncio).")]
    [SerializeField] float silentDistance = 20f;

    [Header("Espacialização")]
    [Tooltip("0 = som 2D (sem direção), 1 = totalmente 3D.")]
    [Range(0f, 1f)] [SerializeField] float spatialAmount = 0.8f;
    [Tooltip("Suavização da mudança de volume (maior = mais rápido).")]
    [SerializeField] float volumeSmoothing = 4f;

    AudioSource source;
    Transform listener;
    Transform emitter;
    float currentVolume;

    void Awake()
    {
        // O AudioSource fica num filho que se move até o ponto mais próximo da zona.
        // Assim este objeto (e as zonas filhas dele) não saem do lugar.
        var emitterGo = new GameObject(name + "_Emissor");
        emitterGo.transform.SetParent(transform, false);
        emitter = emitterGo.transform;

        source = emitterGo.AddComponent<AudioSource>();
        source.clip = clip;
        source.outputAudioMixerGroup = mixerGroup;
        source.loop = true;
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        source.spread = 60f;
        // A atenuação é feita por este script; a curva do Unity fica plana.
        source.rolloffMode = AudioRolloffMode.Custom;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0f, 1f, 1f));
        source.maxDistance = 10000f;
        source.volume = 0f;
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
    }

    void Start()
    {
        FindListener();
        if (source.clip == null)
        {
            Debug.LogWarning($"[{name}] AmbientSoundZone sem AudioClip.");
            return;
        }
        source.time = Random.Range(0f, source.clip.length * 0.9f);
        source.Play();
    }

    void FindListener()
    {
        var l = FindFirstObjectByType<AudioListener>();
        if (l != null) listener = l.transform;
    }

    void Update()
    {
        if (listener == null) { FindListener(); if (listener == null) return; }

        Vector3 lp = listener.position;
        Vector3 closest = ClosestPoint(lp, out float distance);

        // Volume pela distância (curva suave).
        float t = Mathf.InverseLerp(fullVolumeDistance, silentDistance, distance);
        float falloff = 1f - Mathf.SmoothStep(0f, 1f, t);
        float target = distance <= silentDistance
            ? Mathf.Lerp(baseVolume, maxVolume, falloff)
            : 0f;

        currentVolume = Mathf.MoveTowards(currentVolume, target, volumeSmoothing * Time.deltaTime);
        source.volume = currentVolume;

        // Muito perto/dentro da zona o som fica "em volta" (2D); longe ele tem direção.
        source.spatialBlend = spatialAmount * Mathf.SmoothStep(0f, 1f, distance / Mathf.Max(0.01f, fullVolumeDistance));
        emitter.position = closest;
    }

    Vector3 ClosestPoint(Vector3 p, out float distance)
    {
        if (zones == null || zones.Length == 0)
        {
            distance = Vector3.Distance(p, transform.position);
            return transform.position;
        }

        Vector3 best = p;
        distance = float.MaxValue;
        foreach (Transform z in zones)
        {
            if (z == null) continue;
            Vector3 local = z.InverseTransformPoint(p);
            local.x = Mathf.Clamp(local.x, -0.5f, 0.5f);
            local.y = Mathf.Clamp(local.y, -0.5f, 0.5f);
            local.z = Mathf.Clamp(local.z, -0.5f, 0.5f);
            Vector3 c = z.TransformPoint(local);
            float d = Vector3.Distance(p, c);
            if (d < distance) { distance = d; best = c; }
        }
        if (distance == float.MaxValue) { distance = Vector3.Distance(p, transform.position); best = transform.position; }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        if (zones == null || zones.Length == 0)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, fullVolumeDistance);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, silentDistance);
            return;
        }

        foreach (Transform z in zones)
        {
            if (z == null) continue;
            Gizmos.matrix = z.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.15f);
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
        Gizmos.matrix = Matrix4x4.identity;
    }
}
