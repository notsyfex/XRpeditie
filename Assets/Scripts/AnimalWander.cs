using UnityEngine;

public class AnimalWander : MonoBehaviour
{
    private enum AnimalState
    {
        Walking,
        Waiting,
        GoingToFood,
        Eating,
        GoingToSleep,
        Sleeping
    }

    [Header("Wandering")]
    [SerializeField] private Transform[] _spots;
    [SerializeField] private float _walkSpeed = 2f;
    [SerializeField] private float _turnSpeed = 180f;
    [SerializeField] private float _stoppingDistance = 0.1f;
    [SerializeField] private float _minWaitTime = 1f;
    [SerializeField] private float _maxWaitTime = 4f;

    [Tooltip("Random distance around a spot, so the animal does not always end on the exact same point")]
    [SerializeField] private float _randomOffset = 1f;

    [Header("Day and Night")]
    [Tooltip("On: awake at night. Off: awake during the day")]
    [SerializeField] private bool _isNightAnimal;

    [Tooltip("Where the animal goes when it is time to sleep")]
    [SerializeField] private Transform _sleepSpot;

    [Header("Eating")]
    [Tooltip("The food types this animal eats. Other food is ignored")]
    [SerializeField] private FoodType[] _diet;
    [SerializeField] private float _detectionRange = 10f;
    [SerializeField] private float _eatDistance = 1f;
    [SerializeField] private float _eatDuration = 2f;

    [Header("Animation")]
    [SerializeField] private Animator _animator;

    [Tooltip("Name of a bool in the Animator that is true while walking. Leave empty if you do not use it")]
    [SerializeField] private string _walkingParameter = "IsWalking";

    [Tooltip("Name of a trigger in the Animator for eating. Leave empty if you do not use it")]
    [SerializeField] private string _eatTrigger = "Eat";

    [Tooltip("Name of a bool in the Animator that is true while sleeping. Leave empty if you do not use it")]
    [SerializeField] private string _sleepingParameter = "";

    private AnimalState _state = AnimalState.Waiting;
    private int _currentSpotIndex = -1;
    private Vector3 _destination;
    private FoodItem _targetFood;
    private float _timer;

    private void Awake()
    {
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        if (_spots == null || _spots.Length == 0)
        {
            Debug.LogError("AnimalWander: no spots assigned.", this);
            enabled = false;
            return;
        }

        PickNewDestination();
    }

    private void Update()
    {
        CheckDayAndNight();

        switch (_state)
        {
            case AnimalState.Walking:
                LookForFood();
                Walk();
                break;

            case AnimalState.Waiting:
                LookForFood();
                Wait();
                break;

            case AnimalState.GoingToFood:
                GoToFood();
                break;

            case AnimalState.Eating:
                Eat();
                break;

            case AnimalState.GoingToSleep:
                GoToSleep();
                break;
        }
    }

    /// <summary>
    /// Sends the animal to bed or wakes it up when the time of day asks for it.
    /// </summary>
    private void CheckDayAndNight()
    {
        // Day animals sleep at night, night animals sleep during the day
        bool shouldSleep = LightSwitch.IsNight != _isNightAnimal;
        bool isResting = _state == AnimalState.GoingToSleep || _state == AnimalState.Sleeping;

        // An animal that is eating finishes its food first
        if (shouldSleep && !isResting && _state != AnimalState.Eating)
        {
            _targetFood = null;
            SetState(AnimalState.GoingToSleep);
        }
        else if (!shouldSleep && isResting)
        {
            PickNewDestination();
        }
    }

    private void GoToSleep()
    {
        // Without a sleep spot the animal sleeps where it is
        if (_sleepSpot == null || MoveTo(_sleepSpot.position, _stoppingDistance))
        {
            SetState(AnimalState.Sleeping);
        }
    }

    /// <summary>
    /// Makes the animal pick a new random spot and start walking to it right away.
    /// </summary>
    public void PickNewDestination()
    {
        _currentSpotIndex = GetRandomSpotIndex();

        Vector3 spotPosition = _spots[_currentSpotIndex].position;
        Vector2 offset = Random.insideUnitCircle * _randomOffset;

        _destination = new Vector3(spotPosition.x + offset.x, spotPosition.y, spotPosition.z + offset.y);

        SetState(AnimalState.Walking);
    }

    private void Walk()
    {
        // LookForFood can change the state in the same frame
        if (_state != AnimalState.Walking)
        {
            return;
        }

        if (MoveTo(_destination, _stoppingDistance))
        {
            StartWaiting();
        }
    }

    private void Wait()
    {
        if (_state != AnimalState.Waiting)
        {
            return;
        }

        _timer -= Time.deltaTime;

        if (_timer <= 0f)
        {
            PickNewDestination();
        }
    }

    private void LookForFood()
    {
        FoodItem food = FindClosestFood();

        if (food != null)
        {
            _targetFood = food;
            SetState(AnimalState.GoingToFood);
        }
    }

    private void GoToFood()
    {
        // The food can be gone, for example when it was destroyed by something else
        if (_targetFood == null)
        {
            StartWaiting();
            return;
        }

        if (MoveTo(_targetFood.transform.position, _eatDistance))
        {
            _timer = _eatDuration;
            SetState(AnimalState.Eating);
        }
    }

    private void Eat()
    {
        _timer -= Time.deltaTime;

        if (_timer > 0f)
        {
            return;
        }

        if (_targetFood != null)
        {
            Debug.Log("Ate " + _targetFood.Type);
            Destroy(_targetFood.gameObject);
            _targetFood = null;
        }

        StartWaiting();
    }

    private void StartWaiting()
    {
        _timer = Random.Range(_minWaitTime, _maxWaitTime);
        SetState(AnimalState.Waiting);
    }

    private FoodItem FindClosestFood()
    {
        FoodItem closestFood = null;
        float closestDistance = _detectionRange;

        foreach (FoodItem food in FoodItem.AllFood)
        {
            if (!food.HasLanded || !IsInDiet(food.Type))
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, food.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestFood = food;
            }
        }

        return closestFood;
    }

    private bool IsInDiet(FoodType type)
    {
        foreach (FoodType dietType in _diet)
        {
            if (dietType == type)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Turns towards the target and walks to it. Returns true when the animal has arrived.
    /// </summary>
    private bool MoveTo(Vector3 target, float stoppingDistance)
    {
        // Only turn and move over the ground, so the animal does not tilt up or down
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= stoppingDistance)
        {
            return true;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            _turnSpeed * Time.deltaTime);

        // Only walk forward once the animal roughly faces the target
        if (Quaternion.Angle(transform.rotation, targetRotation) < 30f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                new Vector3(target.x, transform.position.y, target.z),
                _walkSpeed * Time.deltaTime);
        }

        return false;
    }

    private int GetRandomSpotIndex()
    {
        if (_spots.Length == 1)
        {
            return 0;
        }

        // Keep picking until it is a different spot than the last one
        int newIndex = Random.Range(0, _spots.Length);

        while (newIndex == _currentSpotIndex)
        {
            newIndex = Random.Range(0, _spots.Length);
        }

        return newIndex;
    }

    private void SetState(AnimalState newState)
    {
        _state = newState;

        if (_animator == null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(_walkingParameter))
        {
            bool isWalking = newState == AnimalState.Walking
                || newState == AnimalState.GoingToFood
                || newState == AnimalState.GoingToSleep;
            _animator.SetBool(_walkingParameter, isWalking);
        }

        if (!string.IsNullOrEmpty(_sleepingParameter))
        {
            _animator.SetBool(_sleepingParameter, newState == AnimalState.Sleeping);
        }

        if (newState == AnimalState.Eating && !string.IsNullOrEmpty(_eatTrigger))
        {
            _animator.SetTrigger(_eatTrigger);
        }
    }
}