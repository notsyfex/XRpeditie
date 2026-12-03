using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace XRpeditie.Prototype
{
    /// <summary>
    /// Lets the sun set and rise on a key press and blends light, sky, fog and ambient between day and night.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        [Header("Input (add an Arduino binding here in the Inspector if you like)")]
        [SerializeField] private InputAction _toggleAction = new InputAction("ToggleDayNight", InputActionType.Button, "<Keyboard>/n");

        [Header("Lights")]
        [SerializeField] private Light _sun;
        [SerializeField] private Light _moon;
        [SerializeField] private Transform _moonDisc;
        [SerializeField] private float _sunAzimuth = 8f;
        [SerializeField] private float _dayElevation = 13f;
        [SerializeField] private float _nightElevation = -14f;
        [SerializeField] private float _moonAzimuth = 9f;
        [SerializeField] private float _moonElevation = 5f;
        [SerializeField] private float _sunIntensity = 1.7f;
        [SerializeField] private float _moonIntensity = 0.6f;

        [Header("Timing")]
        [SerializeField] private float _transitionDuration = 7f;
        [SerializeField] private bool _startAtNight;

        [Header("Atmosphere (day, dusk, night)")]
        [SerializeField] private Color[] _ambientSky = { new Color(0.55f, 0.6f, 0.66f), new Color(0.45f, 0.33f, 0.32f), new Color(0.11f, 0.14f, 0.26f) };
        [SerializeField] private Color[] _ambientEquator = { new Color(0.42f, 0.42f, 0.33f), new Color(0.33f, 0.22f, 0.17f), new Color(0.06f, 0.08f, 0.15f) };
        [SerializeField] private Color[] _ambientGround = { new Color(0.17f, 0.14f, 0.1f), new Color(0.1f, 0.07f, 0.05f), new Color(0.02f, 0.025f, 0.04f) };
        [SerializeField] private Color[] _fogColor = { new Color(0.78f, 0.7f, 0.55f), new Color(0.72f, 0.42f, 0.3f), new Color(0.15f, 0.2f, 0.33f) };
        [SerializeField] private float[] _fogEnd = { 2600f, 2000f, 420f };
        [SerializeField] private float[] _skyExposure = { 1.25f, 0.9f, 0.15f };
        [SerializeField] private float[] _atmosphere = { 1.1f, 1.9f, 1f };

        [Header("Extras")]
        [SerializeField] private Volume _nightVolume;
        [Tooltip("Soft moonlight that falls into the open clearing at night")]
        [SerializeField] private Light _nightFill;
        [SerializeField] private float _nightFillIntensity = 600f;
        [SerializeField] private ParticleSystem _stars;
        [SerializeField] private ParticleSystem _fireflies;

        private float _night;
        private float _target;
        private Material _sky;
        private Material _starMaterial;
        private float _fireflyRate;
        private Vector3 _moonDiscScale = Vector3.one;

        /// <summary>0 = full day, 1 = full night.</summary>
        public float NightFactor => _night;

        /// <summary>True while the sun is going down or is down.</summary>
        public bool IsNightTarget => _target > 0.5f;

        public event System.Action<bool> Toggled;

        private void Awake()
        {
            if (RenderSettings.skybox != null)
            {
                // Work on a copy so the skybox asset is not changed while playing
                _sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = _sky;
            }

            if (_stars != null)
            {
                var starRenderer = _stars.GetComponent<ParticleSystemRenderer>();
                _starMaterial = starRenderer.material;
            }

            if (_fireflies != null)
            {
                _fireflyRate = _fireflies.emission.rateOverTime.constant;
            }

            if (_moonDisc != null)
            {
                _moonDiscScale = _moonDisc.localScale;
            }

            EmitStars();

            RenderSettings.sun = _sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            _night = _target = _startAtNight ? 1f : 0f;
            Apply();
        }

        private void OnEnable()
        {
            _toggleAction.performed += OnToggle;
            _toggleAction.Enable();
        }

        private void OnDisable()
        {
            _toggleAction.performed -= OnToggle;
            _toggleAction.Disable();
        }

        private void OnToggle(InputAction.CallbackContext context)
        {
            Toggle();
        }

        public void Toggle()
        {
            _target = _target > 0.5f ? 0f : 1f;
            Toggled?.Invoke(_target > 0.5f);
        }

        private void Update()
        {
            if (Mathf.Approximately(_night, _target))
            {
                return;
            }

            _night = Mathf.MoveTowards(_night, _target, Time.deltaTime / _transitionDuration);
            Apply();
        }

        private void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, _night);

            // Sun: from late afternoon to below the horizon
            float elevation = Mathf.Lerp(_dayElevation, _nightElevation, t);
            _sun.transform.rotation = LightRotation(_sunAzimuth, elevation);
            float sunAbove = Mathf.InverseLerp(-4f, _dayElevation, elevation);
            _sun.intensity = _sunIntensity * Mathf.Pow(sunAbove, 1.4f);
            _sun.color = Color.Lerp(new Color(1f, 0.38f, 0.14f), new Color(1f, 0.86f, 0.68f), Mathf.InverseLerp(0f, _dayElevation, elevation));
            _sun.enabled = _sun.intensity > 0.01f;

            // Moon comes up in the second half
            float moon = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, _night));
            if (_moon != null)
            {
                _moon.transform.rotation = LightRotation(_moonAzimuth, _moonElevation);
                _moon.intensity = _moonIntensity * moon;
                _moon.enabled = _moon.intensity > 0.01f;
            }

            if (_nightFill != null)
            {
                _nightFill.intensity = _nightFillIntensity * moon;
                _nightFill.enabled = _nightFill.intensity > 0.01f;
            }

            if (_moonDisc != null)
            {
                _moonDisc.gameObject.SetActive(moon > 0.05f);
                _moonDisc.localScale = _moonDiscScale * Mathf.Lerp(0.85f, 1f, moon);
            }

            RenderSettings.ambientSkyColor = Sample(_ambientSky, t);
            RenderSettings.ambientEquatorColor = Sample(_ambientEquator, t);
            RenderSettings.ambientGroundColor = Sample(_ambientGround, t);
            RenderSettings.fogColor = Sample(_fogColor, t);
            RenderSettings.fogEndDistance = Sample(_fogEnd, t);
            RenderSettings.reflectionIntensity = Mathf.Lerp(1f, 0.15f, t);

            if (_sky != null)
            {
                _sky.SetFloat("_Exposure", Sample(_skyExposure, t));
                _sky.SetFloat("_AtmosphereThickness", Sample(_atmosphere, t));
            }

            if (_nightVolume != null)
            {
                _nightVolume.weight = t;
            }

            if (_starMaterial != null)
            {
                _starMaterial.SetColor("_BaseColor", new Color(1f, 1f, 1f, moon));
            }

            if (_fireflies != null)
            {
                var emission = _fireflies.emission;
                emission.rateOverTime = _fireflyRate * moon;
            }
        }

        private void EmitStars()
        {
            if (_stars == null)
            {
                return;
            }

            // Fixed star dome above the horizon around the stars object
            var random = new System.Random(3);
            var emit = new ParticleSystem.EmitParams { startLifetime = 1e6f, velocity = Vector3.zero, applyShapeToPosition = false };

            for (int i = 0; i < 900; i++)
            {
                float azimuth = (float)random.NextDouble() * 360f;
                float elevation = Mathf.Asin(Mathf.Lerp(0.08f, 1f, (float)random.NextDouble())) * Mathf.Rad2Deg;
                emit.position = _stars.transform.position + Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward * 280f;
                emit.startSize = Mathf.Lerp(0.35f, 1.1f, Mathf.Pow((float)random.NextDouble(), 3f));
                float warm = (float)random.NextDouble();
                emit.startColor = Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(1f, 0.92f, 0.8f), warm);
                _stars.Emit(emit, 1);
            }
        }

        private static Quaternion LightRotation(float azimuth, float elevation)
        {
            Vector3 toLight = Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;
            return Quaternion.LookRotation(-toLight);
        }

        private static Color Sample(Color[] keys, float t)
        {
            return t < 0.5f ? Color.Lerp(keys[0], keys[1], t * 2f) : Color.Lerp(keys[1], keys[2], t * 2f - 1f);
        }

        private static float Sample(float[] keys, float t)
        {
            return t < 0.5f ? Mathf.Lerp(keys[0], keys[1], t * 2f) : Mathf.Lerp(keys[1], keys[2], t * 2f - 1f);
        }
    }
}
