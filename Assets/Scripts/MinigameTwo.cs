using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MinigameTwo : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform hand;
    [SerializeField] private RectTransform dial;
    [SerializeField] private GameObject volumePanel;
    [SerializeField] private GameObject placeholderScreen;
    public Slider slider;
    
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private TMP_Text volumeText;
    [SerializeField] private float targetVolume = 160f;
    [SerializeField] private float volumeIncreaseSpeed = 0.1f;

    private bool volumeUp = false;

    [Header("Duration")]
    [SerializeField] private float totalDuration = 60f;
    private float timeRemaining;

    [Header("High Volume Warning")]
    [SerializeField] private TMP_Text timerTextPLACEHOLDER;
    [SerializeField] private float volumeThreshold = 80f;
    [SerializeField] private float lowVolumeThreshold = 60f;
    [SerializeField] private float volumeWarningTime = 10f;

    private float volumeWarningTimer = 0f;
    private bool volumeWarningPrinted = false;

    [Header("Random Timing")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private float minWaitTime = 3f;
    [SerializeField] private float maxWaitTime = 10f;

    [Header("Animation")]
    [SerializeField] private float slideDuration = 2f;

    [Header("Screen Temp")]
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject winScreen;
    [SerializeField] private GameObject gameOverScreen;

    private Vector2 hiddenPosition;
    private Vector2 buttonPosition;

    private bool gameRunning;
    private Coroutine promptRoutine;

    #region Start

    private void Start()
    {
        hiddenPosition = hand.anchoredPosition;
        hand.gameObject.SetActive(false);
        volumePanel.SetActive(false);
    }

    public void StartGame()
    {        
        if (winScreen != null) {winScreen.SetActive(false);}
        if (gameOverScreen != null) {gameOverScreen.SetActive(false);}

        if (startButton != null && placeholderScreen != null) 
        {
            placeholderScreen.gameObject.SetActive(false);
            startButton.gameObject.SetActive(false);
            volumePanel.SetActive(true);
        }

        if (audioSource != null) 
        {
            audioSource.Play();
            audioSource.volume = 0.5f;
        }

        GameAudioManager.Play(Sfx.NeedleDrop);
        GameAudioManager.StartLoop(Sfx.RecordCrackle);

        timeRemaining = totalDuration;
        gameRunning = true;

        UpdateVolumeUI();
        StartHandPrompt();
    }

    public event System.Action Completed;

    private void EndGame(bool won)
    {
        if (!gameRunning) {return;}
        gameRunning = false;

        StopHandPrompt();
        GameAudioManager.StopLoop(Sfx.RecordCrackle);

        if (audioSource != null) {audioSource.Stop();}
        if (winScreen != null) {winScreen.SetActive(won);}
        if (gameOverScreen != null) {gameOverScreen.SetActive(!won);}

        // Main's RecordPlayerCompletionBridge records a win, so only fire on a win.
        if (won) {Completed?.Invoke();}
    }

    #endregion

    #region Updates
    public void Update()
    {
        if (!gameRunning) {return;}

        timeRemaining -= Time.deltaTime;
        timeRemaining = Mathf.Max(0f, timeRemaining);

        UpdateTimerUI();
        UpdateVolumeUI();
        IncreaseVolume();

        CheckHighVolume();

        if (timeRemaining <= 0f) {EndGame(true);}
    }

    private void CheckHighVolume()
    {
        if (audioSource == null) {return;}

        float displayedVolume = audioSource.volume * 160f;

        bool volumeTooHigh = displayedVolume > volumeThreshold;
        bool volumeTooLow = displayedVolume < lowVolumeThreshold;

        if (volumeTooHigh || volumeTooLow)
        {
            volumeWarningTimer += Time.deltaTime;

            if (timerTextPLACEHOLDER != null)
            {
                float remainingTime = Mathf.Max(0f, volumeWarningTime - volumeWarningTimer);
                timerTextPLACEHOLDER.text = remainingTime.ToString("F1");
            }

            // Print warning after 10 seconds
            if (volumeWarningTimer >= volumeWarningTime && !volumeWarningPrinted)
            {
                if (volumeTooHigh)
                {
                    Debug.Log("WARNING: Volume has been above 80 for 10 seconds!");
                }
                else if (volumeTooLow)
                {
                    Debug.Log("WARNING: Volume has been below 60 for 10 seconds!");
                }

                volumeWarningPrinted = true;

                EndGame(false);
                return;
            }
        }
        else
        {
            // Volume is between 60 and 80, so reset everything
            volumeWarningTimer = 0f;
            volumeWarningPrinted = false;

            if (timerTextPLACEHOLDER != null) {timerTextPLACEHOLDER.text = "";}
        }
    }

    private void IncreaseVolume()
    {
        if (volumeUp && audioSource != null)
        {
            audioSource.volume = Mathf.MoveTowards(audioSource.volume, targetVolume, volumeIncreaseSpeed * Time.deltaTime);
            if (audioSource.volume >= targetVolume) {volumeUp = false;}
        }
    }

    private void UpdateVolumeUI()
    {
        if (audioSource == null) {return;}

        float volumeValue = audioSource.volume * 160f;

        if (volumeText != null) {volumeText.text = Mathf.RoundToInt(volumeValue).ToString();}
        if (slider != null) {slider.value = volumeValue;}
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeRemaining);
            timerText.text = seconds.ToString();
        }
    }

    public void OnDialPress()
    {
        if (!gameRunning || audioSource == null) {return;}

        audioSource.volume = Mathf.Clamp01(audioSource.volume - 0.01f);
        GameAudioManager.Play(Sfx.VolDownShort);

        UpdateVolumeUI();
    }

    public void OnDialRelease()
    {
        
    }
    
    
    #endregion

    #region Hand Movement

    public void StartHandPrompt()
    {
        if (promptRoutine != null) {StopCoroutine(promptRoutine);}
        promptRoutine = StartCoroutine(HandPromptRoutine());
    }

    public void StopHandPrompt()
    {
        if (promptRoutine != null) {StopCoroutine(promptRoutine);}

        promptRoutine = null;
        hand.gameObject.SetActive(false);
        hand.anchoredPosition = hiddenPosition;
    }

    private IEnumerator HandPromptRoutine()
    {
        while (gameRunning)
        {
            float waitTime = Random.Range(minWaitTime, maxWaitTime);

            yield return new WaitForSeconds(waitTime);
            
            if (!gameRunning) {break;}

            Vector3 dialWorldPosition = dial.TransformPoint(dial.rect.center);
            Vector3 dialLocalPosition = hand.parent.InverseTransformPoint(dialWorldPosition);

            buttonPosition = (Vector2)dialLocalPosition;

            hand.gameObject.SetActive(true);

            yield return StartCoroutine(MoveHand(buttonPosition, hiddenPosition, slideDuration));
            volumeUp = true;
            GameAudioManager.Play(Sfx.VolUpLong);

            yield return new WaitForSeconds(3f);
            volumeUp = false;
            yield return StartCoroutine(MoveHand(hiddenPosition, buttonPosition, slideDuration));

            hand.gameObject.SetActive(false);
        }

        hand.gameObject.SetActive(false);
        hand.anchoredPosition = hiddenPosition;
        promptRoutine = null;
    }

    private IEnumerator MoveHand(Vector2 start, Vector2 end, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float time = Mathf.Clamp01(elapsed / duration);
            time = Mathf.SmoothStep(0f, 1f, time);
            hand.anchoredPosition = Vector2.Lerp(start, end, time);

            yield return null;
        }
        hand.anchoredPosition = end;
    }
    #endregion
}