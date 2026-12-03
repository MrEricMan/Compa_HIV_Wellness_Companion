using UnityEngine;

public class RecordPlayerCompletionBridge : MonoBehaviour
{
    [SerializeField] private MinigameTwo _game;
    [SerializeField] private MinigameExplanationPanel _explanation;
    private void OnEnable() { if (_game != null) _game.Completed += OnCompleted; }
    private void OnDisable() { if (_game != null) _game.Completed -= OnCompleted; }
    private void OnCompleted()
    {
        var progress = GameProgressManager.Instance;
        if (progress == null || !progress.RecordWin(GameProgressManager.RecordPlayerId)) return;
        if (_explanation != null) _explanation.Show();
    }
}
