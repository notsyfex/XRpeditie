using UnityEngine;
using UnityEngine.InputSystem;

namespace XRpeditie.Prototype
{
    /// <summary>Throws a piece of meat from the camera into the clearing.</summary>
    public class MeatThrower : MonoBehaviour
    {
        [Header("Input (add an Arduino binding here in the Inspector if you like)")]
        [SerializeField] private InputAction _throwAction = new InputAction("ThrowMeat", InputActionType.Button, "<Keyboard>/f");

        [SerializeField] private Meat _meatPrefab;
        [SerializeField] private Transform _throwOrigin;
        [SerializeField] private Vector3 _targetCenter = new Vector3(0f, 0f, 11f);
        [SerializeField] private float _targetRadius = 2.5f;
        [SerializeField] private float _flightTime = 1.1f;
        [SerializeField] private float _cooldown = 0.6f;
        [SerializeField] private int _maxMeat = 3;

        private float _nextThrow;

        public event System.Action Thrown;

        private void OnEnable()
        {
            _throwAction.performed += OnThrow;
            _throwAction.Enable();
        }

        private void OnDisable()
        {
            _throwAction.performed -= OnThrow;
            _throwAction.Disable();
        }

        private void OnThrow(InputAction.CallbackContext context)
        {
            Throw();
        }

        public void Throw()
        {
            if (Time.time < _nextThrow || _meatPrefab == null)
            {
                return;
            }

            _nextThrow = Time.time + _cooldown;
            RemoveOldestIfFull();

            Transform origin = _throwOrigin != null ? _throwOrigin : transform;
            Vector3 start = origin.position + origin.forward * 0.6f - origin.up * 0.35f;
            Vector2 offset = Random.insideUnitCircle * _targetRadius;
            Vector3 target = _targetCenter + new Vector3(offset.x, 0f, offset.y);

            if (Physics.Raycast(target + Vector3.up * 50f, Vector3.down, out RaycastHit hit, 100f))
            {
                target = hit.point + Vector3.up * 0.1f;
            }

            Meat meat = Instantiate(_meatPrefab, start, Random.rotation);
            Rigidbody body = meat.GetComponent<Rigidbody>();

            // Velocity for a ballistic arc that lands on the target after _flightTime
            body.linearVelocity = (target - start) / _flightTime - 0.5f * _flightTime * Physics.gravity;
            body.angularVelocity = Random.insideUnitSphere * 8f;

            Thrown?.Invoke();
        }

        private void RemoveOldestIfFull()
        {
            int free = 0;
            Meat oldest = null;

            foreach (Meat meat in Meat.All)
            {
                if (meat.IsClaimed)
                {
                    continue;
                }

                free++;

                if (oldest == null)
                {
                    oldest = meat;
                }
            }

            if (free >= _maxMeat && oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }
    }
}
