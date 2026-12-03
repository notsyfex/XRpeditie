using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace XRpeditie.Prototype
{
    /// <summary>
    /// A nocturnal animal shown only as a silhouette. It comes out of its den at night, stands on the
    /// lookout, takes meat from the clearing back to its den and hides again when the sun comes up.
    /// </summary>
    public class NightCreature : MonoBehaviour
    {
        [Header("World")]
        [SerializeField] private DayNightController _dayNight;
        [SerializeField] private Transform _den;
        [SerializeField] private Transform _lookout;
        [SerializeField] private Transform[] _pathFromDen;
        [SerializeField] private LayerMask _groundMask = ~0;

        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 1.6f;
        [SerializeField] private float _runSpeed = 3.4f;
        [SerializeField] private float _turnSpeed = 240f;
        [SerializeField] private float _emergeDelay = 2.5f;
        [SerializeField] private float _eatDistance = 0.9f;

        [Header("Body parts")]
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _tail;
        [SerializeField] private Transform _mouth;
        [SerializeField] private Transform[] _legs = new Transform[4]; // FL, FR, BL, BR

        private readonly Dictionary<Transform, Quaternion> _restRotation = new Dictionary<Transform, Quaternion>();
        private Vector3 _bodyRestPosition;
        private float _pitchSign = 1f;
        private float _gait;
        private float _speed;
        private float _headPitch;
        private float _headPitchTarget;
        private float _crouch;
        private float _crouchTarget;
        private bool _lookAround;
        private Meat _carried;

        public event Action Emerged;
        public event Action ReachedLookout;
        public event Action MeatTaken;
        public event Action WentHome;

        public bool IsOutside { get; private set; }

        private bool IsNight => _dayNight != null && _dayNight.NightFactor > 0.9f && _dayNight.IsNightTarget;
        private bool IsDayComing => _dayNight == null || !_dayNight.IsNightTarget;

        private void Awake()
        {
            foreach (Transform part in new[] { _body, _head, _tail })
            {
                Remember(part);
            }

            foreach (Transform leg in _legs)
            {
                Remember(leg);
            }

            if (_body != null)
            {
                _bodyRestPosition = _body.localPosition;
            }

            // The model may face either way along its own Z axis; pitch the head towards the ground either way
            if (_head != null && _mouth != null)
            {
                Vector3 toMouth = _head.InverseTransformPoint(_mouth.position);
                _pitchSign = toMouth.z >= 0f ? 1f : -1f;
            }
        }

        private void Remember(Transform part)
        {
            if (part != null)
            {
                _restRotation[part] = part.localRotation;
            }
        }

        private Quaternion Rest(Transform part)
        {
            // The dictionary is empty again after a script reload during Play mode
            if (!_restRotation.TryGetValue(part, out Quaternion rotation))
            {
                Remember(part);
                rotation = part.localRotation;
            }

            return rotation;
        }

        private void Start()
        {
            transform.position = _den.position;
            SnapToGround();
            StartCoroutine(Brain());
        }

        private IEnumerator Brain()
        {
            while (true)
            {
                IsOutside = false;

                while (!IsNight)
                {
                    yield return null;
                }

                yield return new WaitForSeconds(_emergeDelay);

                if (!IsNight)
                {
                    continue;
                }

                IsOutside = true;
                Emerged?.Invoke();
                yield return WalkPath(PathToLookout(), _walkSpeed, () => IsDayComing);

                while (!IsDayComing)
                {
                    yield return Stand(_lookout.forward);
                    ReachedLookout?.Invoke();

                    Meat meat = null;

                    while (!IsDayComing && (meat = Meat.FindNearestAvailable(transform.position)) == null)
                    {
                        yield return null;
                    }

                    if (meat == null)
                    {
                        break;
                    }

                    yield return Fetch(meat);

                    if (_carried != null)
                    {
                        yield return WalkPath(PathToDen(), _walkSpeed, null);
                        Destroy(_carried.gameObject);
                        _carried = null;
                        MeatTaken?.Invoke();

                        if (IsDayComing)
                        {
                            break;
                        }

                        yield return WalkPath(PathToLookout(), _walkSpeed, () => IsDayComing);
                    }
                    else if (!IsDayComing)
                    {
                        // The meat was gone before it got there: go back to the lookout
                        yield return WalkPath(new List<Vector3> { _lookout.position }, _walkSpeed, () => IsDayComing);
                    }
                }

                // The sun comes up: run back to the den
                yield return WalkPath(PathToDen(), _runSpeed, null);

                if (_carried != null)
                {
                    Destroy(_carried.gameObject);
                    _carried = null;
                }

                IsOutside = false;
                WentHome?.Invoke();

                while (_dayNight.IsNightTarget)
                {
                    yield return null;
                }
            }
        }

        private IEnumerator Fetch(Meat meat)
        {
            _lookAround = false;

            while (meat != null && meat.IsAvailable && !IsDayComing)
            {
                Vector3 toMeat = Flat(meat.transform.position - transform.position);

                if (toMeat.magnitude <= _eatDistance)
                {
                    break;
                }

                Vector3 goal = meat.transform.position - toMeat.normalized * (_eatDistance * 0.9f);
                Step(goal, _walkSpeed);
                yield return null;
            }

            if (meat == null || !meat.IsAvailable || IsDayComing)
            {
                yield break;
            }

            yield return TurnTowards(meat.transform.position - transform.position);

            // Sniff, bite and lift the meat
            _speed = 0f;
            _crouchTarget = 1f;
            _headPitchTarget = 70f;
            yield return new WaitForSeconds(1.1f);

            if (meat != null && meat.IsAvailable)
            {
                meat.Claim(_mouth);
                _carried = meat;
            }

            _headPitchTarget = 10f;
            _crouchTarget = 0f;
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator Stand(Vector3 facing)
        {
            _speed = 0f;
            yield return TurnTowards(facing);
            _headPitchTarget = 0f;
            _lookAround = true;
        }

        private IEnumerator TurnTowards(Vector3 direction)
        {
            direction = Flat(direction);

            if (direction.sqrMagnitude < 0.0001f)
            {
                yield break;
            }

            Quaternion goal = Quaternion.LookRotation(direction);

            while (Quaternion.Angle(transform.rotation, goal) > 2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, _turnSpeed * 0.6f * Time.deltaTime);
                _speed = 0.4f;
                yield return null;
            }

            _speed = 0f;
        }

        private IEnumerator WalkPath(List<Vector3> path, float speed, Func<bool> abort)
        {
            _lookAround = false;
            _headPitchTarget = 8f;

            foreach (Vector3 point in path)
            {
                while (Flat(point - transform.position).magnitude > 0.25f)
                {
                    if (abort != null && abort())
                    {
                        yield break;
                    }

                    Step(point, speed);
                    yield return null;
                }
            }

            _speed = 0f;
        }

        private void Step(Vector3 goal, float speed)
        {
            Vector3 direction = Flat(goal - transform.position);

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion look = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
            }

            // Slow down while turning sharply, so it walks in curves instead of sliding
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, direction.normalized));
            _speed = speed * Mathf.Lerp(0.25f, 1f, alignment);
            float stepLength = Mathf.Min(_speed * Time.deltaTime, direction.magnitude);
            transform.position += transform.forward * stepLength;
            SnapToGround();
        }

        private void SnapToGround()
        {
            Vector3 origin = transform.position + Vector3.up * 4f;

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 20f, _groundMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 position = transform.position;
                position.y = Mathf.Lerp(position.y, hit.point.y, 0.25f);
                transform.position = position;
            }
        }

        private List<Vector3> PathToLookout()
        {
            var path = new List<Vector3>();

            foreach (Transform point in _pathFromDen)
            {
                path.Add(point.position);
            }

            path.Add(_lookout.position);
            return path;
        }

        private List<Vector3> PathToDen()
        {
            var path = new List<Vector3>();

            for (int i = _pathFromDen.Length - 1; i >= 0; i--)
            {
                path.Add(_pathFromDen[i].position);
            }

            path.Add(_den.position);
            return path;
        }

        private static Vector3 Flat(Vector3 vector)
        {
            vector.y = 0f;
            return vector;
        }

        private void LateUpdate()
        {
            Animate();
        }

        private void Animate()
        {
            float dt = Time.deltaTime;
            float moving = Mathf.Clamp01(_speed / _walkSpeed);
            _gait += _speed * 3.2f * dt;

            float swing = Mathf.Sin(_gait) * 28f * Mathf.Min(moving, 1.3f);

            for (int i = 0; i < _legs.Length; i++)
            {
                Transform leg = _legs[i];

                if (leg == null)
                {
                    continue;
                }

                // Diagonal pairs move together: FL with BR, FR with BL
                float phase = i == 0 || i == 3 ? 1f : -1f;
                leg.localRotation = Rest(leg) * Quaternion.Euler(swing * phase, 0f, 0f);
            }

            float time = Time.time;
            _crouch = Mathf.MoveTowards(_crouch, _crouchTarget, dt * 2f);

            if (_body != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(_gait)) * 0.035f * moving + Mathf.Sin(time * 2.1f) * 0.006f;
                _body.localPosition = _bodyRestPosition + Vector3.up * (bob - 0.12f * _crouch);
                _body.localRotation = Rest(_body) * Quaternion.Euler(12f * _crouch * _pitchSign, 0f, 0f);
            }

            if (_head != null)
            {
                _headPitch = Mathf.MoveTowards(_headPitch, _headPitchTarget, dt * 90f);
                float yaw = 0f;
                float sniff = 0f;

                if (_lookAround)
                {
                    yaw = (Mathf.PerlinNoise(time * 0.25f, 3.1f) - 0.5f) * 90f;
                    sniff = Mathf.Max(0f, Mathf.Sin(time * 0.7f)) * 12f;
                }

                float nod = Mathf.Sin(_gait * 2f) * 3f * moving;
                _head.localRotation = Rest(_head) * Quaternion.Euler((_headPitch + sniff + nod) * _pitchSign, yaw, 0f);
            }

            if (_tail != null)
            {
                float sway = Mathf.Sin(time * 1.4f) * 10f + Mathf.Sin(_gait) * 12f * moving;
                _tail.localRotation = Rest(_tail) * Quaternion.Euler(-5f * moving * _pitchSign, sway, 0f);
            }
        }
    }
}
