using System.Collections;
using UnityEngine;

public class TotemController : MonoBehaviour
{
    [Header("Pedras no totem")]
    [SerializeField] TotemSocket socketPD1;
    [SerializeField] TotemSocket socketPD2;

    [Header("Parede dos pares")]
    [SerializeField] WallPuzzle wall;

    [Header("Pedra final e placas (ordem: Árvore, Água, Rocha)")]
    [SerializeField] GameObject finalStone;
    [SerializeField] PokeButton[] plates;

    [Header("Sucesso")]
    [SerializeField] GameObject exitButton;
    [SerializeField] Renderer totemRenderer;
    [SerializeField] Light totemLight;
    [SerializeField] Color glowColor = new Color(1f, 0.85f, 0.3f);

    [Header("Cores das placas")]
    [SerializeField] Color idleColor = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] Color okColor = new Color(0.2f, 1f, 0.3f, 0.5f);
    [SerializeField] Color wrongColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    int next;
    float lastPress;
    bool wallStarted, sequenceOn, finished, busy;

    void Start()
    {
        socketPD1.Changed += CheckSockets;
        socketPD2.Changed += CheckSockets;
        wall.Solved += OnWallSolved;

        for (int i = 0; i < plates.Length; i++)
        {
            int index = i;
            plates[index].Pressed += () => OnPlate(index);
            plates[index].gameObject.SetActive(false);
        }

        finalStone.SetActive(false);
        exitButton.SetActive(false);
        if (totemLight != null) totemLight.enabled = false;
    }

    void CheckSockets()
    {
        if (wallStarted || !socketPD1.IsFilled || !socketPD2.IsFilled) return;
        wallStarted = true;
        Debug.Log("Totem: PD1 e PD2 encaixadas");
        wall.Activate();
    }

    void OnWallSolved()
    {
        finalStone.SetActive(true);
        foreach (var p in plates)
        {
            p.gameObject.SetActive(true);
            p.SetColor(idleColor);
        }
        sequenceOn = true;
    }

    void OnPlate(int i)
    {
        if (!sequenceOn || finished || busy) return;
        if (!socketPD1.IsFilled || !socketPD2.IsFilled) return;
        if (Time.time - lastPress < 0.4f) return;   // evita toque duplo
        lastPress = Time.time;

        if (i == next)
        {
            plates[i].SetColor(okColor);
            next++;
            Debug.Log($"Sequência: {next}/{plates.Length}");
            if (next >= plates.Length) Success();
        }
        else
        {
            StartCoroutine(Fail());
        }
    }

    IEnumerator Fail()
    {
        busy = true;
        foreach (var p in plates) p.SetColor(wrongColor);
        yield return new WaitForSeconds(0.9f);
        foreach (var p in plates) p.SetColor(idleColor);
        next = 0;
        busy = false;
    }

    void Success()
    {
        finished = true;
        Debug.Log("Totem: sequência correta!");
        if (totemRenderer != null) totemRenderer.material.color = glowColor;
        if (totemLight != null)
        {
            totemLight.color = glowColor;
            totemLight.enabled = true;
        }
        exitButton.SetActive(true);
    }
}