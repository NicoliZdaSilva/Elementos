using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class KeypadLock : MonoBehaviour
{
    [SerializeField] int[] code = { 6, 3, 5 };
    [SerializeField] TMP_Text display;
    [SerializeField] float resetDelay = 1.2f;
    [SerializeField] UnityEvent onCorrect;

    readonly List<int> typed = new();
    bool solved, busy;

    void Start() => UpdateDisplay();

    public void Press(int digit)
    {
        if (solved || busy) return;

        typed.Add(digit);
        UpdateDisplay();
        if (typed.Count < code.Length) return;

        bool ok = true;
        for (int i = 0; i < code.Length; i++)
            if (typed[i] != code[i]) ok = false;

        if (ok)
        {
            solved = true;
            if (display != null) display.text = "OK";
            Debug.Log("Senha correta!");
            onCorrect.Invoke();
        }
        else
        {
            StartCoroutine(WrongRoutine());
        }
    }

    IEnumerator WrongRoutine()
    {
        busy = true;
        if (display != null) display.text = "ERRO";
        yield return new WaitForSeconds(resetDelay);
        typed.Clear();
        busy = false;
        UpdateDisplay();
    }

    void UpdateDisplay()
    {
        if (display == null) return;
        var sb = new StringBuilder();
        for (int i = 0; i < code.Length; i++)
            sb.Append(i < typed.Count ? typed[i].ToString() : "_").Append(' ');
        display.text = sb.ToString().TrimEnd();
    }
}