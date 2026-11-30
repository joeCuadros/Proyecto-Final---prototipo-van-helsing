
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Level3GameResult : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerStats player;
    [SerializeField] private CastleLeverManager leverManager;
    [SerializeField] private UIManager uiManager;

    private bool gameEnded;

    private void Start()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerStats>();

        if (leverManager == null)
            leverManager =
                FindFirstObjectByType<CastleLeverManager>();

        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();

        if (player != null)
            player.HealthChanged += OnHealthChanged;
    }

    private void Update()
    {
        if (gameEnded || player == null)
            return;

        // Respaldo por si el sistema general de
        // GameOver no esta registrado.
        if (player.CurrentHealth <= 0)
            FinishGame(false);
    }

    private void OnHealthChanged(int health, int maximum)
    {
        if (health <= 0)
            FinishGame(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (gameEnded || leverManager == null)
            return;

        if (!leverManager.IsGateOpen)
            return;

        PlayerStats enteringPlayer =
            other.GetComponentInParent<PlayerStats>();

        if (enteringPlayer == null ||
            enteringPlayer != player)
        {
            return;
        }

        FinishGame(true);
    }

    private void FinishGame(bool victory)
    {
        if (gameEnded)
            return;

        gameEnded = true;

        Debug.Log(
            victory
                ? "NIVEL 3 COMPLETADO: VICTORIA"
                : "NIVEL 3 TERMINADO: GAME OVER"
        );

        if (SystemManager.Instance != null)
        {
            if (victory) SystemManager.Instance.Victory();
            else SystemManager.Instance.GameOver();
            return;
        }

        // Respaldo para una escena de prueba sin SystemManager.
        Time.timeScale = 0f;

        PlayerInput input =
            player != null
                ? player.GetComponent<PlayerInput>()
                : null;

        if (input != null)
        {
            input.SwitchCurrentActionMap("System");
        }

        if (uiManager != null)
        {
            if (victory)
                uiManager.RenderVictory();
            else
                uiManager.RenderGameOver();
        }
        else
        {
            Debug.LogError(
                "No se asigno UIManager al resultado del nivel."
            );
        }
    }

    public void RestartLevel()
    {
        if (SystemManager.Instance != null)
        {
            SystemManager.Instance.RestartScene();
            return;
        }
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void OnDisable()
    {
        if (player != null)
            player.HealthChanged -= OnHealthChanged;
    }
}
