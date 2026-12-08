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

            Debug.Log("Sun is up: " + _sunIsUp);
            if (_sunIsUp)
            {
                _targetWeight = 0;
            }
            else
            {
                _targetWeight = 1;
            }
        }

        _sunAndMoonMovement.GetComponent<Animator>().SetBool("SunIsUp", _sunIsUp);

        LightVolume.weight = Mathf.MoveTowards(
            LightVolume.weight,
            _targetWeight, //look for where the darkness needs to go
            _transitionSpeed * Time.deltaTime //speed of how fast it becomes lighter or darker
        );
    }
 
}
