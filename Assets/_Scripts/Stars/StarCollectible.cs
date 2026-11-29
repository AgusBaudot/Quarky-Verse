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

    [Header("Comportamiento")]
    [SerializeField, Tooltip("Tiempo en segundos antes de teletransportarte al Checkpoint Central (0 = instant�neo)")]
    private float _returnDelay = 0f;
    [SerializeField, Tooltip("Si est� activo, borra el �ltimo checkpoint intermedio al volver al central")]
    private bool _resetActiveCheckpoint = true;
    [SerializeField, Tooltip("Si est� activo, restaura la vida al agarrar la estrella")]
    private bool _resetHealthOnReturn = true;

    [Header("Eventos (Opcional: sonido, part�culas, UI)")]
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

        Debug.Log($"Estrella recogida: {name}. Total: {TotalStarsCollected}");

        if (_returnDelay <= 0f)
        {
            ReturnAndDestroy();
        }
        else
        {
            StartCoroutine(CollectRoutine());
        }
    }

    private IEnumerator CollectRoutine()
    {
        // Oculta visual y desactiva collider mientras dura el delay
        GetComponent<Collider>().enabled = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        yield return new WaitForSeconds(_returnDelay);

        ReturnAndDestroy();
    }

    private void ReturnAndDestroy()
    {
        if (_checkpointManager != null)
        {
            _checkpointManager.ReturnToCentralCheckpoint(_resetActiveCheckpoint, _resetHealthOnReturn);
        }
        else
        {
            Debug.LogWarning($"StarCollectible ({name}): no se encontr� CheckpointManager.", this);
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