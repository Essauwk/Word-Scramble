using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// TMP typewriter using maxVisibleCharacters (reliable vs string concat on TMP).
/// </summary>
public static class TextTypewriter
{
    /// <summary>Full string in TMP but nothing visible — use before panel/text animations.</summary>
    public static void PrepareHidden(TMP_Text label, string fullText = null)
    {
        if (label == null) return;

        if (fullText != null)
            label.text = fullText;

        label.ForceMeshUpdate();
        label.maxVisibleCharacters = 0;
    }

    public static IEnumerator Erase(TMP_Text label, float charDelay = 0.04f)
    {
        if (label == null)
            yield break;

        label.ForceMeshUpdate();
        int visible = label.text.Length;

        while (visible > 0)
        {
            visible--;
            label.maxVisibleCharacters = visible;

            if (visible > 0 && charDelay > 0f)
                yield return new WaitForSeconds(charDelay);
            else if (visible > 0)
                yield return null;
        }

        label.text = string.Empty;
        label.maxVisibleCharacters = int.MaxValue;
    }

    public static IEnumerator TypeIn(TMP_Text label, string fullText, float charDelay = 0.055f)
    {
        if (label == null)
            yield break;

        fullText ??= string.Empty;
        PrepareHidden(label, fullText);

        int total = fullText.Length;
        for (int i = 1; i <= total; i++)
        {
            label.maxVisibleCharacters = i;

            if (i < total && charDelay > 0f)
                yield return new WaitForSeconds(charDelay);
            else if (i < total)
                yield return null;
        }

        label.maxVisibleCharacters = int.MaxValue;
    }

    static readonly char[] ScrambleChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".ToCharArray();

    /// <summary>Brief random letters then typewriter — text stays in place.</summary>
    public static IEnumerator ScrambleTease(TMP_Text label, string fullText, float duration, float tickRate = 0.04f)
    {
        if (label == null)
            yield break;

        fullText ??= string.Empty;
        if (fullText.Length == 0)
            yield break;

        var builder = new System.Text.StringBuilder(fullText.Length);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            builder.Clear();
            for (int i = 0; i < fullText.Length; i++)
            {
                char c = fullText[i];
                if (char.IsWhiteSpace(c) || char.IsPunctuation(c))
                    builder.Append(c);
                else
                    builder.Append(ScrambleChars[Random.Range(0, ScrambleChars.Length)]);
            }

            label.text = builder.ToString();
            label.maxVisibleCharacters = int.MaxValue;

            elapsed += tickRate > 0f ? tickRate : Time.deltaTime;
            yield return new WaitForSeconds(tickRate > 0f ? tickRate : 0f);
        }

        PrepareHidden(label, fullText);
    }

    public static IEnumerator Replace(TMP_Text label, string newText, float eraseDelay, float typeDelay)
    {
        if (label != null && label.text.Length > 0)
            yield return Erase(label, eraseDelay);

        yield return TypeIn(label, newText, typeDelay);
    }
}
