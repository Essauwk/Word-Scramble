using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WordManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private string jsonResourcePath = "words";

    private WordsDatabase database;
    private readonly List<WordEntry> phase1Round = new();
    private readonly List<WordEntry> phase2Round = new();

    public IReadOnlyList<WordEntry> Phase1Round => phase1Round;
    public IReadOnlyList<WordEntry> Phase2Round => phase2Round;
    public WordsDatabase Database => database;

    private void Awake()
    {
        LoadDatabase();
    }

    public void LoadDatabase()
    {
        TextAsset json = Resources.Load<TextAsset>(jsonResourcePath);
        if (json == null)
        {
            Debug.LogError($"WordManager: Could not load JSON at Resources/{jsonResourcePath}");
            database = new WordsDatabase();
            return;
        }

        database = JsonUtility.FromJson<WordsDatabase>(json.text);
        gameManager?.SyncWordCountsFromDatabase(database);
    }

    public void PrepareNewRound()
    {
        if (database == null) LoadDatabase();
        gameManager?.SyncWordCountsFromDatabase(database);

        phase1Round.Clear();
        phase2Round.Clear();

        int p1Count = gameManager != null ? gameManager.Phase1WordCount : 5;
        int p2Count = gameManager != null ? gameManager.Phase2WordCount : 5;
        phase1Round.AddRange(PickRandomWords(database.phase1.words, p1Count));
        phase2Round.AddRange(PickRandomWords(database.phase2.words, p2Count));
    }

    private static List<WordEntry> PickRandomWords(List<WordEntry> source, int count)
    {
        if (source == null || source.Count == 0) return new List<WordEntry>();

        int take = Mathf.Clamp(count, 1, source.Count);
        return source.OrderBy(_ => Random.value).Take(take).ToList();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (database == null && Application.isPlaying == false)
            LoadDatabase();
        else if (database != null && gameManager != null)
            gameManager.SyncWordCountsFromDatabase(database);
    }
#endif
}
