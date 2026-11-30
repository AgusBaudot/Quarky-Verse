using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ShaderSceneFader : MonoBehaviour
{
    public static ShaderSceneFader Instance { get; private set; }

    [Header("UI & Material del Shader")]
    [SerializeField] private Image _fadeImage;
    [SerializeField, Tooltip("Arrastrá acá el Material que usa UI/QuantumIrisTransition")]
    private Material _customShaderMaterial;

    [Header("Propiedades de UI/QuantumIrisTransition")]
    [SerializeField] private string _progressProperty = "_Progress";
    [SerializeField] private string _aspectProperty = "_Aspect";

    [Header("Tiempos de Transición")]
    [SerializeField] private float _closeDuration = 0.85f;
    [SerializeField] private float _openDuration = 0.85f;
    [SerializeField] private bool _openPortalAfterLoad = true;

    private Material _runtimeMaterial;
    private int _progressID;
    private int _aspectID;
    private bool _isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _progressID = Shader.PropertyToID(_progressProperty);
        _aspectID = Shader.PropertyToID(_aspectProperty);

        if (_fadeImage != null)
        {
            // Asegura que i.color.a en el shader sea 1 (si está en 0 oculta todo el efecto)
            _fadeImage.color = Color.white;
            _fadeImage.raycastTarget = false;
            _fadeImage.enabled = true;

            Material sourceMat = _customShaderMaterial != null ? _customShaderMaterial : _fadeImage.material;
            if (sourceMat != null)
            {
                _runtimeMaterial = new Material(sourceMat);
                _fadeImage.material = _runtimeMaterial;
            }
            else
            {
                Debug.LogError("[ShaderSceneFader] Falta asignar el Material con el shader UI/QuantumIrisTransition.", this);
            }
        }
        else
        {
            Debug.LogError("[ShaderSceneFader] Falta asignar la Image en _fadeImage.", this);
        }

        UpdateAspectRatio();
        SetProgress(0f); // 0 = Open
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    public void FadeAndLoadScene(string sceneName)
    {
        if (_isTransitioning) return;
        StartCoroutine(ClosePortalAndLoadRoutine(sceneName));
    }

    private IEnumerator ClosePortalAndLoadRoutine(string sceneName)
    {
        _isTransitioning = true;
        UpdateAspectRatio();

        if (_fadeImage != null)
        {
            _fadeImage.enabled = true;
            _fadeImage.raycastTarget = true;
        }

        // Cierra el portal (0 -> 1)
        yield return StartCoroutine(AnimateProgressRoutine(0f, 1f, _closeDuration));

        Time.timeScale = 1f;
        if (SceneNavigationSystem.Instance != null)
            SceneNavigationSystem.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!_isTransitioning) return;

        UpdateAspectRatio();

        if (_openPortalAfterLoad)
        {
            StartCoroutine(OpenPortalAndFinishRoutine());
        }
        else
        {
            SetProgress(0f);
            if (_fadeImage != null) _fadeImage.raycastTarget = false;
            _isTransitioning = false;
        }
    }

    private IEnumerator OpenPortalAndFinishRoutine()
    {
        // Abre el portal ya dentro de la escena nueva (1 -> 0)
        yield return StartCoroutine(AnimateProgressRoutine(1f, 0f, _openDuration));

        if (_fadeImage != null) _fadeImage.raycastTarget = false;
        _isTransitioning = false;
    }

    private IEnumerator AnimateProgressRoutine(float from, float to, float duration)
    {
        float elapsed = 0f;
        SetProgress(from);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);
            SetProgress(Mathf.Lerp(from, to, smoothT));
            yield return null;
        }

        SetProgress(to);
    }

    private void UpdateAspectRatio()
    {
        if (_runtimeMaterial != null && _runtimeMaterial.HasProperty(_aspectID) && Screen.height > 0)
        {
            _runtimeMaterial.SetFloat(_aspectID, (float)Screen.width / Screen.height);
        }
    }

    private void SetProgress(float value)
    {
        if (_runtimeMaterial != null && _runtimeMaterial.HasProperty(_progressID))
        {
            _runtimeMaterial.SetFloat(_progressID, value);
        }
    }
}