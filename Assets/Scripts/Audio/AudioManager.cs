using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class AudioManager : MonoBehaviour
{
    [Header("StreamingAssets filenames (put files under Assets/StreamingAssets/)")]
    // Recommended structure:
    //   Assets/StreamingAssets/Audio/phase1.mp3
    //   Assets/StreamingAssets/Audio/phase2.mp3
    [SerializeField] private string phase1AudioFile = "Audio/phase1.mp3";
    [SerializeField] private string phase2AudioFile = "Audio/phase2.mp3";

    [Header("Playback")]
    [SerializeField] private bool loopPhase1 = true;
    [SerializeField] private bool loopPhase2 = true;
    [SerializeField] private float volume = 1f;

    private AudioSource audioSource;
    private Coroutine loadRoutine;
    private string currentFile;

    private void Awake()
    {
        EnsureAudioListenerExists();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.volume = volume;
        audioSource.spatialBlend = 0f;
    }

    public void PlayPhase1()
    {
        PlayFromStreamingAssets(phase1AudioFile, loopPhase1);
    }

    public void PlayPhase2()
    {
        PlayFromStreamingAssets(phase2AudioFile, loopPhase2);
    }

    public void StopAll()
    {
        currentFile = null;
        if (loadRoutine != null)
        {
            StopCoroutine(loadRoutine);
            loadRoutine = null;
        }
        if (audioSource != null)
            audioSource.Stop();
    }

    private void PlayFromStreamingAssets(string fileName, bool loop)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        if (audioSource == null)
            return;

        // Defensive: make sure Unity isn't globally muted.
        AudioListener.pause = false;
        if (AudioListener.volume <= 0.001f)
            AudioListener.volume = 1f;

        audioSource.volume = volume;
        audioSource.loop = loop;

        if (currentFile == fileName && audioSource.isPlaying)
            return;

        currentFile = fileName;

        if (loadRoutine != null)
            StopCoroutine(loadRoutine);
        loadRoutine = StartCoroutine(LoadAndPlayRoutine(fileName));
    }

    private IEnumerator LoadAndPlayRoutine(string fileName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        if (!File.Exists(path))
        {
            Debug.LogError($"[AudioManager] Missing file in StreamingAssets: '{path}'");
            loadRoutine = null;
            yield break;
        }

        string url = path;
        if (!url.StartsWith("file://"))
            url = "file:///" + url.Replace("\\", "/");

        Debug.Log($"[AudioManager] Loading audio: '{fileName}' from '{url}'");

        using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(url, GuessAudioType(fileName));
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[AudioManager] Failed to load '{fileName}': {req.error}");
            loadRoutine = null;
            yield break;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
        if (clip == null)
        {
            Debug.LogError($"[AudioManager] Loaded '{fileName}' but clip is null.");
            loadRoutine = null;
            yield break;
        }

        audioSource.clip = clip;
        audioSource.Play();
        Debug.Log($"[AudioManager] Playing '{fileName}' (loop={audioSource.loop}, vol={audioSource.volume}).");
        loadRoutine = null;
    }

    private static void EnsureAudioListenerExists()
    {
        if (Object.FindFirstObjectByType<AudioListener>() != null)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            cam = Object.FindFirstObjectByType<Camera>();

        if (cam == null)
        {
            Debug.LogWarning("[AudioManager] No Camera found to attach AudioListener.");
            return;
        }

        cam.gameObject.AddComponent<AudioListener>();
        Debug.Log("[AudioManager] Added missing AudioListener to camera.");
    }

    private static AudioType GuessAudioType(string fileName)
    {
        string ext = Path.GetExtension(fileName)?.ToLowerInvariant();
        return ext switch
        {
            ".wav" => AudioType.WAV,
            ".ogg" => AudioType.OGGVORBIS,
            ".mp3" => AudioType.MPEG,
            ".aiff" => AudioType.AIFF,
            _ => AudioType.UNKNOWN
        };
    }
}

