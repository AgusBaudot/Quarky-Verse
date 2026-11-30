using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CheckpointBase : MonoBehaviour
{
    [SerializeField] private CheckpointManager _checkpointManager;
    [SerializeField] private string _playerTag = "Player";

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryActivateCheckpoint(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryActivateCheckpoint(other);
    }

    private void TryActivateCheckpoint(Collider other)
    {
        if (!IsPlayer(other)) return;

        if (_checkpointManager == null)
        {
            Debug.LogWarning($"[{name}] Falta asignar CheckpointManager en el Inspector.", this);
            return;
        }

        _checkpointManager.SetCheckpoint(transform);
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(_playerTag)) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(_playerTag)) return true;
        if (other.transform.root != null && other.transform.root.CompareTag(_playerTag)) return true;
        return false;
    }
}