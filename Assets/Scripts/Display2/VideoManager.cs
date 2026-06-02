using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[Serializable]
public class VideoSlotViews
{
    public RawImage phase1View;
    public RawImage phase2View;
}

public class VideoManager : MonoBehaviour
{
    [Header("StreamingAssets filenames (optional). If set, videos play from StreamingAssets by URL.")]
    // Recommended structure:
    //   Assets/StreamingAssets/Video/Phase1/slot1.mp4 ... slot3.mp4
    //   Assets/StreamingAssets/Video/Phase2/slot1.mp4 ... slot3.mp4
    [SerializeField] private string[] phase1VideoFiles = new string[3] { "Video/Phase1/slot1.mp4", "Video/Phase1/slot2.mp4", "Video/Phase1/slot3.mp4" };
    [SerializeField] private string[] phase2VideoFiles = new string[3] { "Video/Phase2/slot1.mp4", "Video/Phase2/slot2.mp4", "Video/Phase2/slot3.mp4" };

    [Header("Slots (3 panels = one paper sheet)")]
    [SerializeField] private VideoSlotViews[] slots = new VideoSlotViews[3];

    [Header("Players — Phase 1: 1,2,3 | Phase 2: 4,5,6")]
    [SerializeField] private VideoPlayer[] phase1Players = new VideoPlayer[3];
    [SerializeField] private VideoPlayer[] phase2Players = new VideoPlayer[3];

    [Header("Panels")]
    [SerializeField] private RectTransform videoPanelRect;
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private GameObject display2ScreenSaverPanel;

    [Header("Burn dissolve — transition only")]
    [SerializeField] private PaperBurnReveal paperBurnReveal;

    private Coroutine transitionRoutine;
    private Coroutine phase2PrepareRoutine;
    private bool phase2Prepared;

    private void Awake()
    {
        if (videoPanelRect == null && videoPanel != null)
            videoPanelRect = videoPanel.GetComponent<RectTransform>();

        if (paperBurnReveal == null && videoPanel != null)
            paperBurnReveal = videoPanel.GetComponent<PaperBurnReveal>();

        ApplyStreamingAssetsUrls();
        MuteAllPlayers();
        StopVideos();
    }

    public void PreparePhase2InBackground()
    {
        if (phase2Prepared || phase2PrepareRoutine != null) return;
        phase2PrepareRoutine = StartCoroutine(PreparePhase2Routine());
    }

    public void PlayPhase1Videos()
    {
        phase2Prepared = false;
        if (phase2PrepareRoutine != null)
        {
            StopCoroutine(phase2PrepareRoutine);
            phase2PrepareRoutine = null;
        }

        if (display2ScreenSaverPanel != null) display2ScreenSaverPanel.SetActive(false);
        if (videoPanel != null) videoPanel.SetActive(true);

        paperBurnReveal?.RestorePhase1Materials();
        paperBurnReveal?.ResetReveal();

        ShowPhase2Layer(false);
        ShowPhase1Layer(true);

        StopAndDisablePlayers(phase2Players);
        EnablePlayers(phase1Players);
        MutePlayers(phase1Players);
        PlayPlayerSet(phase1Players);
    }

    public void TransitionToPhase2(Action onComplete)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(TransitionRoutine(onComplete));
    }

    public void TransitionToStartPage(Action onComplete)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(TransitionToStartRoutine(onComplete));
    }

    private IEnumerator TransitionRoutine(Action onComplete)
    {
        EnsurePhase2PlayingHidden();
        ShowPhase2Layer(true);

        yield return null;

        // 2) Procedural burn dissolve on live Phase 1 video
        paperBurnReveal?.ApplyPaperMaterialToPhase1();
        yield return null;

        if (paperBurnReveal != null)
            yield return paperBurnReveal.PlayReveal();
        else
            yield return new WaitForSeconds(2f);

        // 3) Done — remove Phase 1 layer, stop players 1–3
        paperBurnReveal?.RestorePhase1Materials();
        ShowPhase1Layer(false);
        StopAndDisablePlayers(phase1Players);

        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator TransitionToStartRoutine(Action onComplete)
    {
        ShowPhase1Layer(false);
        ShowPhase2Layer(true);

        paperBurnReveal?.ApplyPaperMaterialToPhase2();
        yield return null;

        if (paperBurnReveal != null)
            yield return paperBurnReveal.PlayReveal();
        else
            yield return new WaitForSeconds(1f);

        paperBurnReveal?.RestorePhase2Materials();
        StopVideos();

        transitionRoutine = null;
        onComplete?.Invoke();
    }

    public void StopVideos()
    {
        phase2Prepared = false;
        if (phase2PrepareRoutine != null)
        {
            StopCoroutine(phase2PrepareRoutine);
            phase2PrepareRoutine = null;
        }

        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        paperBurnReveal?.RestorePhase1Materials();
        paperBurnReveal?.ResetReveal();

        StopAndDisablePlayers(phase1Players);
        StopAndDisablePlayers(phase2Players);

        if (videoPanel != null) videoPanel.SetActive(false);
        if (display2ScreenSaverPanel != null) display2ScreenSaverPanel.SetActive(true);

        ShowPhase1Layer(true);
        ShowPhase2Layer(false);
    }

    public void ShowDisplay2ScreenSaver(bool show)
    {
        if (display2ScreenSaverPanel != null)
            display2ScreenSaverPanel.SetActive(show);
    }

    private IEnumerator PreparePhase2Routine()
    {
        EnsurePhase2PlayingHidden();
        phase2Prepared = true;
        phase2PrepareRoutine = null;
        yield break;
    }

    private void EnsurePhase2PlayingHidden()
    {
        EnablePlayers(phase2Players);
        MutePlayers(phase2Players);

        foreach (VideoPlayer player in phase2Players)
        {
            if (player == null) continue;
            player.isLooping = true;
            if ((player.source == VideoSource.VideoClip && player.clip != null || player.source == VideoSource.Url) && !player.isPrepared)
                player.Prepare();
        }

        PlayPlayerSet(phase2Players);
        phase2Prepared = true;
    }

    private void ShowPhase1Layer(bool show)
    {
        foreach (VideoSlotViews slot in slots)
        {
            if (slot?.phase1View != null)
                slot.phase1View.gameObject.SetActive(show);
        }
    }

    private void ShowPhase2Layer(bool show)
    {
        foreach (VideoSlotViews slot in slots)
        {
            if (slot?.phase2View != null)
                slot.phase2View.gameObject.SetActive(show);
        }
    }

    private static void EnablePlayers(VideoPlayer[] players)
    {
        if (players == null) return;
        foreach (VideoPlayer player in players)
        {
            if (player != null)
                player.gameObject.SetActive(true);
        }
    }

    private static void StopAndDisablePlayers(VideoPlayer[] players)
    {
        if (players == null) return;
        foreach (VideoPlayer player in players)
        {
            if (player == null) continue;
            player.Stop();
            player.gameObject.SetActive(false);
        }
    }

    private static void PlayPlayerSet(VideoPlayer[] players)
    {
        if (players == null) return;
        foreach (VideoPlayer player in players)
        {
            if (player == null || !player.gameObject.activeInHierarchy) continue;
            player.isLooping = true;
            player.Play();
        }
    }

    private void ApplyStreamingAssetsUrls()
    {
        ApplyUrlsToPlayers(phase1Players, phase1VideoFiles);
        ApplyUrlsToPlayers(phase2Players, phase2VideoFiles);
    }

    private static void ApplyUrlsToPlayers(VideoPlayer[] players, string[] files)
    {
        if (players == null || files == null) return;

        int count = Mathf.Min(players.Length, files.Length);
        for (int i = 0; i < count; i++)
        {
            VideoPlayer vp = players[i];
            string file = files[i];
            if (vp == null || string.IsNullOrWhiteSpace(file)) continue;

            string path = Path.Combine(Application.streamingAssetsPath, file);
            vp.source = VideoSource.Url;
            vp.url = path;
        }
    }

    private void MuteAllPlayers()
    {
        MutePlayers(phase1Players);
        MutePlayers(phase2Players);
    }

    private static void MutePlayers(VideoPlayer[] players)
    {
        if (players == null) return;
        foreach (VideoPlayer vp in players)
        {
            if (vp == null) continue;

            // No audio from videos (branding requirement)
            vp.audioOutputMode = VideoAudioOutputMode.None;
            if (vp.controlledAudioTrackCount > 0)
            {
                for (ushort t = 0; t < vp.controlledAudioTrackCount; t++)
                    vp.SetDirectAudioMute(t, true);
            }
            else
            {
                // Common case: track 0 exists even if count is 0 in editor sometimes
                vp.SetDirectAudioMute(0, true);
            }
        }
    }
}
