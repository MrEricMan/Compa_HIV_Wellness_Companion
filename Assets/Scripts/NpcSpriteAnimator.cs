using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays sprite-sheet idle and talking loops on an NPC's UI Image. Talking plays while the NPC's
/// conversation panel is open (DialogueTriggers.IsConversationOpen); otherwise the idle loop plays.
/// Leave the talk frames empty to keep using the idle loop while talking.
/// </summary>
[RequireComponent(typeof(Image))]
public class NpcSpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] _idleFrames = new Sprite[0];
    [SerializeField] private Sprite[] _talkFrames = new Sprite[0];
    [SerializeField] private float _idleFps = 4f;
    [SerializeField] private float _talkFps = 12f;
    [SerializeField] private DialogueTriggers _dialogue;

    private Image _image;
    private bool _wasTalking;
    private float _clock;

    private void Awake()
    {
        _image = GetComponent<Image>();
        if (_dialogue == null) _dialogue = GetComponent<DialogueTriggers>();
    }

    private void OnEnable() { _clock = 0f; _wasTalking = false; }

    private void Update()
    {
        bool talking = _dialogue != null && _dialogue.IsConversationOpen && _talkFrames.Length > 0;
        if (talking != _wasTalking) { _wasTalking = talking; _clock = 0f; }
        var frames = talking ? _talkFrames : _idleFrames;
        if (frames == null || frames.Length == 0) return;
        _clock += Time.unscaledDeltaTime;
        int index = Mathf.FloorToInt(_clock * (talking ? _talkFps : _idleFps)) % frames.Length;
        if (frames[index] != null && _image.sprite != frames[index]) _image.sprite = frames[index];
    }
}
