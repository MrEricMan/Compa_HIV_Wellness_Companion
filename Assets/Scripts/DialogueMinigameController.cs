using System.Collections;
using UnityEngine;

public class DialogueMinigameController : MonoBehaviour
{
    [SerializeField] private ResidentDefinition _resident;
    [SerializeField] private DialogueMinigameData _data;
    [SerializeField] private GameObject _dialoguePanel;
    [SerializeField] private TMPro.TMP_Text _speaker;
    [SerializeField] private TMPro.TMP_Text _body;
    [SerializeField] private UnityEngine.UI.Button _advance;
    [SerializeField] private TMPro.TMP_Text _advanceText;
    [SerializeField] private GameObject _choicePanel;
    [SerializeField] private UnityEngine.UI.Button[] _choices;
    [SerializeField] private GameObject _npcVisual;
    [SerializeField] private GameObject _compaVisual;
    [SerializeField] private GameObject _npcRoom;
    [SerializeField] private GameObject _compaRoom;
    [SerializeField] private MinigameExplanationPanel _explanation;
    [SerializeField] private float _charsPerSecond = 45f;
    private int _index;
    private Coroutine _typing;
    private bool _finished;
    public int CurrentIndex => _index;
    public bool AwaitingChoice => !_finished && _data.Beats[_index].choices.Length > 0;

    private void Awake()
    {
        _advance.onClick.AddListener(OnTap);
        for (int i = 0; i < _choices.Length; i++)
        {
            int choice = i;
            _choices[i].onClick.AddListener(() => Choose(choice));
        }
    }
    private void Start()
    {
        if (_resident == null || _data == null || _data.Beats.Length == 0)
        { Debug.LogError("Dialogue activity requires resident and conversation data.", this); return; }
        if (GameProgressManager.Instance == null || !GameProgressManager.Instance.CanPlay(_resident.Id)) return;
        _dialoguePanel.SetActive(true);
        Render();
    }
    private void Render()
    {
        FinishTyping();
        var beat = _data.Beats[_index];
        if (_npcVisual != null) _npcVisual.SetActive(!beat.atCompa);
        if (_compaVisual != null) _compaVisual.SetActive(beat.atCompa);
        if (_npcRoom != null) _npcRoom.SetActive(!beat.atCompa);
        if (_compaRoom != null) _compaRoom.SetActive(beat.atCompa);
        _speaker.text = beat.atCompa ? "Compa" : (_resident.Id == GameProgressManager.AdelinaId ? "Abue Lili" : _resident.DisplayName);
        var bubble = _body.transform.parent.gameObject;
        DialogueMinigameData.Beat npc = beat.isPlayer ? null : beat;
        if (beat.isPlayer)
            for (int i = _index - 1; i >= 0; i--) if (!_data.Beats[i].isPlayer && _data.Beats[i].atCompa == beat.atCompa) { npc = _data.Beats[i]; break; }
        bubble.SetActive(npc != null);
        if (npc != null)
        {
            _body.text = DialogueLanguage.Select(npc.english, npc.spanish);
            if (!beat.isPlayer) _typing = StartCoroutine(Type());
            else _body.maxVisibleCharacters = int.MaxValue;
        }
        bool choices = beat.choices != null && beat.choices.Length > 0;
        _choicePanel.SetActive(choices);
        _advance.gameObject.SetActive(!choices);
        if (choices)
        {
            for (int i = 0; i < _choices.Length; i++)
            {
                _choices[i].gameObject.SetActive(i < beat.choices.Length);
                if (i < beat.choices.Length) _choices[i].GetComponentInChildren<TMPro.TMP_Text>(true).text = DialogueLanguage.Select(beat.choices[i].english, beat.choices[i].spanish);
            }
        }
        else if (beat.isPlayer) _advanceText.text = DialogueLanguage.Select(beat.english, beat.spanish);
        else if (!string.IsNullOrEmpty(beat.actionEnglish)) _advanceText.text = DialogueLanguage.Select(beat.actionEnglish, beat.actionSpanish);
        else if (_index + 1 < _data.Beats.Length && _data.Beats[_index + 1].isPlayer)
        {
            var next = _data.Beats[_index + 1];
            _advanceText.text = DialogueLanguage.Select(next.english, next.spanish);
        }
        else _advanceText.text = DialogueLanguage.Select(_index == _data.Beats.Length - 1 ? "Continue" : "Next", _index == _data.Beats.Length - 1 ? "Continuar" : "Siguiente");
    }
    private IEnumerator Type()
    {
        _body.maxVisibleCharacters = 0;
        _body.ForceMeshUpdate();
        int count = _body.textInfo.characterCount;
        while (_body.maxVisibleCharacters < count)
        { _body.maxVisibleCharacters++; yield return new WaitForSeconds(1f / _charsPerSecond); }
        _typing = null;
    }
    public void FinishTyping()
    {
        if (_typing != null) StopCoroutine(_typing);
        _typing = null;
        if (_body != null) _body.maxVisibleCharacters = int.MaxValue;
    }
    public void OnTap()
    {
        if (_finished || AwaitingChoice || Time.timeScale == 0f) return;
        if (_typing != null) { FinishTyping(); return; }
        var beat = _data.Beats[_index];
        int advance = 1;
        if (!beat.isPlayer && string.IsNullOrEmpty(beat.actionEnglish) && _index + 1 < _data.Beats.Length && _data.Beats[_index + 1].isPlayer) advance = 2;
        _index += advance;
        if (_index >= _data.Beats.Length) Complete(); else Render();
    }
    public void Choose(int choice)
    {
        if (_finished || !AwaitingChoice || choice < 0 || choice >= _data.Beats[_index].choices.Length || Time.timeScale == 0f) return;
        FinishTyping();
        _index++;
        if (_index >= _data.Beats.Length) Complete(); else Render();
    }
    private void Complete()
    {
        _finished = true;
        FinishTyping();
        _dialoguePanel.SetActive(false);
        _choicePanel.SetActive(false);
        if (GameProgressManager.Instance.RecordWin(_resident.Id)) _explanation.Show();
    }
}
