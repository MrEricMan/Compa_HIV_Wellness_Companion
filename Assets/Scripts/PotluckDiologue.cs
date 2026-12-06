using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;

public class PotluckDiologue : MonoBehaviour
{
    [Serializable]
    public class Line
    {
        public string speaker;          // English name, also used to pick the colors
        public string speakerSpanish;
        [TextArea(2, 4)] public string text;
        [TextArea(2, 4)] public string textSpanish;
    }

    [Serializable]
    public class SpeakerStyle
    {
        public string speaker;          // must match the Speaker name in the lines
        public Color bubbleColor = Color.white;
        public Color textColor = Color.black;
    }

    [Header("UI")]
    [SerializeField] Image bubbleImage;     // the dialogue box image (use a WHITE sprite)
    [SerializeField] TMP_Text speakerText;
    [SerializeField] TMP_Text bodyText;

    [Header("Dialogue")]
    [SerializeField] Line[] lines;
    [SerializeField] SpeakerStyle[] styles;
    [SerializeField] SpeakerStyle defaultStyle;   // used if a speaker has no style

    [Header("Timing")]
    [SerializeField] float charsPerSecond = 40f;
    [SerializeField] float startDelay = 1f;         // pause before the first line
    [SerializeField] float holdAfterLine = 1.2f;    // pause after a line finishes typing
    [SerializeField] float extraHoldPerChar = 0.015f; // longer lines stay a bit longer
    [SerializeField] float endDelay = 1.5f;         // pause after the last line

    [Header("When it ends")]
    [SerializeField] bool loadSceneAtEnd = true;
    [SerializeField] string nextScene = "PotluckEndScene";
    public UnityEvent onFinished;                   // optional extra actions

    bool tapped;

    void OnEnable()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        speakerText.text = "";
        bodyText.text = "";
        yield return new WaitForSeconds(startDelay);

        foreach (Line line in lines)
        {
            ApplyStyle(line.speaker);

            string who = DialogueLanguage.Select(line.speaker, line.speakerSpanish);
            string say = DialogueLanguage.Select(line.text, line.textSpanish);
            speakerText.text = who.ToUpper();

            yield return Type(say);

            float hold = holdAfterLine + say.Length * extraHoldPerChar;
            float t = 0f;
            tapped = false;
            while (t < hold && !tapped)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        yield return new WaitForSeconds(endDelay);
        onFinished.Invoke();
        if (loadSceneAtEnd) SceneManager.LoadScene(nextScene);
    }

    IEnumerator Type(string full)
    {
        bodyText.text = full;
        bodyText.maxVisibleCharacters = 0;
        tapped = false;

        for (int i = 0; i <= full.Length; i++)
        {
            if (tapped) break;                 // a tap shows the whole line instantly
            bodyText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(1f / charsPerSecond);
        }
        bodyText.maxVisibleCharacters = int.MaxValue;
    }

    void ApplyStyle(string speaker)
    {
        SpeakerStyle s = defaultStyle;
        foreach (SpeakerStyle st in styles)
        {
            if (string.Equals(st.speaker.Trim(), speaker.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                s = st;
                break;
            }
        }
        bubbleImage.color = s.bubbleColor;
        bodyText.color = s.textColor;
        speakerText.color = s.textColor;
    }

    // Optional: hook to a full-screen invisible button or a Skip button.
    // First tap finishes the typing, the next one moves on.
    public void OnTap() { tapped = true; }
}
