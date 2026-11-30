using UnityEngine;

namespace Enemies_Hazards
{
    /// <summary>
    /// Places on a child object (e.g., "HeadHitbox") of the enemy with a Trigger Collider.
    /// It checks the player's mathematical state to confirm a head-bounce elimination.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WeakPointTrigger : MonoBehaviour
    {
        [SerializeField] private AIAgent _agent;
        [SerializeField] private float _bounceForce = 12f;

        private bool _hasTriggered;

        private void Awake()
        {
            if (_agent == null) _agent = GetComponentInParent<AIAgent>();
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnEnable()
        {
            _hasTriggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasTriggered) return;

            OdysseyPlayerController player = other.GetComponentInParent<OdysseyPlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            if (player.VerticalVelocity < 0f)
            {
                _hasTriggered = true;
                player.Bounce(_bounceForce);

                if (_agent != null)
                    _agent.TakeDamage();
            }
        }
    }
}