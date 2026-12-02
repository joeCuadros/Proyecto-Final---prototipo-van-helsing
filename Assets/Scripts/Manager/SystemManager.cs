using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SystemManager : MonoBehaviour
{
    public static SystemManager Instance { get; private set; }
    private bool isPaused = false;
    private bool isGameEnded = true;
    private bool escapeInProgress;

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
    private static readonly string[] chapterIntros =
    {
        "CUT_00_IntroRescate",
        "CUT_01_EntreRescateYTorre",
        "CUT_02_PapelMagicoEscape"
    };
    private Coroutine defeatReveal;
    public int currentSceneKey { get; private set; } = 0;
    [System.Serializable]
    private class LevelStats
    {
        public float tiempo_usado;
        public float vidas_perdidas;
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

        if (UIManager.Instance && currentSceneKey != 0 &&
            levelStats.TryGetValue(currentLevelName ?? string.Empty, out LevelStats level))
            UIManager.Instance.UpdateGameStats(level.tiempo_usado + currentLevelTime, level.intento);
    }

    public void LoadScene(int sceneKey, bool reset = false)
    {
        LoadSceneInternal(sceneKey, reset, null);
    }

    public void StartStory()
    {
        LoadChapter(1, true);
    }

    public void LoadChapter(int chapter, bool reset = false)
    {
        if (chapter < 1 || chapter > chapterIntros.Length) return;
        LoadSceneInternal(chapter, reset, chapterIntros[chapter - 1]);
    }

    private int ActiveChapter()
    {
        string scene = SceneManager.GetActiveScene().name;
        for (int chapter = 1; chapter <= chapterIntros.Length; chapter++)
            if (sceneRoutes[chapter] == scene) return chapter;
        return 0;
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
            if (defeatReveal != null)
            {
                StopCoroutine(defeatReveal);
                defeatReveal = null;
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
            escapeInProgress = false;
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
        int chapter = ActiveChapter();
        if (chapter == 0) return;

        if (chapter < chapterIntros.Length)
            LoadChapter(chapter + 1);
        else
            LoadSceneInternal(0, false, "CUT_03_FinalEscape");
    }

    private void StoreAttemptStats()
    {
        if (!levelStats.TryGetValue(SceneManager.GetActiveScene().name, out LevelStats stats)) return;
        stats.tiempo_usado += currentLevelTime;
        currentLevelTime = 0f;
        if (playerStats != null)
            stats.vidas_perdidas += Mathf.Max(0, initialHealth - playerStats.CurrentHealth) /
                (float)playerStats.HealthUnitsPerHeart;
    }

    public void RestartScene()
    {
        int chapter = ActiveChapter();
        if (chapter == 0) return;

        if (isGameEnded) LoadChapter(chapter);
        else
        {
            StoreAttemptStats();
            LoadScene(chapter);
        }
    }

    private IEnumerator ShowDefeatAfterHeartDrain()
    {
        yield return new WaitForSecondsRealtime(VHHealthFeedback.DrainDuration + .12f);
        defeatReveal = null;
        if (UIManager.Instance) UIManager.Instance.RenderGameOver();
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

        currentSceneKey = ActiveChapter();
        if (currentSceneKey == 0) return;

        currentLevelName = SceneManager.GetActiveScene().name;

        if (!levelStats.ContainsKey(currentLevelName)) levelStats[currentLevelName] = new LevelStats();

        LevelStats stats = levelStats[currentLevelName];
        stats.intento++;

        initialHealth = playerStats.CurrentHealth;
        currentLevelTime = 0f;
    }

    public void TogglePause()
    {
        if (isGameEnded || escapeInProgress || playerInput == null) return;

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        playerInput.SwitchCurrentActionMap(isPaused ? "System" : "Player");
        if (UIManager.Instance != null) UIManager.Instance.RenderPause(isPaused);
    }

    public void GameOver()
    {
        if (playerInput == null) return;
        if (isGameEnded || escapeInProgress) return;
        isGameEnded = true;
        Time.timeScale = 0f;
        playerInput.SwitchCurrentActionMap("System");
        bool showLastHeart = playerStats && playerStats.CurrentHealth == 0 &&
            UIManager.Instance && UIManager.Instance.heartsContainer;
        if (!showLastHeart && UIManager.Instance) UIManager.Instance.RenderGameOver();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopLoopSFX();
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.PlaySFX(gameOverClip, currentSceneKey == 2 ? .24f : 1f);
        }

        StoreAttemptStats();
        if (showLastHeart) defeatReveal = StartCoroutine(ShowDefeatAfterHeartDrain());
    }

    internal bool BeginEscape()
    {
        if (isGameEnded || isPaused || escapeInProgress || playerInput == null) return false;
        escapeInProgress = true;
        Time.timeScale = 0f;
        playerInput.SwitchCurrentActionMap("System");
        if (AudioManager.Instance) AudioManager.Instance.StopLoopSFX();
        return true;
    }

    public void Victory()
    {
        if (playerInput == null || isGameEnded) return;
        escapeInProgress = false;
        isGameEnded = true;
        Time.timeScale = 0f;
        playerInput.SwitchCurrentActionMap("System");
        StoreAttemptStats();
        if (!UIManager.Instance) return;
        if (!levelStats.TryGetValue(currentLevelName ?? string.Empty, out LevelStats result))
        {
            UIManager.Instance.RenderVictory();
            return;
        }

        var rescue = CivilRescueManager.Instance;
        var tower = LevelManager.Instance;
        var levers = FindFirstObjectByType<CastleLeverManager>();
        string objective = currentSceneKey switch
        {
            1 when rescue => $"Civiles rescatados  {rescue.Rescued}/{rescue.Total}",
            2 when tower => $"Enemigos abatidos  {tower.DefeatedCount}   ·   Pergamino recuperado",
            3 when levers => $"Palancas activadas  {levers.ActivatedCount}/{levers.TotalLevers}",
            _ => $"Corazones perdidos  {result.vidas_perdidas:0.#}"
        };
        UIManager.Instance.RenderVictorySummary(result.tiempo_usado, result.intento, objective);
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
