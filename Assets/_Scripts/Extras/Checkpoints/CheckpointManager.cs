using System.Collections;
using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform _player;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private CharacterSwapManager _characterSwapManager;

    [Header("Checkpoint Central (Principal)")]
    [SerializeField, Tooltip("Arrastrá acá el Checkpoint central/inicial del nivel")]
    private Transform _centralCheckpoint;

    private CharacterController _characterController;
    private OdysseyPlayerController _playerController;

    private Vector3 _startPosition;
    private Quaternion _startRotation;

    private Vector3 _checkpointPosition;
    private Quaternion _checkpointRotation;
    private bool _hasCheckpoint;
    private Coroutine _teleportRoutine;

    private void Awake()
    {
        if (_player == null && _playerHealth != null) _player = _playerHealth.transform;
        if (_playerHealth == null && _player != null) _playerHealth = _player.GetComponentInParent<PlayerHealth>();

        if (_player == null)
        {
            Debug.LogError("CheckpointManager: asigná el jugador en el Inspector.", this);
            return;
        }

        _characterController = _player.GetComponent<CharacterController>();
        _playerController = _player.GetComponent<OdysseyPlayerController>();

        if (_centralCheckpoint != null)
        {
            _startPosition = _centralCheckpoint.position;
            _startRotation = _centralCheckpoint.rotation;
        }
        else
        {
            _startPosition = _player.position;
            _startRotation = _player.rotation;
        }

        _checkpointPosition = _startPosition;
        _checkpointRotation = _startRotation;
    }

    public void SetCheckpoint(Transform checkpoint)
    {
        if (checkpoint == null) return;
        _checkpointPosition = checkpoint.position;
        _checkpointRotation = checkpoint.rotation;
        _hasCheckpoint = true;
        Debug.Log($"Checkpoint activado: {checkpoint.name} en {_checkpointPosition}", this);
    }

    public void RespawnPlayer()
    {
        bool shouldResetHealth = _playerHealth != null && _playerHealth.IsDead;
        RespawnPlayer(shouldResetHealth);
    }

    public void RespawnPlayer(bool resetHealth)
    {
        // Solo permite restaurar vida si el jugador murió (HP == 0); si cayó al vacío vivo, conserva su vida actual
        bool allowHealthReset = resetHealth && _playerHealth != null && _playerHealth.IsDead;

        Vector3 spawnPosition = _hasCheckpoint ? _checkpointPosition : GetCentralPosition();
        Quaternion spawnRotation = _hasCheckpoint ? _checkpointRotation : GetCentralRotation();

        TeleportPlayerTo(spawnPosition, spawnRotation, allowHealthReset);
        Debug.Log($"Respawn: checkpoint activo={_hasCheckpoint}, destino={spawnPosition}", this);
    }

    public void ReturnToCentralCheckpoint(bool resetActiveCheckpoint = true, bool resetHealth = false)
    {
        Vector3 centralPos = GetCentralPosition();
        Quaternion centralRot = GetCentralRotation();

        if (resetActiveCheckpoint)
        {
            _hasCheckpoint = false;
            _checkpointPosition = centralPos;
            _checkpointRotation = centralRot;
        }

        TeleportPlayerTo(centralPos, centralRot, resetHealth);
        Debug.Log($"Regreso al Checkpoint Central en {centralPos}", this);
    }

    private void TeleportPlayerTo(Vector3 position, Quaternion rotation, bool resetHealth)
    {
        if (_teleportRoutine != null)
            StopCoroutine(_teleportRoutine);

        _teleportRoutine = StartCoroutine(TeleportRoutine(position, rotation, resetHealth));
    }

    private IEnumerator TeleportRoutine(Vector3 position, Quaternion rotation, bool resetHealth)
    {
        if (_characterSwapManager != null)
            _characterSwapManager.ReturnToMainCharacter();

        if (_player == null)
        {
            _teleportRoutine = null;
            yield break;
        }

        if (_playerController != null)
            _playerController.ResetMovementState();

        ApplyTransformAndController(position, rotation);

        yield return new WaitForFixedUpdate();
        ApplyTransformAndController(position, rotation);

        if (_playerController != null)
            _playerController.ResetMovementState();

        if (resetHealth && _playerHealth != null)
            _playerHealth.ResetHealth();

        _teleportRoutine = null;
    }

    private void ApplyTransformAndController(Vector3 position, Quaternion rotation)
    {
        if (_characterController == null && _player != null)
            _characterController = _player.GetComponent<CharacterController>();

        bool controllerWasEnabled = _characterController != null && _characterController.enabled;
        if (controllerWasEnabled) _characterController.enabled = false;

        _player.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();

        if (controllerWasEnabled) _characterController.enabled = true;
    }

    private Vector3 GetCentralPosition()
    {
        return _centralCheckpoint != null ? _centralCheckpoint.position : _startPosition;
    }

    private Quaternion GetCentralRotation()
    {
        return _centralCheckpoint != null ? _centralCheckpoint.rotation : _startRotation;
    }
}