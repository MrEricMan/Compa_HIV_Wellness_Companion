using UnityEngine;
using UnityEngine.SceneManagement;

public class ElevatorSceneChange : MonoBehaviour
{
    public void ChangeScene(string sceneName)
    {
        // Doors close and the lift moves; the sounds finish playing in the next scene.
        GameAudioManager.Play(Sfx.ElevatorClose);
        GameAudioManager.Play(sceneName == "LobbyScene" ? Sfx.ElevatorDown : Sfx.ElevatorUp);
        SceneManager.LoadScene(sceneName);
    }
}
