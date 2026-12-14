using UnityEngine;
using UnityEngine.InputSystem;

public class ThrowFood : MonoBehaviour
{
    [SerializeField] private InputActionReference _throwAction;
    [SerializeField] private Rigidbody _foodPrefab;
    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _target;
    [SerializeField] private float _spawnDistance = 1f;
    [SerializeField] private float _flightTime = 1f;
    [SerializeField] private float _cooldown = 0.5f;
    [SerializeField] private float _destroyAfterSeconds = 5f;

    private float _nextThrowTime;

    private void Awake()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }
    }

    private void OnEnable()
    {
        _throwAction.action.Enable();
    }

    private void OnDisable()
    {
        _throwAction.action.Disable();
    }

    private void Update()
    {
        if (_throwAction.action.WasPressedThisFrame() && Time.time >= _nextThrowTime)
        {
            Throw();
        }
    }

    /// <summary>
    /// Spawns the food at the middle of the screen and launches it in an arc towards the target.
    /// </summary>
    public void Throw()
    {
        _nextThrowTime = Time.time + _cooldown;

        // Middle of the screen, a bit in front of the camera
        Vector3 startPosition = _camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, _spawnDistance));

        Rigidbody food = Instantiate(_foodPrefab, startPosition, Quaternion.identity);
        food.AddForce(CalculateLaunchVelocity(startPosition, _target.position), ForceMode.VelocityChange);

        // Remove the food after a while so the scene does not fill up
        Destroy(food.gameObject, _destroyAfterSeconds);
    }

    /// <summary>
    /// Calculates the velocity needed to travel from start to end in the set flight time.
    /// </summary>
    private Vector3 CalculateLaunchVelocity(Vector3 start, Vector3 end)
    {
        Vector3 toTarget = end - start;
        float gravity = -Physics.gravity.y;

        // Constant speed over the ground
        Vector3 horizontalVelocity = new Vector3(toTarget.x, 0f, toTarget.z) / _flightTime;

        // Upward speed so gravity pulls the food down onto the target after the flight time
        float verticalVelocity = (toTarget.y + 0.5f * gravity * _flightTime * _flightTime) / _flightTime;

        return horizontalVelocity + Vector3.up * verticalVelocity;
    }
}