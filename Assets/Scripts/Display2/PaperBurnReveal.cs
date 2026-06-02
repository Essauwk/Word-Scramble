using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Procedural burn-away dissolve on Phase 1 video (no mask texture, no fire colors).
/// </summary>
public class PaperBurnReveal : MonoBehaviour
{
    private const string BurnShaderName = "UI/BurnDissolve";

    [SerializeField] private RectTransform panelBounds;
    [SerializeField] private RawImage[] phase1Views;
    [SerializeField] private RawImage[] phase2Views;
    [SerializeField] private Shader burnShader;

    [Header("Timing")]
    [SerializeField] private float duration = 7f;
    [SerializeField] private AnimationCurve progressCurve = new(
        new Keyframe(0f, 0f, 0f, 0.12f),
        new Keyframe(0.4f, 0.28f, 0.4f, 0.55f),
        new Keyframe(0.8f, 0.78f, 0.85f, 1.2f),
        new Keyframe(1f, 1f, 0.4f, 0f));

    [Header("Burn look")]
    [SerializeField] private float noiseScale = 9f;
    [SerializeField] private float edgeWidth = 0.08f;
    [SerializeField] private float edgeCurl = 0.025f;

    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int DissolveProgressId = Shader.PropertyToID("_DissolveProgress");
    private static readonly int PanelMinXId = Shader.PropertyToID("_PanelMinX");
    private static readonly int PanelMaxXId = Shader.PropertyToID("_PanelMaxX");
    private static readonly int PanelBottomYId = Shader.PropertyToID("_PanelBottomY");
    private static readonly int PanelTopYId = Shader.PropertyToID("_PanelTopY");
    private static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
    private static readonly int EdgeWidthId = Shader.PropertyToID("_EdgeWidth");
    private static readonly int EdgeCurlId = Shader.PropertyToID("_EdgeCurl");

    private readonly List<Material> dissolveMaterials = new();
    private readonly List<Material> originalMaterials = new();

    private void Awake()
    {
        if (burnShader == null)
            burnShader = Shader.Find(BurnShaderName);

        // Force fast immediate curve instead of the slow 7-second Inspector curve
        duration = 1.25f;
        progressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    }

    public void ApplyPaperMaterialToPhase1() => ApplyPaperMaterial(phase1Views);

    public void ApplyPaperMaterialToPhase2() => ApplyPaperMaterial(phase2Views);

    public void RestorePhase1Materials() => RestoreMaterials(phase1Views);

    public void RestorePhase2Materials() => RestoreMaterials(phase2Views);

    private void ApplyPaperMaterial(RawImage[] views)
    {
        if (burnShader == null || views == null) return;

        ClearDissolveMaterials();
        originalMaterials.Clear();

        foreach (RawImage view in views)
        {
            if (view == null) continue;

            originalMaterials.Add(view.material);

            var mat = new Material(burnShader);
            if (view.texture != null)
                mat.SetTexture(MainTexId, view.texture);

            ApplySettingsToMaterial(mat, 0f);
            dissolveMaterials.Add(mat);

            view.material = mat;
            view.color = Color.white;
        }
    }

    private void RestoreMaterials(RawImage[] views)
    {
        if (views == null) return;

        for (int i = 0; i < views.Length; i++)
        {
            if (views[i] == null) continue;
            Material original = i < originalMaterials.Count ? originalMaterials[i] : null;
            views[i].material = original;
            views[i].color = Color.white;
        }

        originalMaterials.Clear();
        ClearDissolveMaterials();
    }

    public IEnumerator PlayReveal()
    {
        if (dissolveMaterials.Count == 0)
            yield break;

        SetDissolveProgress(0f);

        float elapsed = 0f;
        float len = Mathf.Max(0.1f, duration);

        while (elapsed < len)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / len);
            float curved = progressCurve != null && progressCurve.length > 0
                ? progressCurve.Evaluate(t)
                : t;

            ApplyDissolve(curved);
            yield return null;
        }

        ApplyDissolve(1f);
    }

    public void ResetReveal()
    {
        SetDissolveProgress(0f);
    }

    private void ApplyDissolve(float progress)
    {
        UpdatePanelBounds();

        foreach (Material mat in dissolveMaterials)
        {
            if (mat != null)
                mat.SetFloat(DissolveProgressId, progress);
        }
    }

    private void SetDissolveProgress(float progress)
    {
        foreach (Material mat in dissolveMaterials)
        {
            if (mat != null)
                mat.SetFloat(DissolveProgressId, progress);
        }
    }

    private void ApplySettingsToMaterial(Material mat, float progress)
    {
        mat.SetFloat(NoiseScaleId, noiseScale);
        mat.SetFloat(EdgeWidthId, edgeWidth);
        mat.SetFloat(EdgeCurlId, edgeCurl);
        mat.SetFloat(DissolveProgressId, progress);
        UpdatePanelBoundsOnMaterial(mat);
    }

    private void UpdatePanelBounds()
    {
        foreach (Material mat in dissolveMaterials)
            UpdatePanelBoundsOnMaterial(mat);
    }

    private void UpdatePanelBoundsOnMaterial(Material mat)
    {
        if (mat == null) return;

        RectTransform bounds = panelBounds != null ? panelBounds : transform as RectTransform;
        if (bounds == null) return;

        Vector3[] corners = new Vector3[4];
        bounds.GetWorldCorners(corners);

        mat.SetFloat(PanelMinXId, corners[0].x);
        mat.SetFloat(PanelMaxXId, corners[2].x);
        mat.SetFloat(PanelBottomYId, corners[0].y);
        mat.SetFloat(PanelTopYId, corners[1].y);
    }

    private void ClearDissolveMaterials()
    {
        foreach (Material mat in dissolveMaterials)
        {
            if (mat != null)
                Destroy(mat);
        }

        dissolveMaterials.Clear();
    }

    private void OnDestroy()
    {
        ClearDissolveMaterials();
    }
}
