using System;
using System.Collections.Generic;

[Serializable]
public class WordEntry
{
    public string correct;
    public string scrambled;
}

[Serializable]
public class PhaseWords
{
    public List<WordEntry> words = new();
}

[Serializable]
public class WordsDatabase
{
    public PhaseWords phase1 = new();
    public PhaseWords phase2 = new();
}
