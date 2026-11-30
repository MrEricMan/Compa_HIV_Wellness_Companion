using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class ResidentRoomAccess : MonoBehaviour
{
    [SerializeField] private ResidentDefinition _resident;
    [SerializeField] private bool _isActivity;
    [SerializeField] private UnityEngine.UI.Button _navigationButton;
    [SerializeField] private TMPro.TMP_Text _statusText;
    private GameProgressManager _progress;

    private void OnEnable()
    {
        _progress = GameProgressManager.Instance;
        if (_progress != null) _progress.ProgressChanged += Refresh;
        Refresh();
    }
    private void OnDisable()
    {
        if (_progress != null) _progress.ProgressChanged -= Refresh;
    }
    public bool CanVisit => _resident != null && _progress != null &&
        (_progress.CurrentDay == _resident.ActivityDay || _progress.HasCompleted(_resident.Id));
    private void Start()
    {
        if (_navigationButton != null) return;
        if (_resident == null || _progress == null)
        {
            Debug.LogError("Resident scene requires its resident definition and session progress.", this);
            SceneManager.LoadScene("LobbyScene");
            return;
        }
        if (_isActivity)
        {
            if (_progress.CanPlay(_resident.Id)) return;
            if (_progress.HasPendingFollowUp(_resident.Id))
            {
                if (_resident.Id == GameProgressManager.JamiiId) return;
                SceneManager.LoadScene(_resident.RoomScene);
            }
            else SceneManager.LoadScene("LobbyScene");
        }
        else if (!CanVisit) SceneManager.LoadScene("LobbyScene");
    }
    public void Visit()
    {
        if (CanVisit && Application.CanStreamedLevelBeLoaded(_resident.RoomScene)) SceneManager.LoadScene(_resident.RoomScene);
    }
    private void Refresh()
    {
        if (_navigationButton != null) _navigationButton.interactable = CanVisit;
        if (_statusText == null || _resident == null) return;
        string status = CanVisit ? (_progress.HasCompleted(_resident.Id) ? DialogueLanguage.Select("Revisit", "Visitar de nuevo") : DialogueLanguage.Select("Visit", "Visitar"))
            : DialogueLanguage.Select("Day ", "Día ") + _resident.ActivityDay;
        _statusText.text = _resident.DisplayName + "\n" + status;
    }
}
