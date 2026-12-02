using System.Collections;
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
    private const float EscapeFadeDuration = 1.45f;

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
            enteringPlayer != player || enteringPlayer.CurrentHealth <= 0)
        {
            return;
        }

        FinishGame(true);
    }

    private void FinishGame(bool victory)
    {
        if (gameEnded)
            return;

        if (victory && SystemManager.Instance && !SystemManager.Instance.BeginEscape()) return;
        gameEnded = true;

        if (victory) StartCoroutine(FadeAtTheGate());
        else ShowResult(false);
    }

    private IEnumerator FadeAtTheGate()
    {
        Time.timeScale = 0f;
        if (player.TryGetComponent<PlayerAnimation>(out var animation)) animation.enabled = false;
        var body = player.GetComponent<SpriteRenderer>();
        if (body)
        {
            Color original = body.color;
            for (float time = 0f; time < EscapeFadeDuration; time += Time.unscaledDeltaTime)
            {
                Color color = original;
                color.a = original.a * (1f - Mathf.SmoothStep(0f, 1f, time / EscapeFadeDuration));
                body.color = color;
                yield return null;
            }
            body.color = new Color(original.r, original.g, original.b, 0f);
        }
        yield return new WaitForSecondsRealtime(.14f);

        var victorySound = Resources.Load<AudioClip>("Cinematics/Audio/Music_VictorySoft");
        if (victorySound)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.PlayOneShot(victorySound, .82f);
        }
        ShowResult(true);
    }

    private void ShowResult(bool victory)
    {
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
