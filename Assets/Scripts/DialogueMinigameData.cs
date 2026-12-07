using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Compa/Dialogue Minigame")]
public class DialogueMinigameData : ScriptableObject
{
    [Serializable]
    public class Reply
    {
        [TextArea(1, 4)] public string english;
        [TextArea(1, 4)] public string spanish;
    }
    [Serializable]
    public class Beat
    {
        public bool isPlayer;
        public bool atCompa;
        [TextArea(2, 6)] public string english;
        [TextArea(2, 6)] public string spanish;
        public string actionEnglish;
        public string actionSpanish;
        public Reply[] choices = Array.Empty<Reply>();
    }
    [SerializeField] private Beat[] _beats = Array.Empty<Beat>();
    public Beat[] Beats => _beats;
}
