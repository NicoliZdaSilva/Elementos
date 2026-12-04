using UnityEngine;

/// <summary>
/// Luz pontual criada em tempo de execução. Com flicker &gt; 0 ela tremula como fogo
/// (tochas); com flicker = 0 vira uma luz fixa (ex.: luz da sala final).
/// </summary>
public class TorchFlicker : MonoBehaviour
{
    [SerializeField] Color color = new Color(1f, 0.55f, 0.2f);
    [SerializeField] float intensity = 4f;
    [SerializeField] float range = 12f;
    [Tooltip("Variação da intensidade (0 = luz fixa).")]
    [Range(0f, 1f)] [SerializeField] float flicker = 0.25f;
    [SerializeField] float flickerSpeed = 6f;
    [SerializeField] bool castShadows = false;

    Light lightSource;
    float seed;

    void Awake()
    {
        lightSource = GetComponent<Light>();
        if (lightSource == null) lightSource = gameObject.AddComponent<Light>();
        lightSource.type = LightType.Point;
        lightSource.color = color;
        lightSource.range = range;
        lightSource.intensity = intensity;
        lightSource.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
        seed = Random.value * 100f;
    }

    void Update()
    {
        if (flicker <= 0f) return;
        float n = Mathf.PerlinNoise(seed, Time.time * flickerSpeed); // 0..1
        lightSource.intensity = intensity * (1f - flicker + n * flicker * 2f);
    }
}
