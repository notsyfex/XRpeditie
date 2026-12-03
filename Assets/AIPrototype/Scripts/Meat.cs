using System.Collections.Generic;
using UnityEngine;

namespace XRpeditie.Prototype
{
    /// <summary>A piece of meat that lies in the clearing until an animal takes it.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Meat : MonoBehaviour
    {
        private static readonly List<Meat> _all = new List<Meat>();

        private Rigidbody _body;
        private float _thrownTime;

        public static IReadOnlyList<Meat> All => _all;

        public bool HasLanded { get; private set; }
        public bool IsClaimed { get; private set; }
        public bool IsAvailable => HasLanded && !IsClaimed;

        /// <summary>How long the meat has been lying on the ground.</summary>
        public float TimeOnGround => HasLanded ? Time.time - LandedTime : 0f;
        public float LandedTime { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _thrownTime = Time.time;
        }

        private void OnEnable()
        {
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!HasLanded && Time.time - _thrownTime > 0.2f)
            {
                HasLanded = true;
                LandedTime = Time.time;

                // A lump of meat thuds down instead of sliding across the clearing
                _body.linearVelocity *= 0.25f;
                _body.linearDamping = 4f;
                _body.angularDamping = 4f;
            }
        }

        /// <summary>Picks the meat up in the mouth of an animal.</summary>
        public void Claim(Transform mouth)
        {
            IsClaimed = true;

            // Interpolation would keep driving the transform, so the meat would lag behind the mouth
            _body.interpolation = RigidbodyInterpolation.None;
            _body.isKinematic = true;
            _body.detectCollisions = false;

            foreach (Collider meatCollider in GetComponentsInChildren<Collider>())
            {
                meatCollider.enabled = false;
            }

            transform.SetParent(mouth, true);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        public static Meat FindNearestAvailable(Vector3 position)
        {
            Meat nearest = null;
            float best = float.MaxValue;

            foreach (Meat meat in _all)
            {
                if (!meat.IsAvailable)
                {
                    continue;
                }

                float distance = (meat.transform.position - position).sqrMagnitude;

                if (distance < best)
                {
                    best = distance;
                    nearest = meat;
                }
            }

            return nearest;
        }
    }
}
