using UnityEngine;

public class MainMenu : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip menuMusic;

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject levelPanel;

    private void Start()
    {
        if (AudioManager.Instance != null && menuMusic != null)
        {
            AudioManager.Instance.PlayBGM(menuMusic);
        }

        mainPanel.SetActive(true);
        levelPanel.SetActive(false);
        VHStartupScreen.Show(mainPanel);
    }

    public void PlayGame()
    {
        if (SystemManager.Instance != null) SystemManager.Instance.StartStory();
    }

    public void ShowLevels()
    {
        mainPanel.SetActive(false);
        levelPanel.SetActive(true);
    }

    public void ShowMainMenu()
    {
        mainPanel.SetActive(true);
        levelPanel.SetActive(false);
    }

    public void LoadLevel(int sceneIndex)
    {
        if (SystemManager.Instance != null) SystemManager.Instance.LoadChapter(sceneIndex, true);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
