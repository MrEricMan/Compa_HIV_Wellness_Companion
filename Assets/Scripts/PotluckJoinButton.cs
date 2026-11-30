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

    private GameProgressManager _progress;
    private Coroutine _shake;

    void OnEnable()
    {
        _progress = GameProgressManager.Instance;
        if (_progress != null) _progress.ProgressChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (_progress != null) _progress.ProgressChanged -= Refresh;
        if (_shake != null) StopCoroutine(_shake);
        _shake = null;
    }

    private void Refresh()
    {
        if (joinButton == null) return;
        bool ready = PotluckManager.AllWon(requiredIds);
        joinButton.SetActive(ready);
        if (ready && _shake == null && isActiveAndEnabled) _shake = StartCoroutine(ShakeLoop());
        if (!ready && _shake != null) { StopCoroutine(_shake); _shake = null; }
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