using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ScreenTransitionController : MonoBehaviour
{
    public static ScreenTransitionController Instance { get; private set; }

    [Header("Referencias UI")]
    [SerializeField] private Image _transitionImage;
    [SerializeField] private Material _transitionMaterial;

    [Header("Tiempos")]
    [SerializeField] private float _closeDuration = 0.45f;
    [SerializeField] private float _holdBlackDuration = 0.15f;
    [SerializeField] private float _openDuration = 0.45f;

    private static readonly int ProgressProp = Shader.PropertyToID("_Progress");
    private static readonly int AspectProp = Shader.PropertyToID("_Aspect");

    private Material _runtimeMaterial;
    private Coroutine _activeRoutine;

    private void Awake()
    {
        Instance = this;

        if (_transitionImage != null && _transitionMaterial != null)
        {
            _runtimeMaterial = new Material(_transitionMaterial);
            _transitionImage.material = _runtimeMaterial;
            SetProgress(0f);
            _transitionImage.raycastTarget = false;
        }
    }

    public Coroutine PlayTransition(Action onScreenClosed, Action onTransitionFinished = null)
    {
        if (_activeRoutine != null)
            StopCoroutine(_activeRoutine);

        _activeRoutine = StartCoroutine(TransitionRoutine(onScreenClosed, onTransitionFinished));
        return _activeRoutine;
    }

    public Coroutine CloseScreen(Action onClosed = null)
    {
        if (_activeRoutine != null)
            StopCoroutine(_activeRoutine);

        _activeRoutine = StartCoroutine(FadeProgressRoutine(0f, 1f, _closeDuration, onClosed));
        return _activeRoutine;
    }

    private IEnumerator TransitionRoutine(Action onScreenClosed, Action onTransitionFinished)
    {
        if (_transitionImage != null) _transitionImage.raycastTarget = true;

        // 1. Cerrar pantalla
        yield return FadeProgressRoutine(0f, 1f, _closeDuration, null);

        // 2. Ejecutar teletransporte en negro
        onScreenClosed?.Invoke();

        if (_holdBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(_holdBlackDuration);

        // 3. Abrir pantalla
        yield return FadeProgressRoutine(1f, 0f, _openDuration, null);

        if (_transitionImage != null) _transitionImage.raycastTarget = false;
        _activeRoutine = null;
        onTransitionFinished?.Invoke();
    }

    private IEnumerator FadeProgressRoutine(float from, float to, float duration, Action onComplete)
    {
        if (_runtimeMaterial == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        UpdateAspect();
        float elapsed = 0f;
        SetProgress(from);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            SetProgress(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetProgress(to);
        onComplete?.Invoke();
    }

    private void SetProgress(float value)
    {
        if (_runtimeMaterial != null)
            _runtimeMaterial.SetFloat(ProgressProp, value);
    }

    private void UpdateAspect()
    {
        if (_runtimeMaterial != null && Screen.height > 0)
            _runtimeMaterial.SetFloat(AspectProp, (float)Screen.width / Screen.height);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_runtimeMaterial != null) Destroy(_runtimeMaterial);
    }
}