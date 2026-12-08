using NUnit.Framework.Constraints;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System.Collections;

public class LightSwitch : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Volume LightVolume;
    public InputActionReference LightAction;

    private bool _isNight;
    private float _targetWeight;

    [SerializeField] private float _transitionSpeed = 2f;
    [SerializeField] SunAndMoonMovement _sunAndMoonMovement;
    public float LightSwitchInputDelay = 1f;
    public float CurrentButtonDelay = 0f;
    [SerializeField] bool _isLightSwitch = false;
    [SerializeField] bool _canSwitch = true;
    Coroutine _lightSwitchCoroutine;
    [SerializeField] bool _sunIsUp = true;

    [SerializeField] InputAction _testAction;

    void Start()
    {
        _targetWeight = 0f; //Sets the target weight to zero, it will look for the smalest weight then count down.
        _isNight = false;
    }

    private void OnEnable()
    {
        LightAction.action.Enable();
    }

    private void OnDisable()
    {
        LightAction.action.Disable();
    }

    // Update is called once per frame
    private void Update()
    {
        if (LightAction.action.WasPressedThisFrame())
        {
            Debug.Log("Light Switch Pressed");
            _sunIsUp = !_sunIsUp;
            if (_sunIsUp)
            {
                _targetWeight = 0;
                _sunAndMoonMovement.AnimationForMoon();
                Debug.Log("morning");
            }
            else
            {
                _targetWeight = 1;
                _sunAndMoonMovement.AnimationsForSun();
                Debug.Log("nighty night");
            }
        }
        //// Follows the position of the Arduino light switch: on = day, off = night
        //if (LightAction.action.IsPressed() == _isNight && _canSwitch)
        //{
        //    DayToNight();

        //    if(_lightSwitchCoroutine == null)
        //    {
        //        _lightSwitchCoroutine = StartCoroutine(DayNightTransition());
        //    }

        //    Debug.Log("Light Switch Pressed");

        //}

        // Smooth transition
        LightVolume.weight = Mathf.MoveTowards(
            LightVolume.weight,
            _targetWeight, //look for where the darkness needs to go
            _transitionSpeed * Time.deltaTime //speed of how fast it becomes lighter or darker
        );
    }
    void DayToNight()
    {
        _isNight = !_isNight;

        if (_isNight)
        {         
                _targetWeight = 1;
                Debug.Log("nighty night");
                _sunAndMoonMovement.AnimationsForSun();        
        }
        else
        {          
               _sunAndMoonMovement.AnimationForMoon();
               _targetWeight = 0;
               Debug.Log("morning");                   
        }
    }

    private IEnumerator DayNightTransition()
    {
        _canSwitch = false;

        yield return new WaitForSeconds(_transitionSpeed);

        _canSwitch = true;
        _lightSwitchCoroutine = null;
    }
}
