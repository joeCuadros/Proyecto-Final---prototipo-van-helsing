using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SystemManager : MonoBehaviour
{
    public static SystemManager Instance { get; private set; }
    private bool isPaused = false;
    private bool isGameEnded = true;

    [Header("Audio")]
    public AudioClip gameOverClip;
    private PlayerInput playerInput;
    private Dictionary<int, string> sceneRoutes = new Dictionary<int, string>()
    {
        { 0, "MainMenu" },
        { 1, "Nivel 1" }, //Level_01
        { 2, "Nivel 2" }, //Level_02
        { 3, "Nivel 3" }, //Level_03
    };
    public int currentSceneKey { get; private set; } = 0;
    [System.Serializable]
    private class LevelStats
    {
        public float tiempo_usado;
        public int vidas_perdidas;
        public int intento;
    }

    private Dictionary<string, LevelStats> levelStats = new Dictionary<string, LevelStats>()
    {
        { "Nivel 1", new LevelStats() },
        { "Nivel 2", new LevelStats() },
        { "Nivel 3", new LevelStats() }
    };
    private PlayerStats playerStats;
    private string currentLevelName;
    private float currentLevelTime;
    private int initialHealth;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (!isGameEnded && currentSceneKey != 0 && Time.timeScale > 0f)
        {
            currentLevelTime += Time.deltaTime;
        }

        if (UIManager.Instance != null)
        {
            float totalTime = currentLevelTime;
            int totalAttempts = 0;

            foreach (LevelStats stats in levelStats.Values)
            {
                totalTime += stats.tiempo_usado;
                totalAttempts += stats.intento;
            }

            UIManager.Instance.UpdateGameStats(totalTime, totalAttempts);
        }
    }

    public void LoadScene(int sceneKey, bool reset = false)
    {
        LoadSceneInternal(sceneKey, reset, null);
    }

    public void StartStory()
    {
        LoadSceneInternal(1, true, "CUT_00_IntroRescate");
    }

    private void LoadSceneInternal(int sceneKey, bool reset, string narrativeScene)
    {
        if (sceneRoutes.TryGetValue(sceneKey, out string exactSceneName))
        {
            string destination = string.IsNullOrEmpty(narrativeScene) ? exactSceneName : narrativeScene;
            if (!Application.CanStreamedLevelBeLoaded(destination))
            {
                Debug.LogError("[VH Story] Scene not enabled: " + destination);
                return;
            }
            if (reset)
            {
                foreach (LevelStats stats in levelStats.Values)
                {
                    stats.tiempo_usado = 0f;
                    stats.vidas_perdidas = 0;
                    stats.intento = 0;
                }
            }

            Time.timeScale = 1f;
            isPaused = false;
            currentSceneKey = sceneKey;
            isGameEnded = true;
            currentLevelTime = 0f;

            if (playerInput != null)
            {
                playerInput.SwitchCurrentActionMap("System");
                playerInput = null;
                playerStats = null;
            }

            if (!string.IsNullOrEmpty(narrativeScene) && AudioManager.Instance != null)
            {
                AudioManager.Instance.StopBGM();
                AudioManager.Instance.StopLoopSFX();
            }
            SceneManager.LoadScene(destination);
        }
    }

    public void NextScene()
    {
        string activeScene = SceneManager.GetActiveScene().name;

        switch (activeScene)
        {
            case "Nivel 1":
                currentSceneKey = 1;
                break;

            case "Nivel 2":
                currentSceneKey = 2;
                break;

            case "Nivel 3":
                currentSceneKey = 3;
                break;
        }

        if (levelStats.TryGetValue(activeScene, out LevelStats stats))
        {
            stats.tiempo_usado = currentLevelTime;

            if (playerStats != null)
                stats.vidas_perdidas = Mathf.Max(
                    0, initialHealth - playerStats.CurrentHealth
                );
        }

        switch (activeScene)
        {
            case "Nivel 1":
                LoadSceneInternal(2, false, "CUT_01_EntreRescateYTorre");
                break;

            case "Nivel 2":
                LoadSceneInternal(3, false, "CUT_02_PapelMagicoEscape");
                break;

            case "Nivel 3":
                LoadSceneInternal(0, false, "CUT_03_FinalEscape");
                break;

            default:
                Debug.LogWarning("Escena no reconocida: " + activeScene);
                break;
        }
    }

    public void RestartScene()
    {
        LoadScene(currentSceneKey);
    }
    public void InitScene()
    {
        LoadScene(0);
    }

    public void RegisterPlayer(PlayerInput nuevoPlayerInput, PlayerStats nuevoPlayerStats)
    {
        Debug.Log("[DEBUG] registrar nuevo player");

        playerInput = nuevoPlayerInput;
        playerStats = nuevoPlayerStats;
        isGameEnded = false;

        if (currentSceneKey == 0) return;

        currentLevelName = SceneManager.GetActiveScene().name;

        if (!levelStats.ContainsKey(currentLevelName)) levelStats[currentLevelName] = new LevelStats();

        LevelStats stats = levelStats[currentLevelName];
        stats.intento++;

        initialHealth = playerStats.CurrentHealth;
        stats.tiempo_usado = 0f;
        stats.vidas_perdidas = 0;

        currentLevelTime = 0f;
    }

    public void TogglePause()
    {
        if (isGameEnded || playerInput == null) return; // si esta termino no hacer nada

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        playerInput.SwitchCurrentActionMap(isPaused ? "System" : "Player");
        if (UIManager.Instance != null) UIManager.Instance.RenderPause(isPaused);
    }

    public void GameOver()
    {
        if (playerInput == null) return;
        if (isGameEnded) return;
        isGameEnded = true;
        Time.timeScale = 0f;
        playerInput.SwitchCurrentActionMap("System");
        if (UIManager.Instance != null) UIManager.Instance.RenderGameOver();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopLoopSFX();
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.PlaySFX(gameOverClip);
        }
    }

    public void Victory()
    {
        if (playerInput == null) return;
        isGameEnded = true;
        Time.timeScale = 0f;
        playerInput.SwitchCurrentActionMap("System");
        if (UIManager.Instance != null)  UIManager.Instance.RenderVictory();
    }

    // eventos externos 
    void OnPause(InputValue value)
    {
        Debug.Log("[DEBUG] intentar pausar");
        if (value.isPressed)
        {
            TogglePause();
        }
    }

    private void HandleException(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception)
        {
            Debug.LogWarning("Se captur� una excepci�n: " + condition);
        }
    }
}