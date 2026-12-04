using TMPro;
using UnityEngine;

/// <summary>
/// Texto 3D (TextMeshPro) criado em tempo de execução.
/// Com "Face Player" ligado, o texto fica sempre virado para a câmera do jogador.
/// </summary>
public class FloatingText : MonoBehaviour
{
    [TextArea(2, 6)]
    [SerializeField] string text = "Texto";
    [Tooltip("Tamanho da fonte (10 = 1 m de altura de linha, aprox.).")]
    [SerializeField] float fontSize = 1.8f;
    [Tooltip("Largura da área de texto em metros (quebra de linha automática).")]
    [SerializeField] float width = 2.6f;
    [SerializeField] Color color = Color.white;
    [SerializeField] bool facePlayer = true;
    [Tooltip("Distância máxima para o texto aparecer (0 = sempre visível).")]
    [SerializeField] float showDistance = 0f;
    [Tooltip("Opcional: o texto só aparece enquanto este objeto estiver ativo.")]
    [SerializeField] GameObject showWhenActive;
    [Tooltip("Opcional: o texto some quando este objeto ficar ativo.")]
    [SerializeField] GameObject hideWhenActive;

    TextMeshPro tmp;
    Transform cam;

    void Start()
    {
        var go = new GameObject("Texto");
        go.transform.SetParent(transform, false);
        tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.rectTransform.sizeDelta = new Vector2(width, 10f);
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 255);

        if (Camera.main != null) cam = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (tmp == null) return;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        bool visible = true;
        if (showWhenActive != null && !showWhenActive.activeInHierarchy) visible = false;
        if (hideWhenActive != null && hideWhenActive.activeInHierarchy) visible = false;
        if (showDistance > 0f && Vector3.Distance(cam.position, transform.position) > showDistance) visible = false;
        tmp.enabled = visible;

        if (facePlayer)
        {
            Vector3 dir = transform.position - cam.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                tmp.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }
}
