using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class LightSwitch : MonoBehaviour
{
    public static bool IsNight { get; private set; }

    [FormerlySerializedAs("LightVolume")]
    [SerializeField] private Volume _lightVolume;

    [FormerlySerializedAs("LightAction")]
    [SerializeField] private InputActionReference _lightAction;

    [SerializeField] private SunAndMoonMovement _sunAndMoonMovement;
    [SerializeField] private float _transitionSpeed = 2f;

    private bool _sunIsUp = true;
    private bool _hasAppliedState;
    private float _targetWeight;

    private void OnEnable()
    {
        if (_lightAction != null)
        {
            _lightAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (_lightAction != null)
        {
            _lightAction.action.Disable();
        }
    }

    private void Start()
    {
        if (_lightVolume == null)
        {
            Debug.LogError("LightSwitch: Light Volume is not assigned.", this);
        }

        if (_sunAndMoonMovement == null)
        {
            Debug.LogError("LightSwitch: Sun And Moon Movement is not assigned.", this);
        }

        if (_lightAction == null)
        {
            Debug.LogError("LightSwitch: Light Action is not assigned.", this);
        }
        else if (_lightAction.action.controls.Count == 0)
        {
            Debug.LogError("LightSwitch: Light Action has no control, so it is not linked to the Arduino.", this);
        }
    }

    private void Update()
    {
        if (_lightAction != null)
        {
            // Switch on = night, switch off = day
            bool sunShouldBeUp = !_lightAction.action.IsPressed();

            // The first frame always applies the state, so the animation starts correctly
            if (!_hasAppliedState || sunShouldBeUp != _sunIsUp)
            {
                SetSunIsUp(sunShouldBeUp);
            }
        }

        if (_lightVolume != null)
        {
            _lightVolume.weight = Mathf.MoveTowards(
                _lightVolume.weight,
                _targetWeight,
                _transitionSpeed * Time.deltaTime);
        }
    }

    private void SetSunIsUp(bool sunIsUp)
    {
        _hasAppliedState = true;
        _sunIsUp = sunIsUp;
        _targetWeight = _sunIsUp ? 0f : 1f;

        // The animals read this to know when to sleep
        IsNight = !_sunIsUp;

        if (_sunAndMoonMovement != null)
        {
            if (_sunIsUp)
            {
                _sunAndMoonMovement.AnimationsForSun();
            }
            else
            {
                _sunAndMoonMovement.AnimationForMoon();
            }
        }

        Debug.Log("Sun is up: " + _sunIsUp);
    }
}