using UnityEngine;

public static class DialogueLanguage
{
    public static bool InSpanish { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        InSpanish = false;
    }

    public static string Select(string english, string spanish)
    {
        return InSpanish && !string.IsNullOrWhiteSpace(spanish) ? spanish : english;
    }

    // English determines the conversation length; missing Spanish entries fall back individually.
    public static string[] SelectLines(string[] english, string[] spanish)
    {
        if (english == null) return null;
        var selected = new string[english.Length];
        for (int i = 0; i < english.Length; i++)
            selected[i] = Select(english[i], spanish != null && i < spanish.Length ? spanish[i] : null);
        return selected;
    }
}
