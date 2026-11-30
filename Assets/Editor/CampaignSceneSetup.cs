using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CampaignSceneSetup
{
    public static string Plan => File.ReadAllText("Assets/Plans/bubblepop-train-art-integration.md").Split(new[] { "# Five-Resident Campaign — Active Implementation Plan" }, StringSplitOptions.None)[1];
    public static ResidentDefinition Resident(string name) => AssetDatabase.LoadAssetAtPath<ResidentDefinition>("Assets/Residents/" + name + ".asset");
    public static string Section(string heading)
    {
        string p = Plan; int start = p.IndexOf(heading, StringComparison.Ordinal); if(start < 0) throw new Exception("Missing " + heading);
        int end = p.IndexOf("\n### ", start + heading.Length, StringComparison.Ordinal);
        if(end < 0) end = p.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
        return end < 0 ? p.Substring(start) : p.Substring(start, end-start);
    }
    public static string Line(string section, string field)
    {
        var match=Regex.Match(section,"^- "+Regex.Escape(field)+"[^:\r\n]*: (.+)$",RegexOptions.Multiline);
        if(!match.Success)throw new Exception("Missing dialogue " + field);
        return match.Groups[1].Value.TrimEnd('\r');
    }
    public static void Steps(SerializedProperty array, string npc, params string[][] pairs)
    {
        array.arraySize=pairs.Length;
        for(int i=0;i<pairs.Length;i++)
        {
            var p=array.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("isPlayer").boolValue=false;p.FindPropertyRelative("nextStepIsReply").boolValue=false;
            p.FindPropertyRelative("speakerEnglish").stringValue=npc;p.FindPropertyRelative("speakerSpanish").stringValue=npc;
            p.FindPropertyRelative("english").stringValue=pairs[i][0];p.FindPropertyRelative("spanish").stringValue=pairs[i][1];
            p.FindPropertyRelative("actionEnglish").stringValue="";p.FindPropertyRelative("actionSpanish").stringValue="";
        }
    }
    public static T Component<T>(Scene scene, string name=null) where T:UnityEngine.Component
    {
        foreach(var root in scene.GetRootGameObjects())foreach(var c in root.GetComponentsInChildren<T>(true))if(name==null||c.name==name)return c;
        throw new Exception("Missing " + typeof(T).Name + " " + name);
    }
    public static void Set(UnityEngine.Object obj, string field, UnityEngine.Object value)
    {Undo.RecordObject(obj,"Campaign configuration");var so=new SerializedObject(obj);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedProperties();EditorUtility.SetDirty(obj);}
    public static void SetupRooms()
    {
        foreach(string name in new[]{"Elena","Jamii","Adelina","Paco"})
        {
            string path="Assets/Scenes/"+name+"Room.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)throw new Exception("Room already exists; refuse to overwrite " + path);
            if(!AssetDatabase.CopyAsset("Assets/Scenes/NPCInteractionScene.unity",path))throw new Exception("Cannot copy room");
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            var source=Component<DialogueTriggers>(scene,"PlayerButton");var resident=Resident(name);var so=new SerializedObject(source);
            string section=Section("### "+(name=="Adelina"?"Adelina / Abue Lili":name));string display=name=="Adelina"?"Abue Lili":name;
            so.FindProperty("_resident").objectReferenceValue=resident;so.FindProperty("_minigameId").stringValue=resident.Id;so.FindProperty("_minigameScene").stringValue=resident.GameScene;so.FindProperty("_nextDayScene").stringValue="LobbyScene";so.FindProperty("_finishInActivity").boolValue=name=="Jamii";
            var intro=new[]{Line(section,"Intro EN"),Line(section,"Intro ES")};var hiv=new[]{Line(section,"HIV EN"),Line(section,"HIV ES")};
            if(name=="Elena")Steps(so.FindProperty("_openingSteps"),display,intro,hiv,new[]{Line(section,"Invitation EN"),Line(section,"Invitation ES")});else Steps(so.FindProperty("_openingSteps"),display,intro,hiv);
            if(name=="Jamii")so.FindProperty("_postWinSteps").arraySize=0;else Steps(so.FindProperty("_postWinSteps"),display,new[]{Line(section,"Reward EN"),Line(section,"Reward ES")});
            Steps(so.FindProperty("_revisitSteps"),display,new[]{Line(section,"Revisit EN"),Line(section,"Revisit ES")});
            so.FindProperty("_repeatGreeting").stringValue="Hello again!";so.FindProperty("_repeatGreetingSpanish").stringValue="¡Hola de nuevo!";so.FindProperty("_dailySequences").arraySize=0;so.ApplyModifiedProperties();
            Set(source.GetComponent<ResidentRoomAccess>(),"_resident",resident);
            var image=source.GetComponent<UnityEngine.UI.Image>();Undo.RecordObject(image,"Resident sprite");image.sprite=resident.NpcSprite;image.preserveAspect=true;
            var body=(TMPro.TMP_Text)new SerializedObject(source).FindProperty("textReferenced").objectReferenceValue;Undo.RecordObject(body,"Resident text");body.text=intro[0];body.fontSize=14;body.rectTransform.anchoredPosition=new Vector2(20,-40);body.rectTransform.sizeDelta=new Vector2(320,110);body.transform.parent.GetComponent<RectTransform>().sizeDelta=new Vector2(360,190);
            var speaker=(TMPro.TMP_Text)new SerializedObject(source).FindProperty("_speakerText").objectReferenceValue;Undo.RecordObject(speaker,"Resident name");speaker.text=display;
            foreach(var root in scene.GetRootGameObjects())if(root.name=="NPCTemplate")root.name=name+" Resident";
            if(name=="Jamii")
            {
                GameObject original=null;foreach(var root in scene.GetRootGameObjects())if(root.name=="NPCRoomPrototype")original=root;
                var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art Assets/3DModels/New Jamii's room.fbx"),scene);
                Undo.RegisterCreatedObjectUndo(model,"Jamii room art");
                model.transform.rotation=Quaternion.Euler(0,180,0);model.transform.localScale=Vector3.one*70;model.transform.position=new Vector3(0,1.5f,-7);
                Undo.RecordObject(original,"Replace room visual");original.SetActive(false);
            }
            EditorSceneManager.SaveScene(scene);EditorSceneManager.CloseScene(scene,true);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }
    public static MinigameExplanations ExplanationData()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Dialogue"))AssetDatabase.CreateFolder("Assets","Dialogue");
        string path="Assets/Dialogue/MinigameExplanations.asset";
        var data=AssetDatabase.LoadAssetAtPath<MinigameExplanations>(path);
        if(data==null){data=ScriptableObject.CreateInstance<MinigameExplanations>();AssetDatabase.CreateAsset(data,path);}
        var so=new SerializedObject(data);var entries=so.FindProperty("_entries");entries.arraySize=5;
        string text=Section("## Educational completion panels");
        var matches=Regex.Matches(text,@"^[1-5]\. \*\*(.*?) / (.*?) — source:\*\* (.+)\r?\n\s+EN: (.+)\r?\n\s+ES: (.+)",RegexOptions.Multiline);
        if(matches.Count!=5)throw new Exception("Expected five explanation pairs, got "+matches.Count);
        for(int i=0;i<5;i++){var p=entries.GetArrayElementAtIndex(i);var m=matches[i];p.FindPropertyRelative("id").stringValue=GameProgressManager.RequiredIds[i];p.FindPropertyRelative("titleEnglish").stringValue=m.Groups[1].Value.Trim();p.FindPropertyRelative("titleSpanish").stringValue=m.Groups[2].Value.Trim();p.FindPropertyRelative("sourceUrl").stringValue=m.Groups[3].Value.Trim();p.FindPropertyRelative("english").stringValue=m.Groups[4].Value.Trim();p.FindPropertyRelative("spanish").stringValue=m.Groups[5].Value.Trim();}
        so.ApplyModifiedProperties();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();return data;
    }
    public static Canvas NewCanvas(Scene scene,string name)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));SceneManager.MoveGameObjectToScene(go,scene);Undo.RegisterCreatedObjectUndo(go,"Campaign UI");
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(800,600);scaler.matchWidthOrHeight=0;return canvas;
    }
    public static void Rect(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
    {Undo.RecordObject(r,"Campaign layout");r.anchorMin=anchor;r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=position;r.sizeDelta=size;r.localScale=Vector3.one;}
    public static TMPro.TMP_Text Text(Transform parent,string name,float size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TMPro.TextMeshProUGUI));go.transform.SetParent(parent,false);Undo.RegisterCreatedObjectUndo(go,"Campaign text");var t=go.GetComponent<TMPro.TMP_Text>();t.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");t.fontSize=size;t.color=color;t.textWrappingMode=TMPro.TextWrappingModes.Normal;t.raycastTarget=false;return t;
    }
    public static UnityEngine.UI.Button Button(Transform parent,string name,string label)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));go.transform.SetParent(parent,false);Undo.RegisterCreatedObjectUndo(go,"Campaign button");var image=go.GetComponent<UnityEngine.UI.Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI_UX/Rectangle 30.png");image.type=UnityEngine.UI.Image.Type.Sliced;
        var b=go.GetComponent<UnityEngine.UI.Button>();b.targetGraphic=image;var text=Text(go.transform,"Label",18,new Color32(31,46,51,255));text.text=label;text.alignment=TMPro.TextAlignmentOptions.Center;text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=new Vector2(12,6);text.rectTransform.offsetMax=new Vector2(-12,-6);return b;
    }
    public static MinigameExplanationPanel Explanation(Scene scene,ResidentDefinition resident,GameObject panel=null,UnityEngine.UI.Button existingReturn=null,TMPro.TMP_Text existingBody=null)
    {
        if(panel==null)
        {
            var canvas=NewCanvas(scene,"Completion Canvas");panel=new GameObject("Activity Explanation",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image));panel.transform.SetParent(canvas.transform,false);Undo.RegisterCreatedObjectUndo(panel,"Completion panel");
        }
        Rect(panel.GetComponent<RectTransform>(),new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(620,340));
        var image=panel.GetComponent<UnityEngine.UI.Image>();Undo.RecordObject(image,"Completion art");image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI_UX/NPC dialogue box.png");image.color=Color.white;
        var title=Text(panel.transform,"Activity Title",22,new Color32(234,222,200,255));Rect(title.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(28,-14),new Vector2(564,30));
        var body=existingBody!=null?existingBody:Text(panel.transform,"Explanation Text",16,new Color32(234,222,200,255));Undo.RecordObject(body,"Explanation text");body.font=title.font;body.fontSize=16;body.enableAutoSizing=false;body.color=title.color;body.alignment=TMPro.TextAlignmentOptions.TopLeft;body.textWrappingMode=TMPro.TextWrappingModes.Normal;Rect(body.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(28,-50),new Vector2(564,220));
        var next=existingReturn!=null?existingReturn:Button(panel.transform,"Continue","Continue");Rect(next.GetComponent<RectTransform>(),new Vector2(1,0),new Vector2(1,0),new Vector2(-24,12),new Vector2(250,48));
        foreach(var localizer in next.GetComponentsInChildren<DialogueLocalizedText>(true)) { Undo.RecordObject(localizer,"Completion label owner"); localizer.enabled=false; }
        var source=Button(panel.transform,"Read Source","Read source");Rect(source.GetComponent<RectTransform>(),Vector2.zero,Vector2.zero,new Vector2(24,12),new Vector2(250,48));
        var presenter=Undo.AddComponent<MinigameExplanationPanel>(panel);Set(presenter,"_resident",resident);Set(presenter,"_data",ExplanationData());Set(presenter,"_title",title);Set(presenter,"_body",body);Set(presenter,"_continueButton",next);Set(presenter,"_sourceButton",source);
        var so=new SerializedObject(presenter);so.FindProperty("_manageContinue").boolValue=existingReturn==null;so.ApplyModifiedProperties();panel.SetActive(false);return presenter;
    }
    public static DialogueMinigameData ActivityData(string name)
    {
        string section=Section(name=="Adelina"?"## Minigame 4: exact paired conversation":"## Minigame 5: paired conversation");
        var matches=Regex.Matches(section,name=="Adelina"?@"^(\d+)\. (Player|Lili) EN: (.*?) / ES: (.+)$":@"^(\d+)\. (Paco|Player|Compa) EN: (.*?)(?=^\d+\.|^Then record|\z)",name=="Adelina"?RegexOptions.Multiline:RegexOptions.Multiline|RegexOptions.Singleline);
        string path="Assets/Dialogue/"+name+"Minigame.asset";var data=ScriptableObject.CreateInstance<DialogueMinigameData>();AssetDatabase.CreateAsset(data,path);var so=new SerializedObject(data);var beats=so.FindProperty("_beats");beats.arraySize=matches.Count;
        for(int i=0;i<matches.Count;i++)
        {
            var m=matches[i];int number=int.Parse(m.Groups[1].Value);var p=beats.GetArrayElementAtIndex(i);p.FindPropertyRelative("isPlayer").boolValue=m.Groups[2].Value=="Player";p.FindPropertyRelative("atCompa").boolValue=name=="Paco"&&number>=3&&number<=6;
            string english,spanish;
            if(name=="Adelina"){english=m.Groups[3].Value.Trim();spanish=m.Groups[4].Value.Trim();}
            else{string pair=m.Groups[3].Value;var split=Regex.Match(pair,@"ES(?: \([^)]*\))?: ");if(!split.Success)throw new Exception("Missing translated Paco line "+number);english=pair.Substring(0,split.Index).Trim().TrimEnd('/').Trim();spanish=pair.Substring(split.Index+split.Length).Trim();}
            p.FindPropertyRelative("english").stringValue=english;p.FindPropertyRelative("spanish").stringValue=spanish;p.FindPropertyRelative("actionEnglish").stringValue="";p.FindPropertyRelative("actionSpanish").stringValue="";
            if(name=="Paco"&&(number==1||number==6)){p.FindPropertyRelative("actionEnglish").stringValue=number==1?"Speak to Compa":"Return to Paco";p.FindPropertyRelative("actionSpanish").stringValue=number==1?"Hablar con Compa":"Volver con Paco";}
            var choices=p.FindPropertyRelative("choices");choices.arraySize=0;
            if(name=="Adelina"&&number==10)
            {
                var options=Regex.Matches(section,@"^\s+- (.*?) / (.+)$",RegexOptions.Multiline);choices.arraySize=options.Count;
                for(int j=0;j<options.Count;j++){var c=choices.GetArrayElementAtIndex(j);c.FindPropertyRelative("english").stringValue=options[j].Groups[1].Value.Trim();c.FindPropertyRelative("spanish").stringValue=options[j].Groups[2].Value.Trim();}
            }
        }
        so.ApplyModifiedProperties();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();return data;
    }
    public static void SetupActivities()
    {
        foreach(string name in new[]{"Adelina","Paco"})
        {
            string path="Assets/Scenes/"+(name=="Adelina"?"MiniGameFour":"MiniGameFive")+".unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)==null)AssetDatabase.CopyAsset("Assets/Scenes/"+name+"Room.unity",path);
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            var old=Component<DialogueTriggers>(scene,"PlayerButton");var oldSO=new SerializedObject(old);var panel=(GameObject)oldSO.FindProperty("dialogueCanvas").objectReferenceValue;var body=(TMPro.TMP_Text)oldSO.FindProperty("textReferenced").objectReferenceValue;var speaker=(TMPro.TMP_Text)oldSO.FindProperty("_speakerText").objectReferenceValue;var actionText=(TMPro.TMP_Text)oldSO.FindProperty("_actionText").objectReferenceValue;var action=actionText.GetComponentInParent<UnityEngine.UI.Button>(true);var npcVisual=old.gameObject;
            foreach(var root in scene.GetRootGameObjects())foreach(var d in root.GetComponentsInChildren<DialogueTriggers>(true))Undo.DestroyObjectImmediate(d);
            foreach(var root in scene.GetRootGameObjects())foreach(var gate in root.GetComponentsInChildren<ResidentRoomAccess>(true))Undo.DestroyObjectImmediate(gate);
            for(int i=action.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEditor.Events.UnityEventTools.RemovePersistentListener(action.onClick,i);
            var npcButton=npcVisual.GetComponent<UnityEngine.UI.Button>();for(int i=npcButton.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEditor.Events.UnityEventTools.RemovePersistentListener(npcButton.onClick,i);npcButton.interactable=false;npcButton.transition=UnityEngine.UI.Selectable.Transition.None;var npcColors=npcButton.colors;npcColors.disabledColor=Color.white;npcButton.colors=npcColors;
            action.GetComponent<RectTransform>().sizeDelta=new Vector2(340,134);var bubble=body.transform.parent.GetComponent<RectTransform>();bubble.anchoredPosition=new Vector2(-56,-24);bubble.sizeDelta=new Vector2(360,175);body.rectTransform.anchoredPosition=new Vector2(20,-38);body.rectTransform.sizeDelta=new Vector2(320,102);
            var go=new GameObject(name+" Dialogue Activity");SceneManager.MoveGameObjectToScene(go,scene);Undo.RegisterCreatedObjectUndo(go,"Dialogue activity");var controller=Undo.AddComponent<DialogueMinigameController>(go);var resident=Resident(name);
            var choicePanel=new GameObject("Supportive Choices",typeof(RectTransform));choicePanel.transform.SetParent(panel.transform,false);Undo.RegisterCreatedObjectUndo(choicePanel,"Reply choices");Rect(choicePanel.GetComponent<RectTransform>(),new Vector2(1,0),new Vector2(1,0),new Vector2(-24,22),new Vector2(752,100));
            var choices=new UnityEngine.UI.Button[3];for(int i=0;i<3;i++){choices[i]=Button(choicePanel.transform,"Supportive Reply "+(i+1),"");Rect(choices[i].GetComponent<RectTransform>(),Vector2.zero,Vector2.zero,new Vector2(i*254,0),new Vector2(244,100));choices[i].GetComponentInChildren<TMPro.TMP_Text>().fontSize=15;}
            var so=new SerializedObject(controller);so.FindProperty("_resident").objectReferenceValue=resident;so.FindProperty("_data").objectReferenceValue=ActivityData(name);so.FindProperty("_dialoguePanel").objectReferenceValue=panel;so.FindProperty("_speaker").objectReferenceValue=speaker;so.FindProperty("_body").objectReferenceValue=body;so.FindProperty("_advance").objectReferenceValue=action;so.FindProperty("_advanceText").objectReferenceValue=actionText;so.FindProperty("_choicePanel").objectReferenceValue=choicePanel;var ca=so.FindProperty("_choices");ca.arraySize=3;for(int i=0;i<3;i++)ca.GetArrayElementAtIndex(i).objectReferenceValue=choices[i];so.FindProperty("_npcVisual").objectReferenceValue=npcVisual;so.FindProperty("_explanation").objectReferenceValue=Explanation(scene,resident);
            if(name=="Paco")
            {
                var compaVisual=UnityEngine.Object.Instantiate(npcVisual,npcVisual.transform.parent);compaVisual.name="Compa Conversation Visual";Undo.RegisterCreatedObjectUndo(compaVisual,"Compa panel");compaVisual.GetComponent<UnityEngine.UI.Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art Assets/SpriteSheets/companiontransparent.png");so.FindProperty("_compaVisual").objectReferenceValue=compaVisual;
                GameObject model=null;foreach(var root in scene.GetRootGameObjects())if(root.name=="NPCRoomPrototype")model=root;var compaRoom=UnityEngine.Object.Instantiate(model);SceneManager.MoveGameObjectToScene(compaRoom,scene);compaRoom.name="Compa Room Art";Undo.RegisterCreatedObjectUndo(compaRoom,"Compa room panel");so.FindProperty("_npcRoom").objectReferenceValue=model;so.FindProperty("_compaRoom").objectReferenceValue=compaRoom;compaRoom.SetActive(false);compaVisual.SetActive(false);
            }
            so.ApplyModifiedProperties();var access=Undo.AddComponent<ResidentRoomAccess>(go);Set(access,"_resident",resident);var gs=new SerializedObject(access);gs.FindProperty("_isActivity").boolValue=true;gs.ApplyModifiedProperties();panel.SetActive(false);choicePanel.SetActive(false);
            EditorSceneManager.SaveScene(scene);EditorSceneManager.CloseScene(scene,true);
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
    }
    public static void Rsvp(GameObject root)
    {
        foreach(var rsvp in root.GetComponentsInChildren<RsvpScript>(true))
        {
            Undo.RecordObject(rsvp,"RSVP campaign rows");var so=new SerializedObject(rsvp);var names=so.FindProperty("textObjects");var images=so.FindProperty("foodImages");var ids=so.FindProperty("minigameIds");var residents=so.FindProperty("_residents");ids.arraySize=names.arraySize;residents.arraySize=names.arraySize;
            for(int i=0;i<names.arraySize;i++)
            {
                var text=names.GetArrayElementAtIndex(i).objectReferenceValue as TMPro.TMP_Text;if(text==null)continue;
                string name=text.name; if(name=="Devin")name="Adelina";if(name=="Agnes")name="Paco";
                var resident=Resident(name);residents.GetArrayElementAtIndex(i).objectReferenceValue=resident;ids.GetArrayElementAtIndex(i).stringValue=resident!=null?resident.Id:"";
                if(resident!=null){Undo.RecordObject(text,"Resident RSVP name");text.text=resident.DisplayName;text.gameObject.name=name;if(i<images.arraySize&&images.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image image){Undo.RecordObject(image,"Resident food");image.sprite=resident.FoodSprite;image.preserveAspect=true;image.gameObject.name=name+"Food";}}
            }
            so.ApplyModifiedProperties();
            if(root.GetComponentInChildren<PotluckJoinButton>(true)==null)
            {
                var button=Button(rsvp.transform,"JoinPotluckButton","Join the potluck");Rect(button.GetComponent<RectTransform>(),new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,12),new Vector2(250,54));var le=Undo.AddComponent<UnityEngine.UI.LayoutElement>(button.gameObject);le.ignoreLayout=true;
                var join=Undo.AddComponent<PotluckJoinButton>(rsvp.gameObject);Set(join,"joinButton",button.gameObject);UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick,join.JoinPotluck);
                var localized=Undo.AddComponent<DialogueLocalizedText>(button.GetComponentInChildren<TMPro.TMP_Text>().gameObject);var ls=new SerializedObject(localized);ls.FindProperty("_englishText").stringValue="Join the potluck";ls.FindProperty("_spanishText").stringValue="Ir a la comida compartida";ls.ApplyModifiedProperties();
            }
        }
        foreach(var join in root.GetComponentsInChildren<PotluckJoinButton>(true)){Undo.RecordObject(join,"All five residents");var so=new SerializedObject(join);var ids=so.FindProperty("requiredIds");ids.arraySize=5;for(int i=0;i<5;i++)ids.GetArrayElementAtIndex(i).stringValue=GameProgressManager.RequiredIds[i];so.ApplyModifiedProperties();}
        foreach(var park in root.GetComponentsInChildren<PotluckManager>(true)){Undo.RecordObject(park,"Park readiness");var so=new SerializedObject(park);var ids=so.FindProperty("requiredIds");ids.arraySize=5;for(int i=0;i<5;i++)ids.GetArrayElementAtIndex(i).stringValue=GameProgressManager.RequiredIds[i];so.FindProperty("autoStartEnding").boolValue=false;so.FindProperty("testAllInvited").boolValue=false;so.ApplyModifiedProperties();}
    }
    public static void SetupRsvp()
    {
        foreach(var path in new[]{"Assets/Prefabs/RsvpUI.prefab","Assets/Prefabs/RsvpUI 1.prefab"})
        {var root=PrefabUtility.LoadPrefabContents(path);Rsvp(root);PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);}
        foreach(var path in new[]{"LobbyScene","NPCInteractionScene","ElenaRoom","JamiiRoom","AdelinaRoom","PacoRoom","MiniGameFour","MiniGameFive","MiniGameThree","BubblePopMinigameScene","RSVP","PotluckParkScene"})
        {
            string p="Assets/Scenes/"+path+".unity";var scene=SceneManager.GetSceneByPath(p);bool opened=!scene.IsValid()||!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(p,OpenSceneMode.Additive);
            foreach(var root in scene.GetRootGameObjects())Rsvp(root);
            EditorSceneManager.SaveScene(scene);if(opened)EditorSceneManager.CloseScene(scene,true);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }
    private static Bounds BoundsOf(GameObject obj)
    {var renderers=obj.GetComponentsInChildren<Renderer>(true);var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;}
}
