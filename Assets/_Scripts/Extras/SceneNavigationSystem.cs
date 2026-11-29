using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigationSystem : MonoBehaviour
{
    private static SceneNavigationSystem _instance;
    public static SceneNavigationSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SceneNavigationSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("[SceneNavigationSystem]");
                    _instance = go.AddComponent<SceneNavigationSystem>();
                }
            }
            return _instance;
        }
    }

    [SerializeField] private ScreenFader _fader;
    private bool _isLoading;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        if (_fader == null)
            _fader = GetComponentInChildren<ScreenFader>();
    }

    public void LoadScene(string sceneName)
    {
        if (_isLoading) return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("[SceneNavigationSystem] El nombre de la escena está vacío.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneNavigationSystem] La escena '{sceneName}' no está agregada en File -> Build Settings.");
            return;
        }

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        _isLoading = true;
        Time.timeScale = 1f;

        if (_fader != null)
            yield return _fader.FadeOut();

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            yield return null;
        }

        if (_fader != null)
            yield return _fader.FadeIn();

        _isLoading = false;
    }
}