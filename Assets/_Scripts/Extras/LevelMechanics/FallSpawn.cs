using UnityEngine;

public class FallSpawn : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CheckpointManager _checkpointManager;
    [SerializeField] private CharacterSwapManager _characterSwapManager;
    [SerializeField, Tooltip("Opcional: solo se usa si no hay CheckpointManager en la escena")]
    private Transform _fallbackSpawnPoint;

    [Header("Configuración")]
    [SerializeField, Tooltip("Tag que tiene el objeto de Quarky")]
    private string _playerTag = "Player";
    [SerializeField, Tooltip("Si está activo, al caer Quarky también restaura la vida al máximo")]
    private bool _resetHealthOnFall = false;
    [SerializeField, Tooltip("Si cae Shrodri, solo vuelve a Quarky sin teletransportar a Quarky al checkpoint")]
    private bool _onlyRecallShrodriOnFall = true;

    private void OnTriggerEnter(Collider other)
    {
        // 1. Si el que cayó es Shrodri, devolver el control a Quarky
        if (_characterSwapManager != null && _characterSwapManager.IsSeparated)
        {
            if (other.GetComponentInParent<OdysseyPlayerController>() != null)
            {
                if (_onlyRecallShrodriOnFall)
                {
                    _characterSwapManager.ReturnToMainCharacter();
                    return;
                }
            }
        }

        // 2. Si el que cayó es Quarky, hacer respawn en el checkpoint
        if (!IsPlayer(other)) return;

        if (_checkpointManager != null)
        {
            _checkpointManager.RespawnPlayer(_resetHealthOnFall);
        }
        else
        {
            Transform playerRoot = other.transform.root != null ? other.transform.root : other.transform;
            TeleportToFallback(playerRoot.gameObject);
        }
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(_playerTag)) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(_playerTag)) return true;
        if (other.transform.root != null && other.transform.root.CompareTag(_playerTag)) return true;
        return false;
    }

    private void TeleportToFallback(GameObject player)
    {
        if (_fallbackSpawnPoint == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.SetPositionAndRotation(_fallbackSpawnPoint.position, _fallbackSpawnPoint.rotation);
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }
}