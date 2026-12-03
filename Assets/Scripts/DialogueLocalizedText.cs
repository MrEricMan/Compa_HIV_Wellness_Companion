using UnityEngine;

[RequireComponent(typeof(TMPro.TMP_Text))]
public class DialogueLocalizedText : MonoBehaviour
{
    [TextArea(2, 4)] [SerializeField] private string _englishText;
    [TextArea(2, 4)] [SerializeField] private string _spanishText;
    private TMPro.TMP_Text _text;

    private void Awake()
    {
        _text = GetComponent<TMPro.TMP_Text>();
        if (string.IsNullOrEmpty(_englishText)) _englishText = _text.text;
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (_text == null) _text = GetComponent<TMPro.TMP_Text>();
        _text.text = DialogueLanguage.Select(_englishText, _spanishText);
    }
}
