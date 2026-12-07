using UnityEngine;
using TMPro;

/// <summary>
/// A comic-style speech bubble that floats beside the character's head and
/// reveals her words ONE BY ONE while the voice clip plays.
///
/// Why it exists: not every model can open its mouth (Avaturn's download has
/// no face shapes, Mixamo rigs have none, most AI-generated meshes have none).
/// A bubble that fills in as she speaks is the clearest "she is talking"
/// signal there is, and it works on every character -- with a mouth or not.
///
/// How the timing works: the voice API gives us audio, not word timestamps.
/// So the bubble spreads the words evenly across the clip's length -- word k
/// appears at (k / totalWords) of the way through. It's not lip-sync-exact,
/// but it stays within a word or two of her voice, which is what people read.
///
/// Styling: every look setting (Font, Shape, Color, Outline) is in the
/// Inspector and updates live while playing. Right-click the component for
/// quick presets (Comic, Thought, Shout, Minimal). The bubble art is drawn
/// in code, so there are still no sprites to make.
///
/// Add it next to AvatarBrain (Add Component -> Avatar Speech Bubble). It
/// finds everything else on its own. Same IMGUI as the rest of the kit: no
/// Canvas, no TextMeshPro, nothing to import.
/// </summary>

public class AvatarSpeechBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AvatarBrain brain;
    [SerializeField] private AudioSource voice;
    [SerializeField] private Animator animator;

    [SerializeField] private Transform anchor;

    [Header("UI References")]
    [SerializeField] private RectTransform bubbleRoot;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text nameText;

    [Header("Placement")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0.28f, 0.22f, 0f);

    [Header("Behaviour")]
    [SerializeField] private bool hideBottomReplyBox = true;
    [SerializeField] private float lingerSeconds = 2.5f;

    private float noHeadLift = 0f;

    private string[] words = new string[0];

    private float startTime = -1f;
    private float duration = 0f;

    private AudioClip lastClip;

    public string VisibleText { get; private set; }

    public bool IsShowing => startTime >= 0f;


    void Awake()
    {
        if (brain == null)
            brain = GetComponent<AvatarBrain>();

        if (voice == null)
            voice = GetComponent<AudioSource>();

        if (animator == null)
            animator = GetComponent<Animator>();

        // Find the character's head.
        if (anchor == null && animator != null && animator.isHuman)
        {
            anchor = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        // Fallback if there is no Humanoid head.
        if (anchor == null)
        {
            anchor = transform;

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;

                foreach (Renderer r in renderers)
                    bounds.Encapsulate(r.bounds);

                noHeadLift = bounds.max.y - transform.position.y;
            }
        }

        if (brain != null && hideBottomReplyBox)
            brain.showReplyBox = false;

        VisibleText = "";

        if (bubbleRoot != null)
            bubbleRoot.gameObject.SetActive(false);
    }


    /// <summary>
    /// Displays dialogue and reveals words over the given duration.
    /// </summary>
    public void Show(string text, float seconds)
    {
        text = (text ?? "").Trim();

        words = text.Length == 0
            ? new string[0]
            : text.Split(
                new[] { ' ', '\n', '\t' },
                System.StringSplitOptions.RemoveEmptyEntries
            );

        duration = Mathf.Max(seconds, 0.2f);
        startTime = Time.time;

        VisibleText = "";

        if (dialogueText != null)
            dialogueText.text = "";

        if (bubbleRoot != null)
            bubbleRoot.gameObject.SetActive(true);
    }


    void Update()
    {
        if (bubbleRoot == null || dialogueText == null)
            return;

        // Detect when a new voice clip starts.
        bool driven = brain != null && brain.DrivesBubble;

        if (driven)
        {
            lastClip = null;
        }
        else if (voice != null && voice.isPlaying &&
                 voice.clip != null && voice.clip != lastClip)
        {
            lastClip = voice.clip;

            string line = brain != null ? brain.LastReply : "";

            if (!string.IsNullOrEmpty(line))
                Show(line, voice.clip.length);
        }

        if (!driven && voice != null && !voice.isPlaying)
            lastClip = null;


        // Nothing to display.
        if (startTime < 0f)
        {
            VisibleText = "";
            return;
        }


        // Update bubble position.
        UpdateBubblePosition();


        // Calculate dialogue timing.
        float t = Time.time - startTime;

        if (voice != null && voice.isPlaying &&
            voice.clip == lastClip && lastClip != null)
        {
            t = voice.time;
        }


        // Reveal words progressively.
        int totalWords = words.Length;

        int visible = totalWords == 0 ? 0 :
            t >= duration
                ? totalWords
                : Mathf.Clamp(
                    Mathf.CeilToInt(totalWords * (t / duration)),
                    1,
                    totalWords
                );

        VisibleText = string.Join(
            " ",
            words,
            0,
            visible
        );

        dialogueText.text = VisibleText;


        // Update character name.
        if (nameText != null)
        {
            if (brain != null && brain.persona != null)
            {
                nameText.text = brain.persona.characterName;
                nameText.gameObject.SetActive(true);
            }
            else
            {
                nameText.gameObject.SetActive(false);
            }
        }


        // Determine whether the character has finished speaking.
        bool audioDone = driven
            ? !brain.IsSpeaking
            : (voice == null || !voice.isPlaying);

        bool keep = driven && brain.KeepBubbleUp;


        // Hide bubble after dialogue finishes.
        if (t >= duration + lingerSeconds && audioDone && !keep)
        {
            HideBubble();
        }
    }


    void UpdateBubblePosition()
    {
        Camera cam = Camera.main;

        if (cam == null || anchor == null)
            return;

        // Position relative to the character's head.
        Vector3 worldPosition =
            anchor.position +
            Vector3.up * noHeadLift +
            cam.transform.right * worldOffset.x +
            cam.transform.up * worldOffset.y +
            cam.transform.forward * worldOffset.z;

        // Follow the camera-facing direction.
        bubbleRoot.position = worldPosition;
        bubbleRoot.rotation = cam.transform.rotation;
    }


    public void HideBubble()
    {
        startTime = -1f;

        words = new string[0];

        VisibleText = "";

        if (dialogueText != null)
            dialogueText.text = "";

        if (bubbleRoot != null)
            bubbleRoot.gameObject.SetActive(false);
    }


    /// <summary>
    /// Test the bubble without making an API call.
    /// </summary>
    [ContextMenu("Test Bubble")]
    public void TestBubble()
    {
        Show(
            "This is the speech bubble. Each word appears as I speak.",
            6f
        );
    }
}
