using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

/// <summary>
/// THE CONVERSATION LOOP.
///
/// AvatarKit 2 gives the person TWO WAYS TO CHAT, picked on a start screen:
///
///   TALK   you speak, she speaks back. For a quiet place.
///            Talk Engine = Three Calls:  hold SPACE (or the button) -> record
///                -> ears (speech-to-text) -> brain (chat) -> voice
///                (text-to-speech) -> AudioSource -> AvatarLipSync
///            Talk Engine = Live:  one open line, speech in and speech out,
///                much faster, and you can talk over her (see AvatarLive)
///
///   TEXT   you type, she answers in a speech bubble. For a busy place.
///            No microphone and no sound. Only the brain call is used.
///
/// WHERE THE MEMORY LIVES -- there are two, and the difference is the lesson:
///   SHORT-TERM: the _history list below. In RAM, on this machine. It
///     disappears when you press Stop. The feeling of a continuous
///     conversation is created by re-sending the whole transcript on every
///     single request.
///   LONG-TERM: the AvatarMemory component (if present) -- plain text files
///     that survive Stop, get distilled in the background, and ride the
///     system prompt on every call.
///
/// The UI is IMGUI (OnGUI) on purpose: no Canvas, no EventSystem, no font
/// asset, no TextMeshPro import step. Every colour, size and word of it is a
/// box under "LOOK AND WORDS" in the Inspector -- no code needed to restyle.
/// </summary>
public class AvatarBrain : MonoBehaviour
{
    public enum State { Idle, Recording, Thinking, Speaking, Error }
    public enum ChatMode { Ask, Talk, Text }
    public enum TalkEngine { ThreeCalls, Live }

    [Header("YOUR CHARACTER -- drag your Persona asset here")]
    public CharacterPersona persona;

    [Header("Wiring (leave empty to auto-find)")]
    public AudioSource voice;
    public AvatarLipSync lipSync;
    public AvatarBody body;
    public AvatarMemory memory;   // optional -- remove/disable for an anonymous companion
    [Tooltip("Optional. Pick OpenAI or ElevenLabs here. Empty = the voice on the Persona.")]
    public AvatarVoice avatarVoice;
    [Tooltip("Optional. Needed only when Talk Engine is Live.")]
    public AvatarLive live;
    [Tooltip("Optional. The bubble by her head. Text mode puts her reply in it.")]
    public AvatarSpeechBubble bubble;
    [Tooltip("Optional. Things she can ask the game to do, and things the game knows. See AvatarActions.")]
    public AvatarActions actions;

    [Header("HOW PEOPLE CHAT")]
    [Tooltip("WHAT THE PERSON SEES FIRST.\n\n" +
             "ASK -- a start screen with two cards, TALK and TEXT. Good for: an app other people use, " +
             "because they pick what fits the place they are in.\n\n" +
             "TALK -- no start screen; she listens and speaks. Good for: a quiet place, a kiosk, a headset.\n\n" +
             "TEXT -- no start screen; the person types and reads her reply in a speech bubble. No microphone, " +
             "no sound. Good for: a busy or loud place, and people who can not talk out loud.")]
    public ChatMode startMode = ChatMode.Ask;
    [Tooltip("Show the small button that changes between Talk and Text while the app runs.")]

    public TalkEngine talkEngine = TalkEngine.ThreeCalls;
    [Tooltip("Text mode: ALSO say the reply out loud. Off = silent, for a busy place.")]
    public bool textModeSpeaksAloud = true;
    [Tooltip("Text mode: look things up in the knowledge notes before she answers.")]
    public bool textModeUsesKnowledge = true;

    [Header("Microphone")]
    [Tooltip("Which mic, if you have several. 0 = system default order.")]
    public int microphoneIndex = 0;
    public int recordSeconds = 15;
    public int sampleRate = 16000;

    [Header("Behaviour")]
    public bool greetOnStart = true;
    [Tooltip("Show which knowledge chunks answered the last question. 'It " +
             "runs' and 'it works' are different claims -- this panel tells " +
             "them apart.")]

    /// <summary>The line she is saying (or just said). AvatarSpeechBubble reads this.</summary>
    public string LastReply { get { return _lastReply; } }
    public State CurrentState { get { return _state; } }
    public bool IsSpeaking { get { return _state == State.Speaking; } }
    public bool TextMode { get { return _mode == ChatMode.Text; } }
    /// <summary>True when the live line is the talk engine right now.</summary>
    public bool LiveActive
    {
        get
        {
            return _mode == ChatMode.Talk && talkEngine == TalkEngine.Live &&
                   live != null && live.enabled && AvatarLive.Supported;
        }
    }
    /// <summary>In live talk and Text mode the brain tells the bubble what to show.</summary>
    public bool DrivesBubble { get { return LiveActive || (TextMode && !textModeSpeaksAloud); } }
    /// <summary>Silent Text mode: the bubble stays up until the next reply.</summary>
    public bool KeepBubbleUp { get { return TextMode && !textModeSpeaksAloud; } }

    /// <summary>A web (browser) build. The browser has its own microphone rules.</summary>
    public static bool OnWeb
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    State _state = State.Idle;
    ChatMode _mode = ChatMode.Ask;
    bool _booted, _micMissing;
    string _status = "", _lastUser = "", _lastReply = "", _mic;
    AudioClip _recording;
    float _recordStart;
    readonly List<AvatarVoiceAPI.Msg> _history = new List<AvatarVoiceAPI.Msg>();
    readonly AvatarKnowledge _knowledge = new AvatarKnowledge();
    KnowledgeChunk[] _retrieved;
    bool _buttonHeld;

    // live talk
    bool _liveThinking, _liveLastedLongEnough, _liveHeldLast;
    string _livePendingUser, _liveMemorySent;

    // typed words
    string _typed = "";
    bool _typing;
    TouchScreenKeyboard _phoneKeys;
#if ENABLE_INPUT_SYSTEM
    UnityEngine.InputSystem.Keyboard _keysHooked;
#endif

    [Header("Custom Canvas UI")]
    [SerializeField] private GameObject listeningStatus;
    [SerializeField] private GameObject thinkingStatus;
    [SerializeField] private GameObject speakingStatus;

    [SerializeField] private TMP_InputField textInputField;
    [SerializeField] private GameObject holdToTalkButton;
    [SerializeField] private UnityEngine.UI.Button sendButton;
    
    [Header("NPC Response UI")]
    [SerializeField] private GameObject npcSpeechPanel;
    [SerializeField] private TMP_Text npcResponseText;

    private const string phoneKeyboardPlaceholder = "type here...";
    private bool canvasButtonHeld;
    private bool settingInputFromCode;
    public bool showReplyBox = true;
    TalkEngine _activeTalkEngine = TalkEngine.ThreeCalls;
    
    

    // ================================================================= start

    IEnumerator Start()
    {
        // Without this, the Editor throttles Play mode whenever its window
        // loses focus: coroutines stall, web requests never finish, and your
        // character silently never answers -- with nothing logged. This one
        // line saves a genuinely baffling hour.
        Application.runInBackground = true;

        if (voice == null) voice = GetComponent<AudioSource>();
        if (lipSync == null) lipSync = GetComponent<AvatarLipSync>();
        if (body == null) body = GetComponent<AvatarBody>();
        if (memory == null) memory = GetComponent<AvatarMemory>();
        if (avatarVoice == null) avatarVoice = GetComponent<AvatarVoice>();
        if (live == null) live = GetComponent<AvatarLive>();
        if (bubble == null) bubble = GetComponent<AvatarSpeechBubble>();
        if (actions == null) actions = GetComponent<AvatarActions>();
        if (ActionsOn) actions.FactsChanged += OnFactsChanged;

        if (persona == null)
        {
            Fail("No Persona assigned. Create one: right-click in Project -> " +
                 "Create -> AI Avatar -> Character Persona, then drag it onto this component.");
            yield break;
        }
        string problem = AvatarConnection.Problem();
        if (problem != null) { Fail(problem); yield break; }
        if (VoiceOn && avatarVoice.Problem() != null) { Fail(avatarVoice.Problem()); yield break; }

        // THE MICROPHONE MUST BE ASKED FOR. A phone and a browser both block
        // it until the app asks and the person says yes. AvatarKit 1 never
        // asked, so builds had no microphone.
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            _status = "waiting for microphone permission...";
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            float until = Time.realtimeSinceStartup + 20f;
            while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone) &&
                   Time.realtimeSinceStartup < until)
                yield return null;
        }
#elif (UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
        if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
        {
            _status = "waiting for microphone permission...";
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
        }
        float listUntil = Time.realtimeSinceStartup + 5f;   // the list fills a moment after "yes"
        while (Microphone.devices.Length == 0 && Time.realtimeSinceStartup < listUntil) yield return null;
#endif
        _status = "";

        // No microphone is not the end: Text mode needs none.
        _micMissing = Microphone.devices.Length == 0;
        if (!_micMissing)
        {
            int idx = Mathf.Clamp(microphoneIndex, 0, Microphone.devices.Length - 1);
            _mic = Microphone.devices[idx];
            Debug.Log("[AvatarKit] Using microphone: " + _mic +
                      "  (" + Microphone.devices.Length + " available)");
        }
        else Debug.LogWarning("[AvatarKit] No microphone found. Talk mode is off; Text mode still works.");

        if (_knowledge.TryLoad())
            Debug.Log("[AvatarKit] Knowledge index loaded: " + _knowledge.ChunkCount +
                      " chunks. (" + (persona.useKnowledge ? "useKnowledge is ON" :
                      "useKnowledge is OFF on the Persona") + ")");

        // Nothing starts until a mode is chosen: by the person, or here.
        var first = startMode;
        if (first == ChatMode.Ask && UnityEngine.XR.XRSettings.isDeviceActive) first = ChatMode.Talk;  // no flat screen to tap in a headset
        if (first == ChatMode.Talk && _micMissing) first = ChatMode.Text;
        if (first != ChatMode.Ask) ChooseMode(first);

        if (npcSpeechPanel != null) {npcSpeechPanel.SetActive(false);}

        // Detect when the player starts typing
        if (textInputField != null)
        {
            textInputField.onValueChanged.RemoveListener(OnTextFieldChanged);
            textInputField.onValueChanged.AddListener(OnTextFieldChanged);
        }
    }

    bool MemoryOn { get { return memory != null && memory.isActiveAndEnabled; } }
    bool VoiceOn { get { return avatarVoice != null && avatarVoice.enabled; } }
    bool ActionsOn { get { return actions != null && actions.isActiveAndEnabled; } }
    string Facts { get { return ActionsOn ? actions.FactsBlock : ""; } }

    /// <summary>The game changed a fact. An open live line is told at once;
    /// the other ways read the list fresh on every turn anyway.</summary>
    void OnFactsChanged()
    {
        if (LiveActive && live != null && live.Connected && Facts.Length > 0)
            live.SendContext(Facts);
    }

    // ============================================================ Talk / Text

    /// <summary>Change how we chat. Stops whatever the old mode had running
    /// (the live line, the microphone, a half-made answer), then starts the
    /// new one. The conversation so far and her memory are kept.</summary>
    public void ChooseMode(ChatMode m)
    {
        if (m == ChatMode.Ask || _state == State.Error) return;
        if (_booted && m == _mode && (m != ChatMode.Talk || _activeTalkEngine == talkEngine)) {return;}

        if (m == ChatMode.Talk && _micMissing)
        {
            _status = "No microphone found, so Talk mode is off";
            return;
        }

        StopAllCoroutines();
        if (live != null && live.Connected) live.Disconnect();
        if (_recording != null) { Microphone.End(_mic); _recording = null; }
        if (voice != null) voice.Stop();

        _typed = ""; _typing = false; _buttonHeld = false;
        _state = State.Idle; _status = "";
        _mode = m;
        _activeTalkEngine = talkEngine;

        Debug.Log("[AvatarKit] mode: " + (m == ChatMode.Text ? "TEXT (type and read)" :
                  LiveActive ? "TALK, live line" : "TALK, three calls"));
        if (m == ChatMode.Talk && talkEngine == TalkEngine.Live && !LiveActive)
            Debug.LogWarning("[AvatarKit] Talk Engine is Live, but " +
                             (live == null ? "there is no AvatarLive component" : "AvatarLive is switched off") +
                             ". Using Three Calls.");

        if (!_booted) { _booted = true; StartCoroutine(Boot()); }
        else if (LiveActive) StartCoroutine(StartLive(false));
    }

    /// <summary>Fold in any journal left over from last session BEFORE the
    /// greeting, so the greeting already knows about it. This is what makes
    /// stopping Play at any moment safe: nothing said is ever lost.</summary>
    IEnumerator Boot()
    {
        if (MemoryOn && memory.HasPending)
        {
            _status = "remembering last time...";
            yield return StartCoroutine(memory.UpdateNow(persona));
            _status = "";
        }
        bool greet = greetOnStart && !string.IsNullOrEmpty(persona.greeting);
        if (LiveActive) { yield return StartCoroutine(StartLive(greet)); yield break; }
        if (greet) yield return StartCoroutine(Greet());
    }

    /// <summary>The greeting line. With notes on disk she greets like someone
    /// who remembers you, not a doorbell. Falls back to the fixed greeting.</summary>
    IEnumerator GreetingLine(Action<string> onLine)
    {
        string line = persona.greeting;
        if (MemoryOn && memory.HasMemory)
        {
            var nudge = new List<AvatarVoiceAPI.Msg> {
                new AvatarVoiceAPI.Msg { role = "user", content =
                    "(They just walked in. Greet them in one short spoken sentence, " +
                    "as yourself. Pick up an open thread from your notes only if one " +
                    "is genuinely worth picking up.)" } };
            yield return StartCoroutine(AvatarVoiceAPI.Chat(persona, nudge,
                r => { if (!string.IsNullOrWhiteSpace(r)) line = r.Trim(); },
                e => Debug.LogWarning("[AvatarKit] memory greeting failed, " +
                                      "using the fixed one: " + e),
                memory.PromptAddition));
        }
        onLine(line);
    }

    IEnumerator Greet()
    {
        _state = State.Thinking;
        yield return new WaitForSeconds(0.5f);
        string line = null;
        yield return StartCoroutine(GreetingLine(l => line = l));

        _lastReply = line;
        _history.Add(new AvatarVoiceAPI.Msg { role = "assistant", content = line });
        yield return StartCoroutine(SpeakLine(line));
    }

    // ================================================================== update

    void Update()
    {
        if (_state == State.Error) return;

        HookKeyboard();
        UpdatePhoneKeyboard();
        UpdateSpeechBubbleVisibility();

        if (_mode == ChatMode.Ask) return;                  // waiting on the chooser

        bool held = talkEngine == TalkEngine.ThreeCalls &&
            !TextMode &&
            !_typing &&
            (_buttonHeld || canvasButtonHeld || TalkKeyHeld());

        if (TextMode) { /* no microphone in Text mode */ }
        else if (LiveActive) UpdateLive(held);
        else
        {
            if (held && _state == State.Speaking) Interrupt();
            if (held && _state == State.Idle) StartRecording();
            else if (!held && _state == State.Recording) StopAndSend();

            if (_state == State.Recording && Time.time - _recordStart > recordSeconds - 0.25f)
                StopAndSend();
        }

        if (body != null)
            body.SetMood(_state == State.Recording ? AvatarBody.Mood.Listening :
                         _state == State.Speaking ? AvatarBody.Mood.Talking :
                                                    AvatarBody.Mood.Idle);

        if (!LiveActive && _state == State.Speaking && voice != null && !voice.isPlaying)
        {
            _state = State.Idle;
            _status = "";
        }
    }

    void LateUpdate()
    {
        if (listeningStatus != null)
            listeningStatus.SetActive(_state == State.Recording);

        if (thinkingStatus != null)
            thinkingStatus.SetActive(_state == State.Thinking);

        if (speakingStatus != null)
            speakingStatus.SetActive(_state == State.Speaking);

        if (holdToTalkButton != null)
            holdToTalkButton.SetActive(true);

        if (textInputField != null)
            textInputField.gameObject.SetActive(true);

        if (sendButton != null)
            sendButton.gameObject.SetActive(true);
    }

    /// <summary>Hush her.</summary>
    public void Interrupt()
    {
        if (LiveActive) { if (live != null) live.Interrupt(); }
        else if (voice != null && voice.isPlaying) voice.Stop();
        if (_state == State.Speaking) { _state = State.Idle; _status = ""; }
    }

    /// <summary>Projects set to "Input System Package (New)" THROW on the
    /// legacy Input.GetKey rather than returning false, so read whichever
    /// API is actually enabled.</summary>
    bool TalkKeyHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null) return kb.spaceKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.Space);
#else
        return false;
#endif
    }

    public void PressToTalk()
    {
        if (_micMissing)
        {
            Debug.LogError("[Microphone Button] No microphone detected.");
            return;
        }

        // Switch to Live speech-to-speech mode
        talkEngine = TalkEngine.Live;
        ChooseMode(ChatMode.Talk);

        Debug.Log("[Microphone Button] Mode: " + _mode + ", Engine: " + talkEngine + ", LiveActive: " + LiveActive);
    }

    // ============================================================ three calls

    void StartRecording()
    {
        if (_micMissing) return;
        _recording = Microphone.Start(_mic, false, recordSeconds, sampleRate);
        _recordStart = Time.time;
        _state = State.Recording;
        _status = "listening...";
        if (voice != null && voice.isPlaying) voice.Stop();   // let the user interrupt
    }

    void StopAndSend()
    {
        if (_recording == null) { _state = State.Idle; return; }
        int written = Microphone.GetPosition(_mic);
        Microphone.End(_mic);

        // On the web the position is not reliable after End; use the time.
        if (OnWeb) written = Mathf.Min(_recording.samples, Mathf.RoundToInt((Time.time - _recordStart) * sampleRate));

        if (written < sampleRate / 4)          // under a quarter second = mis-tap
        {
            _state = State.Idle; _status = ""; _recording = null; return;
        }
        _state = State.Thinking;
        _status = "thinking...";
        if (OnWeb) { StartCoroutine(WebFinishRecording(_recording, written)); _recording = null; return; }

        var wav = AvatarWav.FromAudioClip(_recording, written);
        _recording = null;
        StartCoroutine(RunTurn(wav));
    }

    /// <summary>A BROWSER RULE: the sound of a recording can only be read
    /// AFTER it stops, and the browser needs a moment to unpack it. Until
    /// then the clip reads as empty. Wait for real samples (3 s at most).</summary>
    IEnumerator WebFinishRecording(AudioClip clip, int written)
    {
        int n = Mathf.Clamp(written, 1, clip.samples) * clip.channels;
        var probe = new float[n];
        float deadline = Time.realtimeSinceStartup + 3f;
        bool ready = false;
        while (!ready && Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForSecondsRealtime(0.1f);
            if (!clip.GetData(probe, 0)) continue;
            for (int i = 0; i < n; i += 16) if (probe[i] != 0f) { ready = true; break; }
        }
        if (!ready) { _status = "didn't catch that"; _state = State.Idle; yield break; }
        StartCoroutine(RunTurn(AvatarWav.FromAudioClip(clip, written)));
    }

    IEnumerator RunTurn(byte[] wav)
    {
        string heard = null;
        yield return StartCoroutine(AvatarVoiceAPI.Transcribe(
            wav, persona.sttModel,
            "A casual spoken conversation with a character named " + persona.characterName + ".",
            t => heard = t, Fail));
        if (_state == State.Error) yield break;

        if (string.IsNullOrWhiteSpace(heard))
        {
            _status = "didn't catch that";
            _state = State.Idle;
            yield break;
        }

        if (textInputField != null) {SetInputFieldText(heard.Trim());}
        yield return StartCoroutine(RunTurnFromText(heard));
    }

    /// <summary>The turn from the point where we have your words as text --
    /// spoken and transcribed, or typed in Text mode.</summary>
    IEnumerator RunTurnFromText(string heard)
    {
        _lastUser = heard.Trim();
        _history.Add(new AvatarVoiceAPI.Msg { role = "user", content = _lastUser });
        while (_history.Count > Mathf.Max(2, persona.memoryTurns)) _history.RemoveAt(0);
        if (KeepBubbleUp && bubble != null) bubble.Show(". . .", 0.2f);

        // The librarian runs BEFORE the brain: embed the question, fetch the
        // three nearest chunks, and let them ride the system prompt. If the
        // embed call hiccups we answer without notes rather than not at all.
        string context = null;
        _retrieved = null;
        bool useNotes = persona.useKnowledge && _knowledge.Loaded && (!TextMode || textModeUsesKnowledge);
        if (useNotes)
        {
            _status = "checking notes...";
            float[] q = null;
            yield return StartCoroutine(AvatarVoiceAPI.Embed(
                _lastUser, AvatarKnowledge.EmbedModel, v => q = v,
                e => Debug.LogWarning("[AvatarKit] embedding failed -- " +
                                      "answering without notes: " + e)));
            if (q != null)
            {
                _retrieved = _knowledge.TopK(q, 3);
                context = AvatarKnowledge.ContextBlock(_retrieved);
            }
            _status = "thinking...";
        }

        string extraSystem = (MemoryOn ? memory.PromptAddition : "") + (context ?? "") + Facts +
                             (KeepBubbleUp && !string.IsNullOrWhiteSpace(persona.textModeRule) ? "\n\n" + persona.textModeRule : "");
        string reply = null;

        // ACTIONS: she may ask the game to do something instead of answering.
        string tools = ActionsOn && actions.HasActions ? actions.ToolsJson(false) : null;
        string askId = null, askName = null, askArgs = null;
        yield return StartCoroutine(AvatarVoiceAPI.Chat(persona, _history, r => reply = r, Fail,
            extraSystem.Length > 0 ? extraSystem : null, tools, null,
            (id, name, args) => { askId = id; askName = name; askArgs = args; }));
        if (_state == State.Error) yield break;

        if (askName != null)
        {
            // The game does it now. Then the brain is asked again, this time
            // knowing what happened, so she can say something about it.
            _status = "doing: " + askName;
            string result = actions.Run(askName, askArgs);
            string said = "{\"role\":\"assistant\",\"content\":null,\"tool_calls\":[{\"id\":\"" + AvatarVoiceAPI.Escape(askId) +
                          "\",\"type\":\"function\",\"function\":{\"name\":\"" + AvatarVoiceAPI.Escape(askName) +
                          "\",\"arguments\":\"" + AvatarVoiceAPI.Escape(askArgs ?? "{}") + "\"}}]}," +
                          "{\"role\":\"tool\",\"tool_call_id\":\"" + AvatarVoiceAPI.Escape(askId) +
                          "\",\"content\":\"" + AvatarVoiceAPI.Escape(result) + "\"}";
            yield return StartCoroutine(AvatarVoiceAPI.Chat(persona, _history, r => reply = r, Fail,
                extraSystem.Length > 0 ? extraSystem : null, tools, said, null));
            if (_state == State.Error) yield break;
        }

        _lastReply = (reply ?? "").Trim();
        _history.Add(new AvatarVoiceAPI.Msg { role = "assistant", content = _lastReply });

        // Journal the exchange to disk the moment it exists -- the distil
        // pass runs in the background and at next launch (see AvatarMemory).
        if (MemoryOn) memory.NotifyExchange(_lastUser, _lastReply, persona);

        yield return StartCoroutine(SpeakLine(_lastReply));
    }

    /// <summary>Right-click this component while playing -> "Say Test Line".
    /// The quickest way to tell "the API is broken" from "the mic is broken".</summary>
    [ContextMenu("Say Test Line")]
    public void SayTestLine() { StartCoroutine(SpeakLine("Testing. One, two.")); }

    IEnumerator SpeakLine(string line)
    {
        DisplayNPCReply(line);

        if (KeepBubbleUp)
        {
            // Silent Text mode: her words go in the bubble. No voice call at all.
            if (bubble != null) bubble.Show(line, Mathf.Clamp(WordCount(line) * 0.07f, 0.3f, 3f));
            _state = State.Idle;
            _status = "";
            yield break;
        }

        _status = "speaking...";
        AudioClip clip = null;
        // AvatarVoice (if present) picks OpenAI or ElevenLabs; otherwise the Persona's voice.
        var speak = VoiceOn ? avatarVoice.Speak(line, c => clip = c, Fail)
                            : AvatarVoiceAPI.Speak(persona, line, c => clip = c, Fail);
        yield return StartCoroutine(speak);
        if (_state == State.Error) yield break;

        if (voice != null && clip != null)
        {
            voice.loop = false;
            voice.clip = clip;
            voice.Play();
            _state = State.Speaking;
        }
        else _state = State.Idle;
    }

    static int WordCount(string s)
    {
        return string.IsNullOrEmpty(s) ? 0 : s.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    // ================================================================ live talk

    string LivePrompt()
    {
        return persona.ResolvedPrompt + (MemoryOn ? memory.PromptAddition : "") + Facts +
               (string.IsNullOrWhiteSpace(persona.liveTalkRule) ? "" : "\n\n" + persona.liveTalkRule);
    }

    IEnumerator StartLive(bool greet)
    {
        _state = State.Thinking;
        _status = "connecting...";

        string first = "";
        if (greet) yield return StartCoroutine(GreetingLine(l => first = l));

        live.voice = voice;
        live.micDevice = _mic;
        live.OnUserTranscript = OnLiveUser;
        live.OnAgentResponse = OnLiveAgent;
        live.OnClosed = OnLiveClosed;
        live.OnCutIn = () => { if (_state == State.Speaking) _state = State.Idle; };
        live.OnLookInNotes = (id, question) => StartCoroutine(LiveLookInNotes(id, question));
        live.notesReady = persona.useKnowledge && _knowledge.Loaded;
        live.actionsJson = ActionsOn && actions.HasActions ? actions.ToolsJson(true) : null;
        live.OnAction = (id, name, args) =>
        {
            string result = ActionsOn ? actions.Run(name, args) : "That can not be done here.";
            if (live != null) live.SendNotes(id, result);
        };

        _liveMemorySent = MemoryOn ? memory.PromptAddition : "";
        _livePendingUser = null;
        _liveThinking = false;

        string error = null;
        yield return StartCoroutine(live.Connect(LivePrompt(), first, e => error = e));
        if (error != null) { Fail(error); yield break; }

        Debug.Log("[AvatarKit] Live connection result: " + live.Connected);

        _state = State.Idle;
        _status = "";
    }

    /// <summary>LIVE TALK + KNOWLEDGE. In the three-call way the app looks in
    /// the notes BEFORE the brain answers, every time. In live talk there is
    /// no "before": your voice goes straight to the model. So the model gets
    /// a tool instead. When it needs a fact it asks, this runs, and it
    /// answers from what comes back. Small talk never gets here.</summary>
    IEnumerator LiveLookInNotes(string callId, string question)
    {
        if (string.IsNullOrWhiteSpace(question)) question = _lastUser;
        _status = "checking notes...";
        float[] q = null;
        yield return StartCoroutine(AvatarVoiceAPI.Embed(
            question, AvatarKnowledge.EmbedModel, v => q = v,
            e => Debug.LogWarning("[AvatarKit] live notes lookup failed: " + e)));
        string notes = "The notes could not be read. Say you are not sure.";
        if (q != null)
        {
            _retrieved = _knowledge.TopK(q, live != null ? live.notesPerLookup : 3);
            if (string.IsNullOrEmpty(_lastUser)) _lastUser = question;
            notes = AvatarKnowledge.ContextBlock(_retrieved);
        }
        _status = "";
        Debug.Log("[AvatarKit] live talk looked in the notes for: " + question);
        if (live != null) live.SendNotes(callId, notes);
    }

    void OnLiveUser(string heard)
    {
        // "..." -- the service heard a breath or a chair, not words
        bool anyWord = false;
        foreach (char ch in heard) if (char.IsLetterOrDigit(ch)) { anyWord = true; break; }
        if (!anyWord) return;

        _lastUser = heard.Trim();
        if (textInputField != null) {SetInputFieldText(_lastUser);}
        _livePendingUser = _lastUser;
        _liveThinking = true;
    }

    void OnLiveAgent(string reply)
    {
        _liveThinking = false;

        DisplayNPCReply(reply);

        if (MemoryOn && !string.IsNullOrEmpty(_livePendingUser))
        {
            memory.NotifyExchange(_livePendingUser, _lastReply, persona);
            // her notes may have just changed: tell the open line
            string now = memory.PromptAddition;
            if (now != _liveMemorySent && live != null && live.Connected)
            {
                _liveMemorySent = now;
                live.SendContext("Your notes about this person were just updated:" + now);
            }
        }
        _livePendingUser = null;
    }

    void OnLiveClosed(string why)
    {
        if (!isActiveAndEnabled || _mode != ChatMode.Talk) return;
        // A line that lasted a while and then dropped (a timeout, wifi) is
        // worth quietly reopening. One that dies at once is a setup problem.
        if (_liveLastedLongEnough)
        {
            Debug.Log("[AvatarKit] live talk dropped, reopening: " + why);
            StartCoroutine(StartLive(false));
        }
        else Fail("Live talk stopped: " + why);
    }

    void UpdateLive(bool held)
    {
        if (live == null || !live.Connected) return;        // still connecting
        if (live.Uptime > 20f) _liveLastedLongEnough = true;

        if (held && !_liveHeldLast) Interrupt();
        _liveHeldLast = held;

        if (live.SheIsSpeaking) { _liveThinking = false; _state = State.Speaking; }
        else _state = _liveThinking ? State.Thinking
                    : live.MicRms > live.quietestVoice * 0.5f ? State.Recording
                    : State.Idle;
    }

    // ============================================================ typed words

    /// <summary>You typed instead of talking.</summary>
    public void SubmitText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        if (_state == State.Error)
        {
            Debug.LogError("[AvatarKit] Cannot send: Returned Error.");
            return;
        }

        text = text.Trim();

        if (LiveActive)
        {
            if (live == null)
            {
                Debug.LogError("[AvatarKit] AvatarLive component is missing.");
                return;
            }

            if (!live.Connected)
            {
                Debug.LogWarning("[AvatarKit] Live connection is not ready yet.");
                return;
            }

            Debug.Log("[AvatarKit] Sending text through Live: " + text);

            live.SendText(text);

            _lastUser = text;

            if (textInputField != null) {SetInputFieldText(text);}

            return;
        }

        if (_state == State.Thinking || _state == State.Recording)
        {
            Debug.LogWarning("[AvatarKit] Already processing a message.");
            return;
        }

        if (voice != null && voice.isPlaying)
            voice.Stop();

        _state = State.Thinking;
        _status = "thinking...";

        StartCoroutine(RunTurnFromText(text));
    }

    void OnTypedChar(char c)
    {
        if (!TextMode || _state == State.Error) return;
        if (c == '\r' || c == '\n') { SendTyped(); return; }
        if (c == '\b') { if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1); return; }
        if (c == 27) { _typed = ""; return; }
        if (char.IsControl(c)) return;
        if (_typed.Length < 400) _typed += c;
        _typing = true;
    }

    void SendTyped()
    {
        string t = _typed;
        _typed = "";
        if (t.Trim().Length > 0) SubmitText(t);
    }

    /// <summary>The keyboard is read here, not through a ready-made text
    /// field: on a phone and in Unity's Device Simulator that field never
    /// gets the keyboard.</summary>
    void HookKeyboard()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != _keysHooked)
        {
            if (_keysHooked != null) _keysHooked.onTextInput -= OnTypedChar;
            _keysHooked = kb;
            if (kb != null) kb.onTextInput += OnTypedChar;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        foreach (char c in Input.inputString) OnTypedChar(c);
#endif
    }

    void OpenPhoneKeyboard()
    {
        if (!TouchScreenKeyboard.isSupported || _phoneKeys != null) return;
        _phoneKeys = TouchScreenKeyboard.Open(_typed, TouchScreenKeyboardType.Default, true, false, false, false, phoneKeyboardPlaceholder);    
    }

    void UpdatePhoneKeyboard()
    {
        if (_phoneKeys == null) return;
        _typed = _phoneKeys.text ?? "";
        if (_phoneKeys.status == TouchScreenKeyboard.Status.Done) { _phoneKeys = null; SendTyped(); }
        else if (_phoneKeys.status != TouchScreenKeyboard.Status.Visible) { _phoneKeys = null; _typed = ""; }
    }

    void Fail(string msg)
    {
        Debug.LogError("[AvatarKit] " + msg);
        _status = msg;
        _state = State.Error;
    }

    public void SendCanvasText()
    {
        if (textInputField == null) {return;}

        string message = textInputField.text.Trim();

        if (string.IsNullOrWhiteSpace(message)) {return;}

        // Messages typed use Three Calls
        talkEngine = TalkEngine.ThreeCalls;
        ChooseMode(ChatMode.Text);

        SetInputFieldText("");

        Debug.Log("[Canvas UI] Sending Three Calls text: " + message);

        SubmitText(message);
    }
    private void OnTextFieldChanged(string value)
    {
        if (settingInputFromCode) {return;}
        if (textInputField == null || !textInputField.isFocused) {return;}

        if (string.IsNullOrWhiteSpace(value)) {return;}

        talkEngine = TalkEngine.ThreeCalls;
        ChooseMode(ChatMode.Text);
    }

    private void SetInputFieldText(string value)
    {
        if (textInputField == null) {return;}

        settingInputFromCode = true;
        textInputField.text = value;
        settingInputFromCode = false;
    }

    void DisplayNPCReply(string reply)
    {
        if (string.IsNullOrWhiteSpace(reply)) {return;}

        string cleanReply = System.Text.RegularExpressions.Regex.Replace(reply, @"\[[^\]]*\]", "").Trim();
        _lastReply = cleanReply;

        if (npcResponseText != null)
        {
            npcResponseText.text = cleanReply;
            npcResponseText.SetAllDirty();
        }
    }

    void UpdateSpeechBubbleVisibility()
    {
        if (npcSpeechPanel == null) {return;}

        bool avatarSpeaking = false;

        if (LiveActive && live != null) {avatarSpeaking = live.SheIsSpeaking;}
        else if (voice != null) {avatarSpeaking = voice.isPlaying;}

        npcSpeechPanel.SetActive(avatarSpeaking);
    }
}
