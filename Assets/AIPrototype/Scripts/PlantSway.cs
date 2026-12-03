using UnityEngine;

namespace XRpeditie.Prototype
{
    /// <summary>Gently sways a plant in the wind around its base.</summary>
    public class PlantSway : MonoBehaviour
    {
        [SerializeField] private float _strength = 1.5f;
        [SerializeField] private float _speed = 0.35f;

        private Quaternion _rest;
        private float _seed;

        private void Start()
        {
            _rest = transform.localRotation;
            _seed = transform.position.x * 0.13f + transform.position.z * 0.07f;
        }

        private void Update()
        {
            float time = Time.time * _speed;
            float x = (Mathf.PerlinNoise(time, _seed) - 0.5f) * 2f * _strength;
            float z = (Mathf.PerlinNoise(_seed, time) - 0.5f) * 2f * _strength;
            transform.localRotation = _rest * Quaternion.Euler(x, 0f, z);
        }
    }
}
