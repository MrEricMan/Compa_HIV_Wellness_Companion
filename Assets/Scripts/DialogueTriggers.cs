using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DialogueTriggers : MonoBehaviour
{
    [Serializable]
    public class DayDialogue
    {
        [Min(1)] public int day = 2;
        [TextArea] public string[] lines = { "insert placeholder dialogue" };
        [Tooltip("Spanish translations at the same indices as Lines. Empty entries use English.")]
        [TextArea] public string[] spanishLines = Array.Empty<string>();
    }

    // Preserve the existing scene references and button callbacks.
    public TMPro.TMP_Text textReferenced;
    public GameObject dialogueCanvas;

    [Header("Shared Conversation")]
    [Tooltip("All buttons for one NPC use the same conversation source. Leave empty on the source itself.")]
    [SerializeField] private DialogueTriggers _conversationSource;
    [SerializeField] private string _minigameId = GameProgressManager.BubblePopTrainId;
    [SerializeField] private string _minigameScene = "BubblePopMinigameScene";

    [Header("Dialogue")]
    [Tooltip("Use only the Inspector day/lines entries. Never offer a minigame, auto-open a follow-up, or advance the day.")]
    [SerializeField] private bool _dialogueOnly;
    [TextArea]
    [SerializeField] private string _minigameInvitation = "I am having some trouble understanding the train of life analogy. Think you can help me out?";
    [SerializeField] private string[] _postWinDialogue = { "insert placeholder dialogue" };
    [SerializeField] private DayDialogue[] _dayDialogues = { new DayDialogue() };

    [Header("Spanish Dialogue")]
    [Tooltip("English introduction is taken from Text Referenced, as before.")]
    [TextArea] [SerializeField] private string _introductoryDialogueSpanish;
    [SerializeField] private string _repeatGreeting = "How is it going?";
    [SerializeField] private string _repeatGreetingSpanish;
    [TextArea] [SerializeField] private string _minigameInvitationSpanish;
    [Tooltip("Spanish translations at the same indices as Post Win Dialogue. Empty entries use English.")]
    [TextArea] [SerializeField] private string[] _postWinDialogueSpanish = Array.Empty<string>();

    [Header("Next Day")]
    [Tooltip("Scene to visit after the final post-win dialogue line. Change this when the day-start location changes.")]
    [SerializeField] private string _nextDayScene = "APTCenterScene";

    private enum ConversationType { Introduction, PostWin, Daily }
    private ConversationType _conversationType;
    private string _introductoryDialogue;
    private string[] _activeLines;
    private int _lineIndex;
    private bool _firstOpen = true;
    private GameProgressManager _progress;

    [Serializable]
    public class Step
    {
        public bool isPlayer;
        public string speakerEnglish = "Kai";
        public string speakerSpanish;
        [TextArea(2, 5)] public string english;
        [TextArea(2, 5)] public string spanish;
        [Tooltip("Use the next step's text as this button's reply, so the same line is only authored once.")]
        public bool nextStepIsReply;
        [TextArea(1, 3)] public string actionEnglish;
        [TextArea(1, 3)] public string actionSpanish;
    }

    [Serializable]
    public class DailySequence
    {
        [Min(1)] public int day = 2;
        public Step[] steps = Array.Empty<Step>();
    }

    [Header("Paired English / Spanish Dialogue")]
    [Tooltip("Enable to author complete conversations below. Legacy fields are retained but not used in this mode.")]
    [SerializeField] private bool _useStructuredDialogue;
    [SerializeField] private Step[] _openingSteps = Array.Empty<Step>();
    [SerializeField] private Step[] _postWinSteps = Array.Empty<Step>();
    [SerializeField] private DailySequence[] _dailySequences = Array.Empty<DailySequence>();
    [SerializeField] private TMPro.TMP_Text _speakerText;
    [SerializeField] private TMPro.TMP_Text _actionText;
    [Header("Resident Schedule")]
    [SerializeField] private ResidentDefinition _resident;
    [SerializeField] private Step[] _revisitSteps = Array.Empty<Step>();
    [Tooltip("Jamii's reward finishes inside his existing activity rather than this room.")]
    [SerializeField] private bool _finishInActivity;
    private int OpeningDay => _resident != null ? _resident.ActivityDay : 1;

    private Step[] _activeSteps;
    private bool _showRepeatGreeting;

    private bool IsSource => _conversationSource == null || _conversationSource == this;
    private DialogueTriggers Source => IsSource ? this : _conversationSource;

    private void Awake()
    {
        if (!IsSource) return;
        _progress = GameProgressManager.Instance;
        if (textReferenced != null) _introductoryDialogue = textReferenced.text;
    }

    private void OnEnable()
    {
        if (!IsSource) return;
        _progress = GameProgressManager.Instance;
        if (_progress != null) _progress.DayChanged += OnDayChanged;
    }

    private void Start()
    {
        if (!IsSource) return;
        if (textReferenced == null || dialogueCanvas == null)
        {
            Debug.LogError("NPC conversation requires its dialogue text and panel references.", this);
            return;
        }
        if (_progress == null)
        {
            Debug.LogError("NPC conversation requires the session GameProgressManager.", this);
            dialogueCanvas.SetActive(false);
            return;
        }
        if (!_dialogueOnly && _progress.HasPendingFollowUp(_minigameId)) OpenConversation();
        else dialogueCanvas.SetActive(false);
    }

    private void OnDisable()
    {
        if (IsSource && _progress != null) _progress.DayChanged -= OnDayChanged;
    }

    /// <summary>True while this NPC's conversation panel is showing (switches the sprite animation to talking).</summary>
    public bool IsConversationOpen
    {
        get { var s = Source; return s != null && s.dialogueCanvas != null && s.dialogueCanvas.activeInHierarchy; }
    }

    public void ExitButton()
    {
        Source.CloseConversation();
    }

    public void ContinueButton()
    {
        Source.AdvanceConversation();
    }

    public void PlayerClick()
    {
        var source = Source;
        if (source.textReferenced == null || source.dialogueCanvas == null || source._progress == null)
        {
            Debug.LogError("NPC conversation is missing its text, panel, or session progress reference.", source);
            return;
        }
        if (source.dialogueCanvas.activeSelf) source.CloseConversation();
        else source.OpenConversation();
    }

    private void OpenConversation()
    {
        _lineIndex = 0;
        _activeSteps = null;
        _showRepeatGreeting = false;
        if (_finishInActivity && _progress.HasPendingFollowUp(_minigameId))
        {
            if (CanLoadScene(_minigameScene)) SceneManager.LoadScene(_minigameScene);
            return;
        }
        if (_useStructuredDialogue)
        {
            Step[] steps = null;
            if (!_dialogueOnly && _progress.HasPendingFollowUp(_minigameId))
            {
                _conversationType = ConversationType.PostWin;
                steps = _postWinSteps;
            }
            else if (!_dialogueOnly && _progress.CurrentDay == OpeningDay && !_progress.HasWonMinigame(_minigameId))
            {
                _conversationType = ConversationType.Introduction;
                steps = _openingSteps;
                _showRepeatGreeting = !_firstOpen;
            }
            else
            {
                _conversationType = ConversationType.Daily;
                if (_resident != null && _progress.HasCompleted(_resident.Id)) steps = _revisitSteps;
                else foreach (var daily in _dailySequences ?? Array.Empty<DailySequence>())
                    if (daily != null && daily.day == _progress.CurrentDay) { steps = daily.steps; break; }
            }
            var valid = new System.Collections.Generic.List<Step>();
            foreach (var step in steps ?? Array.Empty<Step>()) if (step != null) valid.Add(step);
            if (valid.Count == 0)
            {
                Debug.LogWarning("No dialogue steps configured for this conversation and day.", this);
                CloseConversation();
                return;
            }
            _activeSteps = valid.ToArray();
            _activeLines = null;
            if (_conversationType == ConversationType.Introduction) _firstOpen = false;
            dialogueCanvas.SetActive(true);
            RenderStep();
            return;
        }
        if (!_dialogueOnly && _progress.HasPendingFollowUp(_minigameId))
        {
            _conversationType = ConversationType.PostWin;
            _activeLines = DialogueLanguage.SelectLines(_postWinDialogue, _postWinDialogueSpanish);
        }
        else if (!_dialogueOnly && _progress.CurrentDay == OpeningDay && !_progress.HasWonMinigame(_minigameId))
        {
            _conversationType = ConversationType.Introduction;
            _activeLines = new[]
            {
                _firstOpen ? DialogueLanguage.Select(_introductoryDialogue, _introductoryDialogueSpanish)
                    : DialogueLanguage.Select(_repeatGreeting, _repeatGreetingSpanish),
                DialogueLanguage.Select(_minigameInvitation, _minigameInvitationSpanish)
            };
            _firstOpen = false;
        }
        else
        {
            _conversationType = ConversationType.Daily;
            _activeLines = null;
            foreach (var dialogue in _dayDialogues ?? Array.Empty<DayDialogue>())
            {
                if (dialogue != null && dialogue.day == _progress.CurrentDay)
                {
                    _activeLines = DialogueLanguage.SelectLines(dialogue.lines, dialogue.spanishLines);
                    break;
                }
            }
        }
        if (_activeLines == null || _activeLines.Length == 0)
            _activeLines = new[] { "insert placeholder dialogue" };
        textReferenced.text = _activeLines[0];
        dialogueCanvas.SetActive(true);
        RenderLegacyAction();
    }

    private void RenderLegacyAction()
    {
        if (_actionText == null) return;
        bool close = _conversationType == ConversationType.Daily && _lineIndex == _activeLines.Length - 1;
        _actionText.text = close ? DialogueLanguage.Select("Close", "Cerrar") : DialogueLanguage.Select("Next", "Siguiente");
    }

    private void RenderStep()
    {
        var step = _activeSteps[_lineIndex];
        // Player steps advance the reply button, not the NPC speech bubble.
        var bubbleStep = step;
        if (step.isPlayer)
        {
            bubbleStep = null;
            for (int i = _lineIndex - 1; i >= 0; i--)
                if (!_activeSteps[i].isPlayer) { bubbleStep = _activeSteps[i]; break; }
        }
        if (bubbleStep != null)
        {
            textReferenced.text = _showRepeatGreeting && _lineIndex == 0
                ? DialogueLanguage.Select(_repeatGreeting, _repeatGreetingSpanish)
                : DialogueLanguage.Select(bubbleStep.english, bubbleStep.spanish);
            if (_speakerText != null)
                _speakerText.text = DialogueLanguage.Select(bubbleStep.speakerEnglish, bubbleStep.speakerSpanish);
        }
        if (_actionText == null) return;
        bool last = _lineIndex == _activeSteps.Length - 1;
        string english = last ? (_conversationType == ConversationType.Introduction ? "Start"
            : _conversationType == ConversationType.PostWin ? "Return to lobby" : "Close") : "Next";
        string spanish = last ? (_conversationType == ConversationType.Introduction ? "Empezar"
            : _conversationType == ConversationType.PostWin ? "Volver al vestíbulo" : "Cerrar") : "Siguiente";
        if (step.nextStepIsReply && !last)
        {
            var next = _activeSteps[_lineIndex + 1];
            _actionText.text = DialogueLanguage.Select(next.english, next.spanish);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(step.actionEnglish)) english = step.actionEnglish;
            if (!string.IsNullOrWhiteSpace(step.actionEnglish)) spanish = step.actionSpanish;
            _actionText.text = DialogueLanguage.Select(english, spanish);
        }
    }

    private void AdvanceConversation()
    {
        if (!dialogueCanvas.activeSelf || (_activeLines == null && _activeSteps == null)) return;
        int length = _activeSteps != null ? _activeSteps.Length : _activeLines.Length;
        if (_lineIndex + 1 < length)
        {
            _lineIndex++;
            if (_activeSteps != null) RenderStep();
            else
            {
                textReferenced.text = _activeLines[_lineIndex];
                RenderLegacyAction();
            }
            return;
        }
        if (_conversationType == ConversationType.Introduction)
        {
            if (!CanLoadScene(_minigameScene)) return;
            CloseConversation();
            SceneManager.LoadScene(_minigameScene);
        }
        else if (_conversationType == ConversationType.PostWin)
        {
            // Keep the follow-up pending if the destination is not available.
            if (!CanLoadScene(_nextDayScene)) return;
            CloseConversation();
            if (_progress.FinishFollowUp(_minigameId)) SceneManager.LoadScene(_nextDayScene);
        }
        else CloseConversation();
    }

    private bool CanLoadScene(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName)) return true;
        Debug.LogError("Conversation destination is not available in the build: " + sceneName, this);
        return false;
    }

    private void CloseConversation()
    {
        if (dialogueCanvas != null) dialogueCanvas.SetActive(false);
        _activeLines = null;
        _activeSteps = null;
    }

    private void OnDayChanged(int day)
    {
        // Any NPC using this component reads the shared day on its next conversation.
        CloseConversation();
    }
}
