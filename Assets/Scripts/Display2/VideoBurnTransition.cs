using System.Collections;
using UnityEngine;

/// <summary>
/// Legacy entry point — delegates to unified paper burn on VideoManager.
/// </summary>
public static class VideoBurnTransition
{
    public static IEnumerator PlayPaperBurn(PaperBurnReveal reveal)
    {
        if (reveal == null) yield break;
        yield return reveal.PlayReveal();
    }
}
