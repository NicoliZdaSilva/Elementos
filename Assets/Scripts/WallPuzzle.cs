using System;
using UnityEngine;

public class WallPuzzle : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] PieceSocket[] slots;

    public event Action Solved;
    bool active, solved;

    void Awake() => panel.SetActive(false);

    public void Activate()
    {
        if (active) return;
        active = true;
        panel.SetActive(true);
        foreach (var s in slots) s.Changed += Check;
        Debug.Log("Parede ativada");
    }

    void Check()
    {
        if (solved) return;
        foreach (var s in slots) if (!s.IsCorrect) return;
        solved = true;
        Debug.Log("Parede resolvida!");
        Solved?.Invoke();
    }
}