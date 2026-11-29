using UnityEngine;

namespace Enemies_Hazards
{
    [RequireComponent(typeof(Rigidbody))]
    public class FallAttack : MonoBehaviour, IAIAttack
    {
        [SerializeField] private int _damage = 1;
        [SerializeField] private float _minFallSpeed = 0.1f;

        private Rigidbody _rb;
        private float _lastVerticalVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            _lastVerticalVelocity = _rb.velocity.y;
        }

        public void TriggerAttack() { }
        public void CancelAttack() { }

        private void OnCollisionEnter(Collision collision)
        {
            bool isFalling = _rb.velocity.y < -_minFallSpeed || _lastVerticalVelocity < -_minFallSpeed;
            if (!isFalling) return;

            GameObject target = collision.gameObject;
            PlayerHealth playerHealth = target.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null &&
                (target.CompareTag("Player") ||
                 target.GetComponentInParent<OdysseyPlayerController>() != null))
            {
                playerHealth = PlayerHealth.Instance;
            }

            if (playerHealth != null)
            {
                playerHealth.TakeDamage(_damage, transform.position);
                Debug.Log("Jumping Enemy landed on Player!");
            }
        }
    }
}