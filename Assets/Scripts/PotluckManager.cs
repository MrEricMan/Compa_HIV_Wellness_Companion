using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PotluckManager : MonoBehaviour
{
    [Tooltip("One ID per minigame. Must match the IDs the minigames record.")]
    [SerializeField] string[] requiredIds;

    [SerializeField] string mapScene = "APTCenterScene";
    [SerializeField] string endScene = "PotluckEndScene";

    [Header("Ending")]
    [SerializeField] bool autoStartEnding = true;   // untick to use a button instead
    [SerializeField] float delayBeforeEnding = 5f;  // seconds the player sees the park

    [Header("Testing only")]
    [SerializeField] bool testAllInvited = false;   // must be OFF when you commit

    // Anyone can ask this: have all these minigames been won?
    public static bool AllWon(string[] ids)
    {
        if (GameProgressManager.Instance == null) return false;
        foreach (string id in ids)
            if (!GameProgressManager.Instance.HasWonMinigame(id)) return false;
        return true;
    }

    void Start()
    {
        if (!testAllInvited && !AllWon(requiredIds))
        {
            // Not everyone is invited yet, so the park shouldn't be open
            SceneManager.LoadScene(mapScene);
            return;
        }

        if (autoStartEnding) StartCoroutine(EndAfterDelay());
    }

    IEnumerator EndAfterDelay()
    {
        yield return new WaitForSeconds(delayBeforeEnding);
        SceneManager.LoadScene(endScene);
    }

    // Hook to a "Continue" button if autoStartEnding is off
    public void ContinueToEnding()
    {
        SceneManager.LoadScene(endScene);
    }
}