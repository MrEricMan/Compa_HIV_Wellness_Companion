
using UnityEngine;
using UnityEngine.UI;

public class PageController : MonoBehaviour
{

    [Header("UI References")]
    public Button originalButton;
    public Button[] allOriginalButtons;

    public GameObject pageObject;
    public GameObject closeButtonHide;
    public Button closeButton;

    private void Start()
    {
        pageObject.SetActive(false);

        originalButton.onClick.AddListener(ShowPage);
        closeButton.onClick.AddListener(HidePage);
    }

    private void ShowPage()
    {
        foreach (Button button in allOriginalButtons)
        {
            button.gameObject.SetActive(false);
        }

        closeButtonHide.SetActive(false);
        pageObject.SetActive(true);
    }

    private void HidePage()
    {
        pageObject.SetActive(false);
        closeButtonHide.SetActive(true);

        foreach (Button button in allOriginalButtons)
        {
            button.gameObject.SetActive(true);
        }
    }
}
