using Enemies_Hazards;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DamageDealer : MonoBehaviour
{
    [SerializeField, Tooltip("Cantidad de daño que aplica al jugador.")]
    private int _damage = 1;

    [SerializeField, Tooltip("Check this if this damage dealer requires the player to touch it physically (like spikes), rather than acting as a trigger.")]
    private bool _useCollisionInsteadOfTrigger = false;

    [SerializeField, Tooltip("The layer this hitbox is looking to damage. Use 'Player' (and 'Shrodri' if needed) for hazards/enemies, and 'Enemy' for player attacks.")]
    private LayerMask _targetLayer;

    private void OnTriggerEnter(Collider other)
    {
        if (_useCollisionInsteadOfTrigger) return;
        TryDealDamage(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_useCollisionInsteadOfTrigger) return;
        TryDealDamage(collision.gameObject);
    }

    private void TryDealDamage(GameObject target)
    {
        if (((1 << target.layer) & _targetLayer.value) == 0) return;

        Debug.Log(target.name);

        if (target.TryGetComponent<AIAgent>(out var agent) && agent != null)
        {
            agent.TakeDamage();
            Debug.Log("Enemy eliminated by " + gameObject.name);
            return;
        }

        PlayerHealth playerHealth = target.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null &&
            (target.CompareTag("Player") ||
             target.GetComponentInParent<OdysseyPlayerController>() != null ||
             target.GetComponentInParent<PlayerAnimator>() != null))
        {
            playerHealth = PlayerHealth.Instance;
        }

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(_damage, transform.position);
            Debug.Log("Player took damage from " + gameObject.name);
        }
    }
}