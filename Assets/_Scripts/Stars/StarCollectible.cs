using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class StarCollectible : MonoBehaviour
{
    public static event Action<int> OnStarCollected;
    public static int TotalStarsCollected { get; private set; }

    [Header("Referencias")]
    [SerializeField] private CheckpointManager _checkpointManager;
    [SerializeField] private CharacterSwapManager _characterSwapManager;
    [SerializeField] private ScreenTransitionController _transitionController;
    [SerializeField] private string _playerTag = "Player";

    [Header("Fin de Nivel (6 Estrellas)")]
    [SerializeField] private int _starsToComplete = 6;
    [SerializeField] private string _mainMenuScene = "MainMenu";
    [SerializeField, Tooltip("Pequeña pausa antes de volver al MainMenu para ver la 6ta estrella encenderse en el HUD")]
    private float _menuReturnDelay = 1f;

    [Header("Comportamiento")]
    [SerializeField, Tooltip("Tiempo en segundos antes de iniciar la transición de regreso al Checkpoint Central")]
    private float _returnDelay = 0.25f;
    [SerializeField, Tooltip("Si está activo, borra el último checkpoint intermedio al volver al central")]
    private bool _resetActiveCheckpoint = true;
    [SerializeField, Tooltip("Si está activo, restaura la vida al agarrar la estrella")]
    private bool _resetHealthOnReturn = true;

    [Header("Eventos (Opcional: sonido, partículas, UI)")]
    [SerializeField] private UnityEvent _onCollected;

    private bool _isCollected;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isCollected) return;
        if (!IsQuarky(other)) return;

        _isCollected = true;
        TotalStarsCollected++;

        _onCollected?.Invoke();
        OnStarCollected?.Invoke(TotalStarsCollected);

        Debug.Log($"Estrella recogida: {name}. Total: {TotalStarsCollected}/{_starsToComplete}");

        if (TotalStarsCollected >= _starsToComplete)
        {
            StartCoroutine(CompleteLevelRoutine());
            return;
        }

        StartCoroutine(CollectAndTransitionRoutine());
    }

    private IEnumerator CompleteLevelRoutine()
    {
        HideVisualsAndCollider();

        if (_characterSwapManager != null)
            _characterSwapManager.SetControlsLocked(true);

        if (_menuReturnDelay > 0f)
            yield return new WaitForSeconds(_menuReturnDelay);

        ScreenTransitionController transition = GetTransitionController();
        if (transition != null)
        {
            yield return transition.CloseScreen();
        }

        ResetStarCounter();
        SceneNavigationSystem.Instance.LoadScene(_mainMenuScene);
        Destroy(gameObject);
    }

    private IEnumerator CollectAndTransitionRoutine()
    {
        HideVisualsAndCollider();

        if (_characterSwapManager != null)
            _characterSwapManager.SetControlsLocked(true);

        if (_returnDelay > 0f)
            yield return new WaitForSeconds(_returnDelay);

        ScreenTransitionController transition = GetTransitionController();
        if (transition != null)
        {
            yield return transition.PlayTransition(
                onScreenClosed: TeleportPlayerToCentral,
                onTransitionFinished: () =>
                {
                    if (_characterSwapManager != null)
                        _characterSwapManager.SetControlsLocked(false);
                }
            );
        }
        else
        {
            TeleportPlayerToCentral();
            if (_characterSwapManager != null)
                _characterSwapManager.SetControlsLocked(false);
        }

        Destroy(gameObject);
    }

    private void TeleportPlayerToCentral()
    {
        if (_checkpointManager != null)
        {
            _checkpointManager.ReturnToCentralCheckpoint(_resetActiveCheckpoint, _resetHealthOnReturn);
        }
        else
        {
            Debug.LogWarning($"StarCollectible ({name}): falta asignar CheckpointManager en el Inspector.", this);
        }
    }

    private ScreenTransitionController GetTransitionController()
    {
        return _transitionController != null ? _transitionController : ScreenTransitionController.Instance;
    }

    private void HideVisualsAndCollider()
    {
        GetComponent<Collider>().enabled = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
    }

    private bool IsQuarky(Collider other)
    {
        if (_characterSwapManager != null)
        {
            return _characterSwapManager.IsQuarkyCollider(other);
        }

        // Fallback por tag si no se asignó CharacterSwapManager (asegurate de que Shrodri no tenga tag "Player")
        if (other.CompareTag(_playerTag)) return true;
        if (other.transform.root != null && other.transform.root.CompareTag(_playerTag)) return true;
        return false;
    }

    public static void ResetStarCounter()
    {
        TotalStarsCollected = 0;
    }
}