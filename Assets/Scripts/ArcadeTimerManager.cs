using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public class ArcadeTimerManager : MonoBehaviour
{
    public static ArcadeTimerManager Instance { get; private set; }

    [Header("Configurações do Timer (Modo Arcade)")]
    [Tooltip("Tempo inicial da partida em segundos")]
    [SerializeField] public float initialTime = 60f;

    [Tooltip("Segundos adicionados ao relógio ao encaçapar uma bola alvo (+4s)")]
    [SerializeField] public float timeBonusOnScore = 4f;

    [Tooltip("Segundos subtraídos do relógio ao cometer falta com a bola branca (-5s)")]
    [SerializeField] public float timePenaltyOnFoul = 5f;

    [Tooltip("Limiar em segundos para ativar urgência visual (cor vermelha + pulso)")]
    [SerializeField] public float urgencyThreshold = 10f;

    [Header("HUD do Relógio")]
    [Tooltip("Texto principal do relógio no topo da HUD (Txt_Timer)")]
    [SerializeField] public TextMeshProUGUI timerText;

    [Tooltip("Texto curto de feedback (+4s / -5s) ao lado do relógio")]
    [SerializeField] public TextMeshProUGUI timeFeedbackText;

    [Tooltip("Escala máxima do pulso quando faltar 10s ou menos")]
    [SerializeField] public float urgencyPulseScale = 1.16f;

    [Tooltip("Velocidade do pulso de urgência")]
    [SerializeField] public float urgencyPulseSpeed = 7f;

    [Header("Tela de Game Over (GameOverPanel)")]
    [Tooltip("Painel completo de Fim de Jogo (desativado por padrão)")]
    [SerializeField] public GameObject gameOverPanel;

    [Tooltip("Texto que exibe a Pontuação Final no GameOverPanel")]
    [SerializeField] public TextMeshProUGUI finalScoreText;

    [Tooltip("Texto que exibe o Recorde (High Score) no GameOverPanel")]
    [SerializeField] public TextMeshProUGUI highScoreText;

    [Tooltip("Botão JOGAR NOVAMENTE do GameOverPanel")]
    [SerializeField] public Button btnRestart;

    [Tooltip("Botão MENU PRINCIPAL do GameOverPanel")]
    [SerializeField] public Button btnMainMenu;

    [Header("Menu de Pausa (PausePanel - Tecla ESC)")]
    [Tooltip("Painel de Pausa (desativado por padrão)")]
    [SerializeField] public GameObject pausePanel;

    [Tooltip("Botão CONTINUAR do PausePanel")]
    [SerializeField] public Button btnResume;

    [Tooltip("Botão MENU PRINCIPAL do PausePanel")]
    [SerializeField] public Button btnPauseMainMenu;

    [Tooltip("Botão SAIR DO JOGO do PausePanel")]
    [SerializeField] public Button btnPauseQuit;

    private const string HighScorePrefsKey = "BillBilliard_HighScore";

    private float currentTime;
    private bool isGameOver;
    private bool isPaused;
    private Vector3 timerBaseScale = Vector3.one;
    private Coroutine feedbackCoroutine;

    public float CurrentTime => currentTime;
    public bool IsGameOver => isGameOver;
    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        currentTime = initialTime;
        isGameOver = false;
        isPaused = false;

        EnsureValidEventSystem();
        BindAllButtons();

        if (timerText != null)
        {
            timerBaseScale = timerText.rectTransform.localScale;
            if (timerBaseScale.sqrMagnitude < 0.01f)
                timerBaseScale = Vector3.one;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (timeFeedbackText != null)
        {
            timeFeedbackText.text = "";
            timeFeedbackText.alpha = 0f;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        BindAllButtons();
        SetGameplayInputActive(true);
        UpdateTimerDisplay();
    }

    private void EnsureValidEventSystem()
    {
        EventSystem es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            es = esGO.AddComponent<EventSystem>();
        }

#if ENABLE_INPUT_SYSTEM
        StandaloneInputModule legacyMod = es.GetComponent<StandaloneInputModule>();
        if (legacyMod != null)
        {
            Destroy(legacyMod);
        }
        if (es.GetComponent<InputSystemUIInputModule>() == null)
        {
            es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
#endif
    }

    private void BindAllButtons()
    {
        if (gameOverPanel != null)
        {
            if (btnRestart == null)
            {
                Transform t = gameOverPanel.transform.Find("Btn_JogarNovamente");
                if (t != null) btnRestart = t.GetComponent<Button>();
            }
            if (btnMainMenu == null)
            {
                Transform t = gameOverPanel.transform.Find("Btn_MenuPrincipal");
                if (t != null) btnMainMenu = t.GetComponent<Button>();
            }
        }

        if (pausePanel != null)
        {
            if (btnResume == null)
            {
                Transform t = pausePanel.transform.Find("Btn_Continuar");
                if (t != null) btnResume = t.GetComponent<Button>();
            }
            if (btnPauseMainMenu == null)
            {
                Transform t = pausePanel.transform.Find("Btn_PauseMenuPrincipal");
                if (t != null) btnPauseMainMenu = t.GetComponent<Button>();
            }
            if (btnPauseQuit == null)
            {
                Transform t = pausePanel.transform.Find("Btn_PauseSair");
                if (t != null) btnPauseQuit = t.GetComponent<Button>();
            }
        }

        if (btnRestart != null)
        {
            btnRestart.onClick.RemoveListener(RestartGame);
            btnRestart.onClick.AddListener(RestartGame);
        }

        if (btnMainMenu != null)
        {
            btnMainMenu.onClick.RemoveListener(ReturnToMainMenu);
            btnMainMenu.onClick.AddListener(ReturnToMainMenu);
        }

        if (btnResume != null)
        {
            btnResume.onClick.RemoveListener(ResumeGame);
            btnResume.onClick.AddListener(ResumeGame);
        }

        if (btnPauseMainMenu != null)
        {
            btnPauseMainMenu.onClick.RemoveListener(ReturnToMainMenu);
            btnPauseMainMenu.onClick.AddListener(ReturnToMainMenu);
        }

        if (btnPauseQuit != null)
        {
            btnPauseQuit.onClick.RemoveListener(QuitGame);
            btnPauseQuit.onClick.AddListener(QuitGame);
        }
    }

    private bool WasEscapePressedThisFrame()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            pressed = true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            pressed = true;
        }
#endif
        return pressed;
    }

    private void Update()
    {
        // Se o GameOverPanel já estiver ativo, bloqueia o ESC e mantém o cursor livre
        if (isGameOver || (gameOverPanel != null && gameOverPanel.activeSelf))
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            return;
        }

        // Alterna o PausePanel ao pressionar Escape
        if (WasEscapePressedThisFrame())
        {
            TogglePause();
            return;
        }

        if (isPaused)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            return;
        }

        currentTime -= Time.deltaTime;
        if (currentTime <= 0f)
        {
            currentTime = 0f;
            UpdateTimerDisplay();
            TriggerGameOver();
            return;
        }

        UpdateTimerDisplay();
    }

    public void TogglePause()
    {
        if (isGameOver || (gameOverPanel != null && gameOverPanel.activeSelf))
            return;

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isGameOver || isPaused)
            return;

        isPaused = true;
        BindAllButtons();

        SetGameplayInputActive(false);

        if (GameFeelController.Instance != null)
        {
            GameFeelController.Instance.DesiredBaseTimeScale = 0f;
        }
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        if (isGameOver)
            return;

        isPaused = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (GameFeelController.Instance != null)
        {
            GameFeelController.Instance.DesiredBaseTimeScale = 1f;
        }
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        SetGameplayInputActive(true);
    }

    private void SetGameplayInputActive(bool active)
    {
        BallPhysicsController playerBall = Object.FindAnyObjectByType<BallPhysicsController>();
        if (playerBall != null)
            playerBall.enabled = active;

        AimTrajectory aim = Object.FindAnyObjectByType<AimTrajectory>();
        if (aim != null)
            aim.enabled = active;

#if ENABLE_INPUT_SYSTEM
        PlayerInput pi = Object.FindAnyObjectByType<PlayerInput>();
        if (pi != null)
            pi.enabled = active;
#endif

        StarterAssetsInputs inputs = Object.FindAnyObjectByType<StarterAssetsInputs>();
        if (inputs != null)
        {
            inputs.cursorLocked = active;
            inputs.cursorInputForLook = active;
            if (!active)
            {
                inputs.look = Vector2.zero;
                inputs.move = Vector2.zero;
                inputs.jump = false;
                inputs.sprint = false;
            }
        }

        if (active)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void AddScoreTimeBonus()
    {
        if (isGameOver)
            return;

        currentTime += timeBonusOnScore;
        UpdateTimerDisplay();
        ShowTimeFeedback($"+{timeBonusOnScore:0}s", new Color(1f, 0.702f, 0f, 1f));
    }

    public void ApplyFoulTimePenalty()
    {
        if (isGameOver)
            return;

        currentTime = Mathf.Max(0f, currentTime - timePenaltyOnFoul);
        UpdateTimerDisplay();
        ShowTimeFeedback($"-{timePenaltyOnFoul:0}s", new Color(1f, 0.23f, 0.19f, 1f));

        if (currentTime <= 0f)
        {
            TriggerGameOver();
        }
    }

    private void UpdateTimerDisplay()
    {
        if (timerText == null)
            return;

        if (currentTime <= urgencyThreshold)
        {
            timerText.text = currentTime.ToString("00.0", CultureInfo.InvariantCulture);
            timerText.color = new Color(1f, 0.22f, 0.22f, 1f);

            float pulse = (Mathf.Sin(Time.unscaledTime * urgencyPulseSpeed) + 1f) * 0.5f;
            float scaleFactor = Mathf.Lerp(1f, urgencyPulseScale, pulse);
            timerText.rectTransform.localScale = timerBaseScale * scaleFactor;
        }
        else
        {
            int totalSeconds = Mathf.CeilToInt(currentTime);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            timerText.color = Color.white;
            timerText.rectTransform.localScale = timerBaseScale;
        }
    }

    private void ShowTimeFeedback(string message, Color color)
    {
        if (timeFeedbackText == null)
            return;

        if (feedbackCoroutine != null)
        {
            StopCoroutine(feedbackCoroutine);
        }
        feedbackCoroutine = StartCoroutine(TimeFeedbackRoutine(message, color));
    }

    private IEnumerator TimeFeedbackRoutine(string message, Color color)
    {
        timeFeedbackText.text = message;
        timeFeedbackText.color = color;
        timeFeedbackText.alpha = 1f;

        RectTransform rt = timeFeedbackText.rectTransform;
        Vector3 baseScale = Vector3.one;
        rt.localScale = baseScale * 1.25f;

        float popTime = 0.15f;
        float t = 0f;
        while (t < popTime)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.Lerp(baseScale * 1.25f, baseScale, t / popTime);
            yield return null;
        }
        rt.localScale = baseScale;

        yield return new WaitForSecondsRealtime(0.45f);

        float fadeDuration = 0.45f;
        float f = 0f;
        while (f < fadeDuration)
        {
            f += Time.unscaledDeltaTime;
            timeFeedbackText.alpha = Mathf.Lerp(1f, 0f, f / fadeDuration);
            yield return null;
        }

        timeFeedbackText.alpha = 0f;
        feedbackCoroutine = null;
    }

    public void TriggerGameOver()
    {
        if (isGameOver)
            return;

        isGameOver = true;
        isPaused = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        SetGameplayInputActive(false);

        if (GameFeelController.Instance != null)
        {
            GameFeelController.Instance.DesiredBaseTimeScale = 0f;
        }
        Time.timeScale = 0f;

        int finalScore = ScoreManager.Instance != null ? ScoreManager.Instance.pontuacaoAtual : 0;
        int highScore = PlayerPrefs.GetInt(HighScorePrefsKey, 0);
        if (finalScore > highScore)
        {
            highScore = finalScore;
            PlayerPrefs.SetInt(HighScorePrefsKey, highScore);
            PlayerPrefs.Save();
        }

        if (finalScoreText != null)
        {
            finalScoreText.text = $"<color=#FFFFFF>PONTUAÇÃO FINAL: </color><color=#FFE600>{finalScore}</color>";
        }

        if (highScoreText != null)
        {
            highScoreText.text = $"<color=#FFFFFF>RECORDE: </color><color=#FFB300>{highScore}</color>";
        }

        BindAllButtons();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    public void RestartGame()
    {
        isPaused = false;
        isGameOver = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        isPaused = false;
        isGameOver = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Debug.Log("O jogo fechou!");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
