using System;
using System.Collections.Generic;
using UnityEngine;

public class GameProgressManager : MonoBehaviour
{
    public const string BubblePopTrainId = "BubblePopTrain";
    public const string RecordPlayerId = "RecordPlayer";
    public const string JamiiId = "JamiiInvited";
    public const string AdelinaId = "AdelinaInvited";
    public const string PacoId = "PacoInvited";
    public static readonly string[] RequiredIds = { BubblePopTrainId, RecordPlayerId, JamiiId, AdelinaId, PacoId };
    public static GameProgressManager Instance { get; private set; }
    public int CurrentDay { get; private set; } = 1;
    public event Action<int> DayChanged;
    public event Action ProgressChanged;

    public static int ActivityDay(string id)
    {
        for (int i = 0; i < RequiredIds.Length; i++) if (RequiredIds[i] == id) return i + 1;
        return 0;
    }

    public bool HasCompleted(string id) => HasWonMinigame(id) && !HasPendingFollowUp(id);
    public bool CanPlay(string id) => ActivityDay(id) == CurrentDay && !HasWonMinigame(id);
    public bool AllCompleted
    {
        get { foreach (string id in RequiredIds) if (!HasCompleted(id)) return false; return true; }
    }

    private readonly HashSet<string> _wonMinigames = new HashSet<string>();
    private readonly HashSet<string> _pendingFollowUps = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionReference()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeSession()
    {
        if (Instance != null) return;
        var managerObject = new GameObject("GameProgressManager");
        managerObject.AddComponent<GameProgressManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool HasWonMinigame(string minigameId)
    {
        return _wonMinigames.Contains(minigameId);
    }

    public bool HasPendingFollowUp(string minigameId)
    {
        return _pendingFollowUps.Contains(minigameId);
    }

    public bool RecordWin(string minigameId)
    {
        if (!CanPlay(minigameId) || !_wonMinigames.Add(minigameId)) return false;
        _pendingFollowUps.Add(minigameId);
        ProgressChanged?.Invoke();
        return true;
    }

    public bool FinishFollowUp(string minigameId)
    {
        if (ActivityDay(minigameId) != CurrentDay || !_pendingFollowUps.Remove(minigameId)) return false;
        CurrentDay++;
        DayChanged?.Invoke(CurrentDay);
        ProgressChanged?.Invoke();
        return true;
    }
}
