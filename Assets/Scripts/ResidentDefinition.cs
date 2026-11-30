using UnityEngine;

[CreateAssetMenu(menuName = "Compa/Resident")]
public class ResidentDefinition : ScriptableObject
{
    [SerializeField] private string _id;
    [SerializeField] private int _activityDay;
    [SerializeField] private string _roomScene;
    [SerializeField] private string _gameScene;
    [SerializeField] private string _nameEnglish;
    [SerializeField] private string _nameSpanish;
    [SerializeField] private string _foodEnglish;
    [SerializeField] private string _foodSpanish;
    [SerializeField] private Sprite _npcSprite;
    [SerializeField] private Sprite _foodSprite;
    public string Id => _id;
    public int ActivityDay => _activityDay;
    public string RoomScene => _roomScene;
    public string GameScene => _gameScene;
    public Sprite NpcSprite => _npcSprite;
    public Sprite FoodSprite => _foodSprite;
    public string DisplayName => DialogueLanguage.Select(_nameEnglish, _nameSpanish);
    public string FoodName => DialogueLanguage.Select(_foodEnglish, _foodSpanish);
}
