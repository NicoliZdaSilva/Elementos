using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Escurece o ambiente quando a cabeça do jogador está dentro desta caixa
/// (escala do Transform = tamanho): apaga o sol (luz direcional) e reduz a luz ambiente
/// e os reflexos do céu. Assim só as luzes locais (tochas) iluminam.
/// Ao sair da caixa, tudo volta ao normal.
/// </summary>
public class LightingZone : MonoBehaviour
{
    [Tooltip("Intensidade do sol dentro da zona (0 = apagado).")]
    [Range(0f, 1f)] [SerializeField] float sunFactor = 0f;
    [Tooltip("Fração da luz ambiente (céu) dentro da zona.")]
    [Range(0f, 1f)] [SerializeField] float ambientFactor = 0.08f;
    [Tooltip("Fração dos reflexos do céu dentro da zona.")]
    [Range(0f, 1f)] [SerializeField] float reflectionFactor = 0.1f;
    [Tooltip("Segundos para a transição de luz.")]
    [SerializeField] float transitionTime = 1.2f;

    Light sun;
    float sunIntensity, ambientIntensity, reflectionIntensity;
    Color ambientLight, ambientSky, ambientEquator, ambientGround;
    SphericalHarmonicsL2 ambientProbe;
    Transform cam;
    float blend; // 0 = fora, 1 = dentro

    void Start()
    {
        sun = RenderSettings.sun;
        if (sun == null)
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }

        if (sun != null) sunIntensity = sun.intensity;
        ambientIntensity = RenderSettings.ambientIntensity;
        reflectionIntensity = RenderSettings.reflectionIntensity;
        ambientLight = RenderSettings.ambientLight;
        ambientSky = RenderSettings.ambientSkyColor;
        ambientEquator = RenderSettings.ambientEquatorColor;
        ambientGround = RenderSettings.ambientGroundColor;
        ambientProbe = RenderSettings.ambientProbe;
    }

    void Update()
    {
        if (cam == null) { if (Camera.main == null) return; cam = Camera.main.transform; }

        Vector3 local = transform.InverseTransformPoint(cam.position);
        bool inside = Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.y) <= 0.5f && Mathf.Abs(local.z) <= 0.5f;

        float target = inside ? 1f : 0f;
        if (Mathf.Approximately(blend, target)) return;
        blend = Mathf.MoveTowards(blend, target, Time.deltaTime / Mathf.Max(0.01f, transitionTime));
        Apply(blend);
    }

    void Apply(float t)
    {
        if (sun != null) sun.intensity = sunIntensity * Mathf.Lerp(1f, sunFactor, t);

        float a = Mathf.Lerp(1f, ambientFactor, t);
        RenderSettings.ambientIntensity = ambientIntensity * a;
        RenderSettings.ambientLight = ambientLight * a;
        RenderSettings.ambientSkyColor = ambientSky * a;
        RenderSettings.ambientEquatorColor = ambientEquator * a;
        RenderSettings.ambientGroundColor = ambientGround * a;
        RenderSettings.ambientProbe = ambientProbe * a;
        RenderSettings.reflectionIntensity = reflectionIntensity * Mathf.Lerp(1f, reflectionFactor, t);
    }

    void OnDisable() { if (blend > 0f) Apply(0f); }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.15f);
        Gizmos.DrawCube(Vector3.zero, Vector3.one);
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
}
