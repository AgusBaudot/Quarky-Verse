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
    [SerializeField] private string _playerTag = "Player";

    [Header("Fin de Nivel (6 Estrellas)")]
    [SerializeField] private int _starsToComplete = 6;
    [SerializeField] private string _mainMenuScene = "Main Menu";
    [SerializeField, Tooltip("Pequeña pausa antes de volver al MainMenu para ver la 6ta estrella encenderse en el HUD")]
    private float _menuReturnDelay = 1f;

    [Header("Comportamiento")]
    [SerializeField, Tooltip("Tiempo en segundos antes de teletransportarte al Checkpoint Central (0 = instantáneo)")]
    private float _returnDelay = 0f;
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

        if (_checkpointManager == null)
            _checkpointManager = FindObjectOfType<CheckpointManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isCollected) return;
        if (!IsPlayer(other)) return;

        _isCollected = true;
        TotalStarsCollected++;

        _onCollected?.Invoke();
        OnStarCollected?.Invoke(TotalStarsCollected);

        Debug.Log($"Estrella recogida: {name}. Total: {TotalStarsCollected}/{_starsToComplete}");

        // Si ya completó las 6 estrellas, vuelve al MainMenu
        if (TotalStarsCollected >= _starsToComplete)
        {
            StartCoroutine(CompleteLevelRoutine());
            return;
        }

        if (_returnDelay <= 0f)
        {
            ReturnAndDestroy();
        }
        else
        {
            StartCoroutine(CollectRoutine());
        }
    }

    private IEnumerator CompleteLevelRoutine()
    {
        HideVisualsAndCollider();

        if (_menuReturnDelay > 0f)
            yield return new WaitForSeconds(_menuReturnDelay);

        ResetStarCounter();
        SceneNavigationSystem.Instance.LoadScene(_mainMenuScene);
        Destroy(gameObject);
    }

    private IEnumerator CollectRoutine()
    {
        HideVisualsAndCollider();
        yield return new WaitForSeconds(_returnDelay);
        ReturnAndDestroy();
    }

    private void HideVisualsAndCollider()
    {
        GetComponent<Collider>().enabled = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
    }

    private void ReturnAndDestroy()
    {
        if (_checkpointManager != null)
        {
            _checkpointManager.ReturnToCentralCheckpoint(_resetActiveCheckpoint, _resetHealthOnReturn);
        }
        else
        {
            Debug.LogWarning($"StarCollectible ({name}): no se encontró CheckpointManager.", this);
        }

        Destroy(gameObject);
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(_playerTag)) return true;
        if (other.GetComponentInParent<OdysseyPlayerController>() != null) return true;

        CharacterController cc = other.GetComponentInParent<CharacterController>();
        return cc != null && cc.CompareTag(_playerTag);
    }

    public static void ResetStarCounter()
    {
        TotalStarsCollected = 0;
    }
}