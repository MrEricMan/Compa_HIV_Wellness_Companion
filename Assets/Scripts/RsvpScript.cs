using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RsvpScript : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI[] textObjects;
    [SerializeField] private Image[] foodImages;

    [Tooltip("One ID per entry in the arrays above, same order. Must match GameProgressManager IDs.")]
    [SerializeField] private string[] minigameIds;
    [SerializeField] private ResidentDefinition[] _residents;
    private GameProgressManager _progress;

    private readonly Color32 lockedColor = new Color32(0x7a, 0x7a, 0x7a, 235);
    private readonly Color32 unlockedColor = new Color32(0xff, 0xff, 0xff, 255);

    private void OnEnable()
    {
        _progress = GameProgressManager.Instance;
        if (_progress != null) _progress.ProgressChanged += RefreshFromProgress;
        RefreshFromProgress();
    }
    private void OnDisable()
    {
        if (_progress != null) _progress.ProgressChanged -= RefreshFromProgress;
    }
    public void RefreshFromProgress()
    {
        if (_progress == null) _progress = GameProgressManager.Instance;
        if (textObjects == null || foodImages == null || minigameIds == null) return;
        int length = Mathf.Min(textObjects.Length, foodImages.Length, minigameIds.Length);
        for (int i = 0; i < length; i++)
        {
            var resident = _residents != null && i < _residents.Length ? _residents[i] : null;
            if (resident != null)
            {
                if (textObjects[i] != null) textObjects[i].text = resident.DisplayName;
                if (foodImages[i] != null) foodImages[i].sprite = resident.FoodSprite;
            }
            bool invited = string.IsNullOrEmpty(minigameIds[i]) || (_progress != null && _progress.HasWonMinigame(minigameIds[i]));
            SetTextAlpha(textObjects[i], invited ? 1f : 0f);
            if (foodImages[i] != null) foodImages[i].color = invited ? unlockedColor : lockedColor;
        }
    }
    public void WinMinigame(int index)
    {
        if (textObjects == null || foodImages == null || index < 0 || index >= textObjects.Length || index >= foodImages.Length)
        { Debug.LogWarning("RSVP: invalid row index.", this); return; }
        SetTextAlpha(textObjects[index], 1f);
        if (foodImages[index] != null) foodImages[index].color = unlockedColor;
        GameAudioManager.Play(Sfx.Rsvp);
    }
    private void SetTextAlpha(Component target, float alpha)
    {
        if (target is TMP_Text tmp)
        { Color c = tmp.color; c.a = alpha; tmp.color = c; tmp.alpha = alpha; }
    }
}
