using System.Collections;
using UnityEngine;

/// <summary>
/// Faz os objetos da lista sumirem depois de alguns segundos (encolhendo suavemente).
/// Se a lista estiver vazia, some com o próprio objeto onde o script está.
/// </summary>
public class DisappearAfter : MonoBehaviour
{
    [Tooltip("Segundos até começar a sumir (contados a partir do início da cena).")]
    [SerializeField] float delay = 10f;
    [Tooltip("Duração da animação de encolher (0 = some na hora).")]
    [SerializeField] float shrinkDuration = 0.6f;
    [Tooltip("Objetos que vão sumir. Vazio = este objeto.")]
    [SerializeField] GameObject[] targets;

    IEnumerator Start()
    {
        if (targets == null || targets.Length == 0) targets = new[] { gameObject };

        yield return new WaitForSeconds(delay);

        var startScales = new Vector3[targets.Length];
        for (int i = 0; i < targets.Length; i++)
            if (targets[i] != null) startScales[i] = targets[i].transform.localScale;

        for (float t = 0f; t < shrinkDuration; t += Time.deltaTime)
        {
            float k = 1f - Mathf.SmoothStep(0f, 1f, t / shrinkDuration);
            for (int i = 0; i < targets.Length; i++)
                if (targets[i] != null) targets[i].transform.localScale = startScales[i] * k;
            yield return null;
        }

        foreach (GameObject g in targets)
            if (g != null && g != gameObject) g.SetActive(false);
        if (System.Array.IndexOf(targets, gameObject) >= 0) gameObject.SetActive(false);
    }
}
