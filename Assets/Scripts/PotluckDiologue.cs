using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class PotluckDiologue : MonoBehaviour
{
    [Serializable]
    public class Line
    {
        public string speaker;
        public string speakerSpanish;
        [TextArea(2, 4)] public string text;
        [TextArea(2, 4)] public string textSpanish;
    }

    [Serializable]
    public class SpeakerStyle
    {
        public string speaker;
        public Color bubbleColor = Color.white;
        public Color textColor = Color.black;
    }

    [Header("UI")]
    [SerializeField] Image bubbleImage;
    [SerializeField] TMP_Text speakerText;
    [SerializeField] TMP_Text bodyText;

    [Header("Dialogue")]
    [SerializeField] Line[] lines;
    [SerializeField] SpeakerStyle[] styles;
    [SerializeField] SpeakerStyle defaultStyle;

    [Header("Timing")]
    [SerializeField] float charsPerSecond = 40f;
    [SerializeField] float startDelay = 1f;
    [SerializeField] float holdAfterLine = 1.2f;
    [SerializeField] float extraHoldPerChar = 0.015f;
    [SerializeField] float endDelay = 2f;

    [Header("When it ends")]
    [SerializeField] bool hideBubbleAtEnd = false;
    public UnityEvent onFinished;   // optional: show a button, panel, etc.

    [Header("Ending screens")]
    [SerializeField] GameObject endingScreenOne;
    [SerializeField] GameObject endingScreenTwo;

    void OnEnable()
    {
        if (endingScreenOne != null) endingScreenOne.SetActive(false);
        if (endingScreenTwo != null) endingScreenTwo.SetActive(false);
        StartCoroutine(Run());
    }

    public void ShowEndingScreenTwo()
    {
        if (endingScreenOne != null) endingScreenOne.SetActive(false);
        if (endingScreenTwo != null) endingScreenTwo.SetActive(true);
    }

    IEnumerator Run()
    {
        Debug.Log("PotluckDiologue started, lines: " + lines.Length);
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
            yield return new WaitForSeconds(holdAfterLine + say.Length * extraHoldPerChar);
        }

        yield return new WaitForSeconds(endDelay);
        if (hideBubbleAtEnd) bubbleImage.gameObject.SetActive(false);
        if (endingScreenOne != null) endingScreenOne.SetActive(true);
        onFinished.Invoke();
    }

    IEnumerator Type(string full)
    {
        bodyText.text = full;
        bodyText.maxVisibleCharacters = 0;
        for (int i = 0; i <= full.Length; i++)
        {
            bodyText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(1f / charsPerSecond);
        }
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
}