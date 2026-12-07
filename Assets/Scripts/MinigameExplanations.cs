using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Compa/Minigame Explanations")]
public class MinigameExplanations : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string id;
        public string titleEnglish;
        public string titleSpanish;
        [TextArea(4, 12)] public string english;
        [TextArea(4, 12)] public string spanish;
        public string sourceUrl;
    }
    [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
    public Entry Get(string id)
    {
        foreach (var entry in _entries) if (entry != null && entry.id == id) return entry;
        return null;
    }
}
