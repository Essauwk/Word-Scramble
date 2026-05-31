using UnityEngine;
using UnityEngine.Video;

public class VideoManager : MonoBehaviour
{
    [SerializeField] private VideoPlayer[] videoPlayers;
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private GameObject screenSaverPanel;

    private void Awake()
    {
        StopVideos();
    }

    public void PlayVideos()
    {
        if (screenSaverPanel != null) screenSaverPanel.SetActive(false);
        if (videoPanel != null) videoPanel.SetActive(true);

        if (videoPlayers == null) return;
        foreach (VideoPlayer player in videoPlayers)
        {
            if (player == null) continue;
            player.isLooping = true;
            player.Play();
        }
    }

    public void StopVideos()
    {
        if (videoPanel != null) videoPanel.SetActive(false);
        if (screenSaverPanel != null) screenSaverPanel.SetActive(true);

        if (videoPlayers == null) return;
        foreach (VideoPlayer player in videoPlayers)
        {
            if (player == null) continue;
            player.Stop();
        }
    }
}
