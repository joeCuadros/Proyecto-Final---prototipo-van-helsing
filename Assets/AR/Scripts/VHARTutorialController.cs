using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Controles del grimorio AR. Los botones se enlazan en runtime porque
// UnityEvent.AddListener durante la creacion de una escena en el editor
// NO persiste al guardar la escena.
public class VHARTutorialController : MonoBehaviour
{
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private GameObject mapModePanel;
    [SerializeField] private Image tutorialImage;
    [SerializeField] private Sprite[] tutorialPages;
    [SerializeField] private TMP_Text pageCounter;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    private Button openMapButton;
    private Button backToTutorialButton;
    private int page;

    private void Awake()
    {
        // Los botones Anterior y Siguiente ya estan serializados en la escena.
        // Se recuperan por nombre si falta alguna referencia.
        if (!previousButton)
            previousButton = FindButton("TutorialPanel/Controles/Btn_Anterior");
        if (!nextButton)
            nextButton = FindButton("TutorialPanel/Controles/Btn_Siguiente");

        openMapButton = FindButton("TutorialPanel/Controles/Btn_VER_MAPA_AR");
        backToTutorialButton = FindButton("ModoMapaAR/Btn_VOLVER_AL_TUTORIAL");

        // Unity no guarda AddListener hechos por el script editor original.
        // Al hacerlo aqui, funcionan tanto en el Editor como en Android.
        if (previousButton) previousButton.onClick.AddListener(Previous);
        else Debug.LogWarning("[Grimorio AR] Falta boton Anterior", this);
        if (nextButton) nextButton.onClick.AddListener(Next);
        else Debug.LogWarning("[Grimorio AR] Falta boton Siguiente", this);
        if (openMapButton) openMapButton.onClick.AddListener(ShowARMap);
        else Debug.LogWarning("[Grimorio AR] Falta boton VER MAPA AR", this);
        if (backToTutorialButton) backToTutorialButton.onClick.AddListener(ShowTutorial);
        else Debug.LogWarning("[Grimorio AR] Falta boton VOLVER AL TUTORIAL", this);
    }

    private Button FindButton(string path)
    {
        Transform item = transform.Find(path);
        return item ? item.GetComponent<Button>() : null;
    }

    private void Start()
    {
        if (tutorialPages == null || tutorialPages.Length != 6)
            Debug.LogWarning("[Grimorio AR] Se esperaban 6 sprites; revisa el componente VHARTutorialController.", this);
        ShowPage(0);
    }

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
