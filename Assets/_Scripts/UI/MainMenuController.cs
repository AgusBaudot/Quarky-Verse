using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string _newGameScene = "Section_One";
    [SerializeField] private string _continueScene = "Section_One";

    [Header("Buttons")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _optionsButton;
    [SerializeField] private Button _creditsButton;
    [SerializeField] private Button _quitButton;

    [Header("Panels & Modals (Opcional)")]
    [SerializeField] private GameObject _mainMenuPanel;
    [SerializeField] private GameObject _newGameModal;
    [SerializeField] private GameObject _quitModal;
    [SerializeField] private GameObject _optionsPanel;
    [SerializeField] private GameObject _creditsPanel;

    [Header("Transition (Opcional)")]
    [SerializeField] private ShaderSceneFader _screenFader;

    private void Start()
    {
        if (_continueButton != null)
        {
            _continueButton.onClick.AddListener(ContinueGame);
            _continueButton.interactable = CheckForGlobalSave();
        }

        if (_newGameButton != null)
            _newGameButton.onClick.AddListener(OnNewGameClicked);

        if (_optionsButton != null)
            _optionsButton.onClick.AddListener(() => OpenPanel(_optionsPanel));

        if (_creditsButton != null)
            _creditsButton.onClick.AddListener(() => OpenPanel(_creditsPanel));

        if (_quitButton != null)
            _quitButton.onClick.AddListener(OnQuitClicked);

        ShowMainMenu();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ShowMainMenu();
        }
    }

    private void OnNewGameClicked()
    {
        if (_newGameModal != null)
            OpenPanel(_newGameModal);
        else
            ConfirmNewGame();
    }

    private void OnQuitClicked()
    {
        if (_quitModal != null)
            OpenPanel(_quitModal);
        else
            ConfirmQuit();
    }

    public void ContinueGame()
    {
        if (_screenFader != null)
            _screenFader.FadeAndLoadScene(_continueScene);
        else
            SceneNavigationSystem.Instance.LoadScene(_continueScene);
    }

    public void ConfirmNewGame()
    {
        if (_screenFader != null)
            _screenFader.FadeAndLoadScene(_newGameScene);
        else
            SceneNavigationSystem.Instance.LoadScene(_newGameScene);
    }

    public void ConfirmQuit()
    {
        SceneNavigationSystem.Instance.QuitGame();
    }

    public void ShowMainMenu()
    {
        if (_newGameModal != null) _newGameModal.SetActive(false);
        if (_quitModal != null) _quitModal.SetActive(false);
        if (_optionsPanel != null) _optionsPanel.SetActive(false);
        if (_creditsPanel != null) _creditsPanel.SetActive(false);
        if (_mainMenuPanel != null) _mainMenuPanel.SetActive(true);
    }

    private void OpenPanel(GameObject panel)
    {
        if (panel == null) return;

        if (_mainMenuPanel != null) _mainMenuPanel.SetActive(false);
        panel.SetActive(true);
    }

    private bool CheckForGlobalSave()
    {
        return false;
    }
}