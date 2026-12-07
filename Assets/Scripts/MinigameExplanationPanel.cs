using UnityEngine;
using UnityEngine.SceneManagement;

public class MinigameExplanationPanel : MonoBehaviour
{
    [SerializeField] private ResidentDefinition _resident;
    [SerializeField] private MinigameExplanations _data;
    [SerializeField] private TMPro.TMP_Text _title;
    [SerializeField] private TMPro.TMP_Text _body;
    [SerializeField] private UnityEngine.UI.Button _continueButton;
    [SerializeField] private UnityEngine.UI.Button _sourceButton;
    [SerializeField] private bool _manageContinue = true;
    private MinigameExplanations.Entry _entry;
    private void Awake()
    {
        if (_sourceButton != null) _sourceButton.onClick.AddListener(OpenSource);
        if (_manageContinue && _continueButton != null) _continueButton.onClick.AddListener(Continue);
    }
    private void OnEnable()
    {
        if (_resident == null || _data == null) return;
        bool won = GameProgressManager.Instance != null && GameProgressManager.Instance.HasWonMinigame(_resident.Id);
        if (_sourceButton != null) _sourceButton.gameObject.SetActive(won);
        if (!won) return; // Preserve the train's existing loss/retry presentation.
        _entry = _data.Get(_resident.Id);
        if (_entry == null) return;
        if (_title != null) _title.text = DialogueLanguage.Select(_entry.titleEnglish, _entry.titleSpanish);
        if (_body != null) _body.text = DialogueLanguage.Select(_entry.english, _entry.spanish);
        if (_continueButton != null)
        {
            var label = _continueButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null) label.text = DialogueLanguage.Select("Continue", "Continuar");
        }
        if (_sourceButton != null)
        {
            var label = _sourceButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null) label.text = DialogueLanguage.Select("Read source", "Ver fuente");
        }
    }
    public void Show() => gameObject.SetActive(true);
    public void Continue()
    {
        if (_resident == null || GameProgressManager.Instance == null || !GameProgressManager.Instance.HasWonMinigame(_resident.Id)) return;
        if (Application.CanStreamedLevelBeLoaded(_resident.RoomScene)) SceneManager.LoadScene(_resident.RoomScene);
    }
    public void OpenSource()
    {
        if (_entry != null && !string.IsNullOrEmpty(_entry.sourceUrl)) Application.OpenURL(_entry.sourceUrl);
    }
}
