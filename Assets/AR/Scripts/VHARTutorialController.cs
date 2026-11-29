using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Controla las 6 pantallas del tutorial sin depender del juego 2D.
public class VHARTutorialController : MonoBehaviour
{
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private GameObject mapModePanel;
    [SerializeField] private Image tutorialImage;
    [SerializeField] private Sprite[] tutorialPages;
    [SerializeField] private TMP_Text pageCounter;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    private int page;

    private void Start() { ShowPage(0); }
    public void Next() { ShowPage(page + 1); }
    public void Previous() { ShowPage(page - 1); }
    public void ShowARMap()
    {
        if (tutorialPanel) tutorialPanel.SetActive(false);
        if (mapModePanel) mapModePanel.SetActive(true);
    }
    public void ShowTutorial()
    {
        if (mapModePanel) mapModePanel.SetActive(false);
        if (tutorialPanel) tutorialPanel.SetActive(true);
        ShowPage(page);
    }
    private void ShowPage(int index)
    {
        if (tutorialPages == null || tutorialPages.Length == 0) return;
        page = Mathf.Clamp(index, 0, tutorialPages.Length - 1);
        if (tutorialImage) tutorialImage.sprite = tutorialPages[page];
        if (pageCounter) pageCounter.text = (page + 1) + " / " + tutorialPages.Length;
        if (previousButton) previousButton.interactable = page > 0;
        if (nextButton) nextButton.interactable = page < tutorialPages.Length - 1;
    }
}
