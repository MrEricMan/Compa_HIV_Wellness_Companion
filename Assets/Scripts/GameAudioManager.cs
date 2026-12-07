using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Every one-shot / looping sound effect the game plays through <see cref="GameAudioManager"/>.</summary>
public enum Sfx
{
    ButtonClick,
    ElevatorButton, ElevatorBeep, ElevatorClose, ElevatorUp, ElevatorDown,
    Rsvp,
    NeedleDrop, RecordCrackle,
    VolUpShort, VolUpLong, VolDownShort, VolDownLong,
    TrainBrake, TrainChug, TrainCrash, TrainHiss, TrainWin, TrainLose,
    Goop,
    BubblePop
}

/// <summary>
/// Plays the music and sound effects for the whole game. Lives on a prefab at
/// Assets/Resources/GameAudioManager.prefab, which is instantiated before the first scene loads
/// and survives scene changes (same pattern as AudioPreferences / GameProgressManager).
///
/// MUSIC
///   - Lobby music plays in the lobby.
///   - In the elevator and the NPC rooms it fades into the muffled version. The two tracks play in
///     sync, so the crossfade sounds like a door closing rather than a track change.
///   - Train / minigame scenes get their own track. Scenes with no entry fade the music out.
///   Scenes listed under "Scenes that keep their own music" (main menu, record player) are left alone.
///
/// SFX
///   - GameAudioManager.Play(Sfx.X) / StartLoop / StopLoop from any script.
///   - Every enabled UI Button makes a click sound automatically (the Elevator scene uses the elevator
///     button sound instead).
///
/// Music and SFX volume follow AudioPreferences (the settings screen sliders).
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("Music")]
    [SerializeField] private AudioClip lobbyMusic;
    [SerializeField] private AudioClip lobbyMusicMuffled;
    [SerializeField] private AudioClip trainMusic;
    [SerializeField] private AudioClip minigameMusic;
    [SerializeField] private AudioClip parkAmbience;
    [SerializeField, Min(0.1f)] private float fadeSeconds = 1.5f;

    [Header("Scenes")]
    [SerializeField] private string[] lobbyScenes = { "LobbyScene" };
    [SerializeField] private string[] muffledScenes =
    {
        "Elevator", "NPCInteractionScene", "InteractionPrototype",
        "PlayerRoom", "ElenaRoom", "JamiiRoom", "AdelinaRoom", "PacoRoom"
    };
    [SerializeField] private string[] trainScenes = { "BubblePopMinigameScene" };
    [SerializeField] private string[] minigameScenes = { "MiniGameThree", "MiniGameFour", "MiniGameFive" };
    [SerializeField] private string[] parkScenes = { "PotluckParkScene" };
    [Tooltip("These scenes play their own music; the manager neither starts nor stops anything there.")]
    [SerializeField] private string[] ownMusicScenes = { "MainMenu", "MinigameTwo" };
    [SerializeField] private string elevatorScene = "Elevator";

    [Header("Sound effects")]
    [SerializeField] private AudioClip[] buttonClicks;
    [SerializeField] private AudioClip elevatorButton;
    [SerializeField] private AudioClip elevatorBeep;
    [SerializeField] private AudioClip elevatorClose;
    [SerializeField] private AudioClip elevatorUp;
    [SerializeField] private AudioClip elevatorDown;
    [SerializeField] private AudioClip rsvp;
    [SerializeField] private AudioClip needleDrop;
    [SerializeField] private AudioClip recordCrackle;
    [SerializeField] private AudioClip volUpShort;
    [SerializeField] private AudioClip volUpLong;
    [SerializeField] private AudioClip volDownShort;
    [SerializeField] private AudioClip volDownLong;
    [SerializeField] private AudioClip trainBrake;
    [SerializeField] private AudioClip trainChug;
    [SerializeField] private AudioClip trainCrash;
    [SerializeField] private AudioClip trainHiss;
    [SerializeField] private AudioClip trainWin;
    [SerializeField] private AudioClip trainLose;
    [SerializeField] private AudioClip[] goops;
    [SerializeField] private AudioClip[] bubblePops;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.06f;

    private AudioSource _lobbySource, _muffledSource, _altSource, _sfxSource;
    private readonly Dictionary<Sfx, AudioSource> _loops = new Dictionary<Sfx, AudioSource>();

    // Fade levels (0..1), moved towards the targets every frame.
    private float _lobbyLevel, _muffledLevel, _altLevel;
    private float _lobbyTarget, _muffledTarget, _altTarget;
    private AudioClip _altWanted;

    private readonly List<RaycastResult> _hits = new List<RaycastResult>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionReference() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        // Re-create the manager after any scene load if something destroyed it.
        SceneManager.sceneLoaded -= EnsureExists;
        SceneManager.sceneLoaded += EnsureExists;
        if (Instance != null) return;
        var prefab = Resources.Load<GameAudioManager>("GameAudioManager");
        if (prefab != null) Instantiate(prefab);
        else Debug.LogWarning("GameAudioManager prefab not found at Assets/Resources/GameAudioManager.prefab - no music or SFX.");
    }

    private static void EnsureExists(Scene scene, LoadSceneMode mode)
    {
        if (Instance == null) Boot();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        name = "GameAudioManager";
        DontDestroyOnLoad(gameObject);

        _lobbySource = MakeSource("Lobby Music", true);
        _muffledSource = MakeSource("Muffled Music", true);
        _altSource = MakeSource("Scene Music", true);
        _sfxSource = MakeSource("SFX", false);
        _lobbySource.clip = lobbyMusic;
        _muffledSource.clip = lobbyMusicMuffled;

        _pressAction = new UnityEngine.InputSystem.InputAction("AudioClick", UnityEngine.InputSystem.InputActionType.PassThrough);
        _pressAction.AddBinding("<Mouse>/leftButton");
        _pressAction.AddBinding("<Touchscreen>/touch*/press");
        _pressAction.performed += OnPressAction;
        _pressAction.Enable();

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        Log("AWAKE manager " + GetInstanceID());
    }

    private UnityEngine.InputSystem.InputAction _pressAction;
    private bool _pressQueued;
    private Vector2 _pressPos;

    private void OnPressAction(UnityEngine.InputSystem.InputAction.CallbackContext c)
    {
        if (!c.ReadValueAsButton()) return;
        if (c.control.parent is UnityEngine.InputSystem.Controls.TouchControl tc) _pressPos = tc.position.ReadValue();
        else if (c.control.device is Mouse m) _pressPos = m.position.ReadValue();
        else return;
        _pressQueued = true;
    }

    private void OnDestroy()
    {
        if (_pressAction != null) { _pressAction.performed -= OnPressAction; _pressAction.Dispose(); }
        Log("DESTROYED manager " + GetInstanceID() + " (was instance: " + (Instance == this) + ")\n" + StackTraceUtility.ExtractStackTrace());
        if (Instance == this) { Instance = null; SceneManager.sceneLoaded -= OnSceneLoaded; }
    }

    private AudioSource MakeSource(string label, bool loop)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    // ---------------------------------------------------------------- music

    private static bool Contains(string[] list, string scene)
    {
        if (list == null) return false;
        foreach (var s in list) if (s == scene) return true;
        return false;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Log("SCENE LOADED " + scene.name + " " + mode);
        string name = scene.name;

        if (Contains(ownMusicScenes, name))
        {
            // Let the scene's own music play; silence ours quickly.
            _lobbyTarget = _muffledTarget = _altTarget = 0f;
            return;
        }
        _lobbyTarget = Contains(lobbyScenes, name) ? 1f : 0f;
        _muffledTarget = Contains(muffledScenes, name) ? 1f : 0f;

        _altWanted = null;
        if (Contains(trainScenes, name)) _altWanted = trainMusic;
        else if (Contains(minigameScenes, name)) _altWanted = minigameMusic;
        else if (Contains(parkScenes, name)) _altWanted = parkAmbience;
        _altTarget = _altWanted != null ? 1f : 0f;

        if (name == elevatorScene) Play(Sfx.ElevatorBeep);
    }

    private float MusicScale
    {
        get
        {
            var prefs = AudioPreferences.Instance;
            return prefs != null ? prefs.MusicVolume : 1f;
        }
    }

    private float SfxScale
    {
        get
        {
            var prefs = AudioPreferences.Instance;
            return prefs != null ? prefs.SfxVolume : 1f;
        }
    }

    // ---------------------------------------------------------------- debug log file
    // Writes <persistentDataPath>/AudioDebug.log so audio problems can be diagnosed after the fact.
    private static string _logPath;
    private float _nextBeat;

    public static void Log(string message)
    {
        try
        {
            if (_logPath == null) _logPath = System.IO.Path.Combine(Application.persistentDataPath, "AudioDebug.log");
            System.IO.File.AppendAllText(_logPath, System.DateTime.Now.ToString("HH:mm:ss.fff") + " f" + Time.frameCount + " " + message + "\n");
        }
        catch { }
    }

    private string Snapshot()
    {
        return "scene=" + SceneManager.GetActiveScene().name + " ts=" + Time.timeScale + " lvol=" + AudioListener.volume + " lpause=" + AudioListener.pause
            + " sfxPlaying=" + (_sfxSource != null && _sfxSource.isPlaying) + " listeners=" + Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length
            + " eventSystems=" + Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length
            + " mouse=" + (Mouse.current != null);
    }

    /// <summary>What the click detector did last (for debugging).</summary>
    public string DebugLastClick { get; private set; } = "none";

    private void Update()
    {
        if (Time.unscaledTime >= _nextBeat) { _nextBeat = Time.unscaledTime + 2f; Log("beat " + Snapshot()); }
        // Music and click detection are isolated so a problem in one can never silence the other.
        try { UpdateMusic(); }
        catch (System.Exception e) { Log("MUSIC EXCEPTION " + e); Debug.LogException(e, this); }
        try { UpdateClickSfx(); }
        catch (System.Exception e) { DebugLastClick = "error: " + e.Message; Log("CLICK EXCEPTION " + e); Debug.LogException(e, this); }
    }

    private void UpdateMusic()
    {
        float step = Time.unscaledDeltaTime / fadeSeconds;

        // Start the lobby / muffled pair together so they stay in sync.
        bool pairWanted = _lobbyTarget > 0f || _muffledTarget > 0f;
        if (pairWanted && lobbyMusic != null && !_lobbySource.isPlaying && !_muffledSource.isPlaying)
        {
            _lobbySource.time = 0f; _muffledSource.time = 0f;
            _lobbySource.Play(); _muffledSource.Play();
        }
        // The muffled mix can fall slightly out of step after a pause; re-lock it if it drifts.
        if (_lobbySource.isPlaying && _muffledSource.isPlaying && _muffledSource.clip != null &&
            Mathf.Abs(_lobbySource.time - _muffledSource.time) > 0.25f &&
            _lobbySource.clip != null && Mathf.Approximately(_lobbySource.clip.length, _muffledSource.clip.length))
        {
            _muffledSource.time = _lobbySource.time;
        }

        _lobbyLevel = Mathf.MoveTowards(_lobbyLevel, _lobbyTarget, step);
        _muffledLevel = Mathf.MoveTowards(_muffledLevel, _muffledTarget, step);

        // Scene music (train, minigames, park): fade out the old clip before swapping in the new one.
        if (_altSource.clip != _altWanted && _altLevel <= 0f)
        {
            _altSource.Stop();
            _altSource.clip = _altWanted;
            if (_altWanted != null) _altSource.Play();
        }
        float altGoal = (_altSource.clip == _altWanted) ? _altTarget : 0f;
        _altLevel = Mathf.MoveTowards(_altLevel, altGoal, step);

        float scale = MusicScale;
        _lobbySource.volume = _lobbyLevel * scale;
        _muffledSource.volume = _muffledLevel * scale;
        _altSource.volume = _altLevel * scale;

        if (_lobbyLevel <= 0f && _muffledLevel <= 0f && _lobbyTarget <= 0f && _muffledTarget <= 0f)
        {
            if (_lobbySource.isPlaying) _lobbySource.Stop();
            if (_muffledSource.isPlaying) _muffledSource.Stop();
        }
        if (_altLevel <= 0f && _altWanted == null && _altSource.isPlaying) _altSource.Stop();
    }

    // ---------------------------------------------------------------- sfx

    /// <summary>Plays a sound effect once.</summary>
    public static void Play(Sfx sfx)
    {
        if (Instance == null) Boot();
        if (Instance != null) Instance.PlayInternal(sfx);
        else Debug.LogWarning("GameAudioManager missing - cannot play " + sfx);
    }

    /// <summary>Starts a looping sound effect (e.g. the train chugging). Does nothing if it already loops.</summary>
    public static void StartLoop(Sfx sfx)
    {
        if (Instance != null) Instance.StartLoopInternal(sfx);
    }

    public static void StopLoop(Sfx sfx)
    {
        if (Instance != null) Instance.StopLoopInternal(sfx);
    }

    private AudioClip Pick(Sfx sfx)
    {
        switch (sfx)
        {
            case Sfx.ButtonClick: return Random(buttonClicks);
            case Sfx.ElevatorButton: return elevatorButton;
            case Sfx.ElevatorBeep: return elevatorBeep;
            case Sfx.ElevatorClose: return elevatorClose;
            case Sfx.ElevatorUp: return elevatorUp;
            case Sfx.ElevatorDown: return elevatorDown;
            case Sfx.Rsvp: return rsvp;
            case Sfx.NeedleDrop: return needleDrop;
            case Sfx.RecordCrackle: return recordCrackle;
            case Sfx.VolUpShort: return volUpShort;
            case Sfx.VolUpLong: return volUpLong;
            case Sfx.VolDownShort: return volDownShort;
            case Sfx.VolDownLong: return volDownLong;
            case Sfx.TrainBrake: return trainBrake;
            case Sfx.TrainChug: return trainChug;
            case Sfx.TrainCrash: return trainCrash;
            case Sfx.TrainHiss: return trainHiss;
            case Sfx.TrainWin: return trainWin;
            case Sfx.TrainLose: return trainLose;
            case Sfx.Goop: return Random(goops);
            case Sfx.BubblePop: return Random(bubblePops);
        }
        return null;
    }

    private static AudioClip Random(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[UnityEngine.Random.Range(0, clips.Length)];
    }

    private void PlayInternal(Sfx sfx)
    {
        var clip = Pick(sfx);
        if (clip == null) { Debug.LogWarning("GameAudioManager: no clip assigned for " + sfx); return; }
        if (_sfxSource == null) _sfxSource = MakeSource("SFX", false);
        if (!_sfxSource.enabled) _sfxSource.enabled = true;
        Log("PLAY " + sfx + " clip=" + clip.name + " " + Snapshot());
        _sfxSource.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        _sfxSource.PlayOneShot(clip, SfxScale);
    }

    private void StartLoopInternal(Sfx sfx)
    {
        if (_loops.TryGetValue(sfx, out var existing) && existing != null && existing.isPlaying) return;
        var clip = Pick(sfx);
        if (clip == null) return;
        var source = existing != null ? existing : MakeSource("Loop " + sfx, true);
        source.clip = clip;
        source.volume = SfxScale;
        source.Play();
        _loops[sfx] = source;
    }

    private void StopLoopInternal(Sfx sfx)
    {
        if (_loops.TryGetValue(sfx, out var source) && source != null) source.Stop();
    }

    private void LateUpdate()
    {
        // Keep looping effects in line with the SFX slider.
        float scale = SfxScale;
        foreach (var pair in _loops) if (pair.Value != null && pair.Value.isPlaying) pair.Value.volume = scale;
    }

    // ---------------------------------------------------------------- debug overlay (F10)

    private bool _showDebug;

    private void OnGUI()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && Event.current.type == EventType.Layout && keyboard.f10Key.wasPressedThisFrame) _showDebug = !_showDebug;
        if (!_showDebug) return;
        var prefs = AudioPreferences.Instance;
        string text = "AUDIO DEBUG (F10 to hide)\nscene: " + SceneManager.GetActiveScene().name
            + "\nlast click: " + DebugLastClick
            + "\nSFX source playing: " + _sfxSource.isPlaying + "  enabled: " + _sfxSource.enabled
            + "\nlistener volume: " + AudioListener.volume + "  paused: " + AudioListener.pause
            + "\nprefs sfx/music/master: " + (prefs != null ? prefs.SfxVolume + "/" + prefs.MusicVolume + "/" + prefs.MasterVolume + " muted=" + prefs.Muted : "no prefs")
            + "\ntimeScale: " + Time.timeScale
            + "\nEventSystems: " + Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length
            + "  AudioListeners: " + Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
        GUI.Box(new Rect(10, 10, 520, 170), text);
    }

    // ---------------------------------------------------------------- ui clicks

    private void UpdateClickSfx()
    {
        // Read the mouse and touchscreen directly so a stale "last used pointer" can never hide a click.
        bool pressed = _pressQueued;
        Vector2 position = _pressPos;
        _pressQueued = false;
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) { pressed = true; position = mouse.position.ReadValue(); }
        var touch = Touchscreen.current;
        if (!pressed && touch != null && touch.primaryTouch.press.wasPressedThisFrame) { pressed = true; position = touch.primaryTouch.position.ReadValue(); }
        if (!pressed && PointerInput.PressedThisFrame) { pressed = true; position = PointerInput.Position; }
        if (!pressed) return;
        Log("PRESS at " + position);

        var system = EventSystem.current;
        if (system == null) system = Object.FindFirstObjectByType<EventSystem>();
        if (system == null) { DebugLastClick = "press but no EventSystem"; return; }

        var data = new PointerEventData(system) { position = position };
        _hits.Clear();
        system.RaycastAll(data, _hits);
        foreach (var hit in _hits)
        {
            var button = hit.gameObject.GetComponentInParent<Button>();
            if (button != null)
            {
                DebugLastClick = "button " + button.name + (button.IsInteractable() ? " -> click" : " (not interactable)");
                if (button.IsInteractable())
                    Play(SceneManager.GetActiveScene().name == elevatorScene ? Sfx.ElevatorButton : Sfx.ButtonClick);
                return;
            }
            // The first UI element hit that is not part of a button blocks anything behind it.
            if (hit.gameObject.GetComponentInParent<Selectable>() != null) { DebugLastClick = "blocked by " + hit.gameObject.name; return; }
        }
        DebugLastClick = "press hit " + _hits.Count + " ui objects, none a button";
        Log(DebugLastClick);
    }
}
