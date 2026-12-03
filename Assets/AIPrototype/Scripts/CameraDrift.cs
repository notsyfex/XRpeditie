using UnityEngine;

namespace XRpeditie.Prototype
{
    /// <summary>Very small hand-held movement, so the view feels alive instead of frozen.</summary>
    public class CameraDrift : MonoBehaviour
    {
        [SerializeField] private float _positionAmount = 0.03f;
        [SerializeField] private float _rotationAmount = 0.5f;
        [SerializeField] private float _speed = 0.15f;

        private Vector3 _restPosition;
        private Quaternion _restRotation;

        private void Start()
        {
            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float t = Time.time * _speed;
            Vector3 offset = new Vector3(Noise(t, 0f), Noise(t, 5f), 0f) * _positionAmount;
            Vector3 angles = new Vector3(Noise(t, 11f), Noise(t, 17f), Noise(t, 23f) * 0.3f) * _rotationAmount;
            transform.localPosition = _restPosition + offset;
            transform.localRotation = _restRotation * Quaternion.Euler(angles);
        }

        private static float Noise(float t, float seed)
        {
            return (Mathf.PerlinNoise(t, seed) - 0.5f) * 2f;
        }
    }
}
