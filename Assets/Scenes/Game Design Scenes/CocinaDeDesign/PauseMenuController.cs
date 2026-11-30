using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private GameObject _pausePanel;
    [SerializeField, Tooltip("Opcional: panel de confirmación para Salir o Volver al Menú")]
    private GameObject _confirmQuitPanel;

    [Header("Botones Principales")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _mainMenuButton;
    [SerializeField] private Button _quitButton;
    [SerializeField, Tooltip("Opcional: botón X rojo de cerrar pausa")]
    private Button _closeIconButton;

    [Header("Botones Modal Confirmación (Opcional)")]
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;

    [Header("Referencias de Juego")]
    [SerializeField] private CharacterSwapManager _characterSwapManager;
    [SerializeField, Tooltip("Arrastrá acá el panel/canvas del cómic que se desactiva al terminar")]
    private GameObject _comicCanvasRoot;

    [Header("Configuración")]
    [SerializeField] private KeyCode _pauseKey = KeyCode.Escape;
    [SerializeField] private string _mainMenuScene = "MainMenu";
    [SerializeField] private bool _lockCursorOnGameplayStart = true;
    [SerializeField, Tooltip("Mantiene el mouse oculto y bloqueado también mientras pasa la historieta")]
    private bool _lockCursorDuringComic = true;

    public bool IsPaused { get; private set; }

    private Coroutine _cursorLockRoutine;

    private void Start()
    {
        if (_resumeButton != null)
        {
            _resumeButton.onClick.AddListener(() => { PlayUISound("UI_Click"); ResumeGame(); });
            ConfigureButtonHover(_resumeButton);
        }

        if (_closeIconButton != null)
        {
            _closeIconButton.onClick.AddListener(() => { PlayUISound("UI_Click"); ResumeGame(); });
            ConfigureButtonHover(_closeIconButton);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick.AddListener(() => { PlayUISound("UI_Click"); ReturnToMainMenu(); });
            ConfigureButtonHover(_mainMenuButton);
        }

        if (_quitButton != null)
        {
            _quitButton.onClick.AddListener(() => { PlayUISound("UI_Click"); OnQuitClicked(); });
            ConfigureButtonHover(_quitButton);
        }

        if (_confirmYesButton != null)
        {
            _confirmYesButton.onClick.AddListener(() => { PlayUISound("UI_Click"); ConfirmQuitGame(); });
            ConfigureButtonHover(_confirmYesButton);
        }

        if (_confirmNoButton != null)
        {
            _confirmNoButton.onClick.AddListener(() => { PlayUISound("UI_Click"); CloseConfirmModal(); });
            ConfigureButtonHover(_confirmNoButton);
        }

        IsPaused = false;
        if (_pausePanel != null) _pausePanel.SetActive(false);
        if (_confirmQuitPanel != null) _confirmQuitPanel.SetActive(false);

        if (ShouldLockCursorNow())
        {
            LockCursorSafely();
        }
    }

    private void Update()
    {
        if (IsComicPlaying()) return;

        if (Input.GetKeyDown(_pauseKey))
        {
            if (IsPaused && _confirmQuitPanel != null && _confirmQuitPanel.activeSelf)
            {
                PlayUISound("UI_Click");
                CloseConfirmModal();
                return;
            }

            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    private void LateUpdate()
    {
        if (ShouldLockCursorNow() && _cursorLockRoutine == null)
        {
            if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
            {
                SetGameplayCursorState(locked: true);
            }
        }
    }

    private bool ShouldLockCursorNow()
    {
        if (IsPaused || !_lockCursorOnGameplayStart) return false;
        if (IsComicPlaying() && !_lockCursorDuringComic) return false;
        return true;
    }

    public void PauseGame()
    {
        if (IsPaused) return;
        IsPaused = true;

        if (_cursorLockRoutine != null)
        {
            StopCoroutine(_cursorLockRoutine);
            _cursorLockRoutine = null;
        }

        Time.timeScale = 0f;

        if (_characterSwapManager != null)
            _characterSwapManager.SetControlsLocked(true);

        if (_confirmQuitPanel != null) _confirmQuitPanel.SetActive(false);
        if (_pausePanel != null) _pausePanel.SetActive(true);

        SetGameplayCursorState(locked: false);
        PlayUISound("Pause_Open");

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;
        IsPaused = false;

        if (_confirmQuitPanel != null) _confirmQuitPanel.SetActive(false);
        if (_pausePanel != null) _pausePanel.SetActive(false);

        if (_characterSwapManager != null)
            _characterSwapManager.SetControlsLocked(false);

        Time.timeScale = 1f;
        LockCursorSafely();
        PlayUISound("Pause_Close");

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void PlayUISound(string id)
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlaySound(id);
    }

    private void LockCursorSafely()
    {
        SetGameplayCursorState(locked: true);

        if (_cursorLockRoutine != null)
            StopCoroutine(_cursorLockRoutine);

        _cursorLockRoutine = StartCoroutine(RelockNextFrameRoutine());
    }

    private IEnumerator RelockNextFrameRoutine()
    {
        yield return null;
        if (ShouldLockCursorNow())
        {
            SetGameplayCursorState(locked: true);
        }
        _cursorLockRoutine = null;
    }

    public void ReturnToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SetGameplayCursorState(locked: false);
        StarCollectible.ResetStarCounter();

        if (SceneNavigationSystem.Instance != null)
            SceneNavigationSystem.Instance.LoadScene(_mainMenuScene);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(_mainMenuScene);
    }

    private void OnQuitClicked()
    {
        if (_confirmQuitPanel != null)
        {
            if (_pausePanel != null) _pausePanel.SetActive(false);
            _confirmQuitPanel.SetActive(true);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
        else
        {
            ConfirmQuitGame();
        }
    }

    private void CloseConfirmModal()
    {
        if (_confirmQuitPanel != null) _confirmQuitPanel.SetActive(false);
        if (_pausePanel != null) _pausePanel.SetActive(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void ConfirmQuitGame()
    {
        Time.timeScale = 1f;

        if (SceneNavigationSystem.Instance != null)
            SceneNavigationSystem.Instance.QuitGame();
        else
            Application.Quit();
    }

    private void SetGameplayCursorState(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private bool IsComicPlaying()
    {
        return _comicCanvasRoot != null && _comicCanvasRoot.activeInHierarchy;
    }

    private void ConfigureButtonHover(Button button)
    {
        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter
        };
        entry.callback.AddListener(_ =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        });
        trigger.triggers.Add(entry);
    }

    private void OnDestroy()
    {
        if (IsPaused)
        {
            Time.timeScale = 1f;
            SetGameplayCursorState(locked: false);
        }
    }
}