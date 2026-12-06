using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomEditor(typeof(DialogueTriggers))]
public class DialogueTriggersEditor : Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        var root = new VisualElement();
        var source = serializedObject.FindProperty("_conversationSource");
        var structured = serializedObject.FindProperty("_useStructuredDialogue");
        root.Add(new PropertyField(source, "Shared Conversation Source"));
        var content = new VisualElement();
        root.Add(content);
        System.Action refresh = () =>
        {
            content.Clear();
            var other = source.objectReferenceValue;
            if (other != null && other != target)
            {
                content.Add(new HelpBox("This button forwards to the source above. Enter dialogue on that source, not on this button.", HelpBoxMessageType.Info));
                content.Add(new Button(() => Selection.activeObject = other) { text = "Select Conversation Source" });
                return;
            }
            content.Add(new HelpBox("This is the conversation source. Add or reorder steps below. English and Spanish are paired on every step; empty Spanish uses English.", HelpBoxMessageType.Info));
            foreach (string name in new[] { "textReferenced", "dialogueCanvas", "_speakerText", "_actionText", "_dialogueOnly", "_useStructuredDialogue" })
                content.Add(new PropertyField(serializedObject.FindProperty(name)));
            if (structured.boolValue)
            {
                if (!serializedObject.FindProperty("_dialogueOnly").boolValue)
                {
                    content.Add(new PropertyField(serializedObject.FindProperty("_openingSteps"), "Opening Conversation"));
                    content.Add(new PropertyField(serializedObject.FindProperty("_postWinSteps"), "After Minigame"));
                    content.Add(new PropertyField(serializedObject.FindProperty("_repeatGreeting"), "Repeat Greeting English"));
                    content.Add(new PropertyField(serializedObject.FindProperty("_repeatGreetingSpanish"), "Repeat Greeting Spanish"));
                }
                content.Add(new PropertyField(serializedObject.FindProperty("_resident"), "Resident / Activity Day"));
                content.Add(new PropertyField(serializedObject.FindProperty("_revisitSteps"), "Optional Potluck Revisit"));
                content.Add(new PropertyField(serializedObject.FindProperty("_finishInActivity")));
                content.Add(new PropertyField(serializedObject.FindProperty("_dailySequences"), "Daily Conversations"));
                var legacy = new Foldout { text = "Preserved Legacy Dialogue (not used in paired mode)", value = false };
                foreach (string name in new[] { "_minigameInvitation", "_introductoryDialogueSpanish", "_minigameInvitationSpanish", "_postWinDialogue", "_postWinDialogueSpanish", "_dayDialogues" })
                    legacy.Add(new PropertyField(serializedObject.FindProperty(name)));
                content.Add(legacy);
            }
            else
            {
                foreach (string name in new[] { "_minigameInvitation", "_introductoryDialogueSpanish", "_repeatGreeting", "_repeatGreetingSpanish", "_minigameInvitationSpanish", "_postWinDialogue", "_postWinDialogueSpanish", "_dayDialogues" })
                    content.Add(new PropertyField(serializedObject.FindProperty(name)));
            }
            if (!serializedObject.FindProperty("_dialogueOnly").boolValue)
                foreach (string name in new[] { "_minigameId", "_minigameScene", "_nextDayScene" })
                    content.Add(new PropertyField(serializedObject.FindProperty(name)));
            content.Bind(serializedObject);
        };
        refresh();
        root.TrackPropertyValue(source, _ => refresh());
        root.TrackPropertyValue(structured, _ => refresh());
        root.TrackPropertyValue(serializedObject.FindProperty("_dialogueOnly"), _ => refresh());
        return root;
    }
}
