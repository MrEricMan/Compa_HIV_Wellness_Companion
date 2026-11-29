using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PotluckJoinButton : MonoBehaviour
{
    [SerializeField] string[] requiredIds;          // same IDs as PotluckManager
    [SerializeField] string parkScene = "PotluckParkScene";
    [SerializeField] GameObject joinButton;         // the button to show and shake

    [Header("Shake")]
    [SerializeField] float shakeStrength = 8f;      // pixels
    [SerializeField] float shakeDuration = 0.5f;
    [SerializeField] float pauseBetweenShakes = 2f;

    void OnEnable()
    {
        bool ready = PotluckManager.AllWon(requiredIds);
        joinButton.SetActive(ready);
        if (ready) StartCoroutine(ShakeLoop());
    }

    IEnumerator ShakeLoop()
    {
        RectTransform rt = joinButton.GetComponent<RectTransform>();
        Vector2 home = rt.anchoredPosition;

        while (true)
        {
            float t = 0f;
            while (t < shakeDuration)
            {
                t += Time.unscaledDeltaTime;
                float fade = 1f - t / shakeDuration;          // shake settles down
                float x = Mathf.Sin(t * 60f) * shakeStrength * fade;
                rt.anchoredPosition = home + new Vector2(x, 0f);
                yield return null;
            }
            rt.anchoredPosition = home;
            yield return new WaitForSecondsRealtime(pauseBetweenShakes);
        }
    }

    // Hook to the Join button's On Click
    public void JoinPotluck()
    {
        if (PotluckManager.AllWon(requiredIds))
            SceneManager.LoadScene(parkScene);
    }
}