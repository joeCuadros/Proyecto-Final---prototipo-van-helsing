using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    public enum ModalType { Pause, GameOver, Victory }

    [Header("Configuración de Vida UI")]
    public Transform heartsContainer;     // Tu contenedor vacío
    public Sprite heartFullSprite;
    public Sprite heartBrokenSprite;
    public Sprite shieldSprite;
    public Image staminaBarFill;

    [Header("Configuración de Armas UI")]
    public Color colorSeleccionado = new Color(0.8f, 0.8f, 0.2f, 1f);
    public Color colorNormal = new Color(0.2f, 0.2f, 0.2f, 0.8f);
    public Transform armor1; 
    public Transform armor2;
    public Transform armor3; 
    public Transform armor4;

    [Header("Pantalla Universal (Pausa/Victoria/GameOver)")]
    public GameObject modalPanel;
    public GameObject modalHUD;
    public TextMeshProUGUI modalTitle;
    public TextMeshProUGUI totalEnemiesText;

    [Header("Botones de Acción")]
    public GameObject resumeButton;         // Boton "Continuar"
    public GameObject restartButton;        // Boton "Reiniciar"
    public GameObject nextLevelButton;      // Boton "Siguiente Nivel"
    public GameObject menuButton;           // Boton "Salir al Menú"
    private GameObject quitButton;
    private bool isProcessing = false;

    [Header("Estadísticas de partida")]
    public TextMeshProUGUI totalTimeText;
    public TextMeshProUGUI totalAttemptsText;
    private VHGothicHUD gothic;
    private bool usesStatCaptions;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    private void Start()
    {
        if (modalHUD != null) modalHUD.SetActive(true);
        if (modalPanel != null) modalPanel.SetActive(false);

        string scene = SceneManager.GetActiveScene().name;
        int chapter = scene == "Nivel 1" ? 1 : scene == "Nivel 2" ? 2 : scene == "Nivel 3" ? 3 : 0;
        if (chapter == 0 || !modalHUD) return;
        var combat = FindFirstObjectByType<PlayerCombat>();
        StyleChapter(chapter);
        if (combat)
            RefreshWeaponsUI(combat.currentWeapon, combat.hasDagger, combat.woodenStakes,
                combat.silverBullets, combat.holyWaterFlasks);
        if (chapter == 1) return;
        if (!combat) return;
        if (armor1) armor1.gameObject.SetActive(chapter == 2);
        if (armor2) armor2.gameObject.SetActive(false);
        if (armor3) armor3.gameObject.SetActive(false);
        if (armor4) armor4.gameObject.SetActive(chapter == 3);
        var arrow = Resources.LoadAll<Sprite>("N1/UI/Arrow");
        if (arrow.Length == 0) return;
        modalHUD.AddComponent<Nivel1HUD>().Initialize(Camera.main, combat, System.Array.Empty<Civilian>(),
            FindObjectsByType<AIBase>(FindObjectsSortMode.None), arrow[0], chapter);
    }

    private void StyleChapter(int chapter)
    {
        gothic = gameObject.AddComponent<VHGothicHUD>();
        Transform hudRoot = modalHUD.transform;
        usesStatCaptions = gothic.StyleStats(hudRoot, totalAttemptsText, totalTimeText);
        if (modalPanel)
        {
            quitButton = new GameObject("Salir del juego", typeof(RectTransform), typeof(Image), typeof(Button));
            quitButton.transform.SetParent(modalPanel.transform, false);
            var quit = quitButton.GetComponent<Button>();
            quit.targetGraphic = quitButton.GetComponent<Image>();
            quit.onClick.AddListener(OnClickQuitGame);
        }
        VHGothicHUD.StyleModal(modalPanel, modalTitle,
            (resumeButton, "Continuar"), (restartButton, "Reiniciar"), (nextLevelButton, "Siguiente nivel"),
            (menuButton, "Volver al menú"), (quitButton, "Salir del juego"));
        StyleWeapon(armor1, false);
        StyleWeapon(armor2, true);
        StyleWeapon(armor3, true);
        StyleWeapon(armor4, true);

        if (chapter == 1 && CivilRescueManager.Instance)
        {
            var rescue = CivilRescueManager.Instance;
            VHGothicHUD.StyleObjectives(hudRoot, rescue.objectiveText, rescue.rescuedText, rescue.lostText, totalEnemiesText);
        }
        else if (chapter == 3)
        {
            var escape = FindFirstObjectByType<Level3HUD>();
            if (escape) escape.StyleObjectives(hudRoot);
        }
        else
        {
            VHGothicHUD.StyleObjectives(hudRoot, totalEnemiesText);
        }
    }

    private static void StyleWeapon(Transform slot, bool hasCount)
    {
        if (!slot) return;
        VHGothicHUD.StyleWeapon(slot, slot.Find("Fondo")?.GetComponent<Image>(),
            slot.Find("image")?.GetComponent<Image>(), slot.Find("Text (TMP)")?.GetComponent<TMP_Text>(), hasCount);
    }

    // Funciones generales del sistema de niveles
    public void RenderGameOver()
    {
        ShowModal(ModalType.GameOver);
    }
    public void RenderVictory()
    {
        ShowModal(ModalType.Victory);
    }
    public void RenderVictorySummary(float time, int attempts, string objective)
    {
        RenderVictory();
        if (!modalPanel || !modalTitle) return;

        var card = new GameObject("Resumen del nivel", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(modalTitle.transform, false);
        var background = card.GetComponent<Image>();
        background.color = new Color(.09f, .075f, .10f, .96f);
        background.raycastTarget = false;
        var border = card.GetComponent<Outline>();
        border.effectColor = new Color(.78f, .58f, .31f, .85f);
        border.effectDistance = new Vector2(1f, -1f);
        var rect = (RectTransform)card.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -12f);
        rect.sizeDelta = new Vector2(455f, 94f);

        var labelObject = new GameObject("Resultados", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(rect, false);
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(10f, 6f);
        label.rectTransform.offsetMax = new Vector2(-10f, -6f);
        label.font = modalTitle.font;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = $"<color=#FFD18A>TIEMPO  {FormatLevelTime(time)}   ·   INTENTOS  {attempts}</color>\n{objective}";
    }

    private static string FormatLevelTime(float time) =>
        $"{Mathf.FloorToInt(time / 60f):00}:{Mathf.FloorToInt(time % 60f):00}";

    public void RenderPause(bool isPaused)
    {
        if (isPaused)
        {
            ShowModal(ModalType.Pause);
        }
        else
        {
            if (modalPanel != null) modalPanel.SetActive(false);
            if (modalHUD != null) modalHUD.SetActive(true);
        }
    }
    private void ShowModal(ModalType type)
    {
        if (modalPanel == null) return;
        if (modalHUD != null) modalHUD.SetActive(false);
        modalPanel.SetActive(true);
        if (resumeButton) resumeButton.SetActive(type == ModalType.Pause);
        if (restartButton) restartButton.SetActive(type != ModalType.Victory);
        if (nextLevelButton) nextLevelButton.SetActive(type == ModalType.Victory);
        if (menuButton) menuButton.SetActive(true);
        if (quitButton) quitButton.SetActive(true);
        if (gothic) VHGothicHUD.LayoutModal(resumeButton, restartButton, nextLevelButton, menuButton, quitButton);

        switch (type)
        {
            case ModalType.Pause:
                modalTitle.text = "PAUSA";
                modalTitle.color = gothic ? VHGothicHUD.Ivory : Color.white;

                break;

            case ModalType.GameOver:
                modalTitle.text = "DERROTA";
                modalTitle.color = gothic ? new Color(1f, .48f, .51f) : Color.red;

                break;

            case ModalType.Victory:
                modalTitle.text = "¡NIVEL COMPLETADO!";
                modalTitle.color = gothic ? VHGothicHUD.Gold : Color.yellow;

                break;
        }
    }

    // Funciones de stats jugador
    public void ChangeStamina(float currentStamina, float maxStamina)
    {
        if (staminaBarFill != null && maxStamina > 0f)
        {
            staminaBarFill.fillAmount = currentStamina / maxStamina;
        }
    }
    private VHHealthFeedback healthFeedback;

    public void UpdateHealthUI(int currentHealth, int maxHealth, bool hasShield)
    {
        if (!heartsContainer) return;
        if (!healthFeedback) healthFeedback = gameObject.AddComponent<VHHealthFeedback>();
        healthFeedback.Show(heartsContainer, heartFullSprite, heartBrokenSprite, shieldSprite,
            currentHealth, maxHealth, hasShield);
    }

    public void UpdateGameStats(float levelTime, int attempts)
    {
        if (totalTimeText) totalTimeText.SetText(FormatLevelTime(levelTime));
        if (totalAttemptsText)
            totalAttemptsText.SetText(usesStatCaptions ? "{0}" : attempts == 1 ? "{0} intento" : "{0} intentos", attempts);
    }

    private Transform AmmoSlot(WeaponType type) => type == WeaponType.WoodenStake ? armor2 : armor3;

    public Sprite AmmoIcon(WeaponType type)
    {
        Transform slot = AmmoSlot(type);
        return slot ? slot.Find("image")?.GetComponent<Image>()?.sprite : null;
    }

    public void AnimateAmmoPickup(WeaponType type, int amount)
    {
        Transform slot = AmmoSlot(type);
        if (gothic && slot)
            gothic.AnimateAmmo(slot, slot.Find("Text (TMP)")?.GetComponent<TMP_Text>(), amount);
    }
    // Armas
    public void RefreshWeaponsUI(WeaponType activeWeapon, bool hasDagger, int stakes, int bullets, int holyWater)
    {
        UpdateSlot(armor1, activeWeapon == WeaponType.Dagger, hasDagger, -1); // 1. DAGA 
        UpdateSlot(armor2, activeWeapon == WeaponType.WoodenStake, stakes > 0, stakes); // 2. ESTACAS
        UpdateSlot(armor3, activeWeapon == WeaponType.SilverBullet, bullets > 0, bullets); // 3. BALAS DE PLATA
        UpdateSlot(armor4, activeWeapon == WeaponType.HolyWater, holyWater > 0, holyWater); // 4. AGUA BENDITA
    }
    private void UpdateSlot(Transform armorParent, bool isSelected, bool isAvailable, int ammoCount)
    {
        if (armorParent == null) return;

        // Extrae los componentes
        Image fondoDestacado = armorParent.Find("Fondo").GetComponent<Image>();
        Image iconoArma = armorParent.Find("image").GetComponent<Image>();
        TextMeshProUGUI textoMunicion = armorParent.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();

        if (gothic)
        {
            fondoDestacado.color = isSelected ? Color.white : VHGothicHUD.FrameNormal;
            if (fondoDestacado.TryGetComponent<Outline>(out var border)) border.enabled = isSelected;
            iconoArma.color = isAvailable ? Color.white : new Color(.62f, .48f, .53f);
            textoMunicion.color = ammoCount == 0 ? new Color(1f, .62f, .64f) : VHGothicHUD.Ivory;
            textoMunicion.text = ammoCount < 0 ? "" : ammoCount.ToString();
            return;
        }

        Color colorFondoActual = isSelected ? colorSeleccionado : colorNormal;
        fondoDestacado.color = colorFondoActual;

        Color colorOpuestoTexto = new Color(1f - colorFondoActual.r, 1f - colorFondoActual.g, 1f - colorFondoActual.b, 1f);

        if (isAvailable)
        {
            iconoArma.color = Color.white; // Icono normal
            textoMunicion.color = colorOpuestoTexto; // El texto toma el color contrario al fondo
            textoMunicion.text = (ammoCount == -1) ? "" : ammoCount.ToString();
        }
        else
        {
            iconoArma.color = Color.red; // Solo el icono se pone rojo
            textoMunicion.text = ""; // Quitamos la "X", lo dejamos completamente vacío
        }
    }
    // Enemigos 
    public void UpdateEnemyCounters(Dictionary<string, LevelManager.EnemyCountData> enemyData, int totalAlive)
    {
        if (totalEnemiesText != null) totalEnemiesText.SetText("Enemigos  <color=#FFD18A>{0}</color>", totalAlive);
        Debug.Log($"Total de enemigos vivos en la arena: {totalAlive}");

        foreach (var entry in enemyData)
        {
            string enemyType = entry.Key;
            int total = entry.Value.cantidad_total;
            int vivos = entry.Value.cantidad_viva;

            Debug.Log($"UI -> {enemyType} | Total aparecidos: {total} | Vivos actualmente: {vivos}");
        }
    }
    // Evento de botones
    public void OnClickResume()
    {
        if (SystemManager.Instance != null) SystemManager.Instance.TogglePause();
    }

    public void OnClickRestart()
    {
        if (isProcessing) return;
        isProcessing = true; 
        
        if (SystemManager.Instance != null) SystemManager.Instance.RestartScene();
    }


    public void OnClickNextLevel()
    {
        if (isProcessing || SystemManager.Instance == null) return;
        isProcessing = true;
        SystemManager.Instance.NextScene();
    }

    public void OnClickMainMenu()
    {
        if (isProcessing) return;
        isProcessing = true;

        if (SystemManager.Instance != null) SystemManager.Instance.InitScene();
    }

    private void OnClickQuitGame()
    {
        if (isProcessing) return;
        isProcessing = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
