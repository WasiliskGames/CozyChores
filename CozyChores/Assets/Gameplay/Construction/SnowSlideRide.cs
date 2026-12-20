using System;
using UnityEngine;

[RequireComponent(typeof(SnowBuildSite))]
public sealed class SnowSlideRide : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform tube;

    [Header("Ride")]
    [SerializeField, Min(1f)] private float topSpeed = 9f;
    [SerializeField, Min(0.1f)] private float acceleration = 5f;
    [SerializeField, Min(0.1f)] private float braking = 6f;
    [SerializeField, Min(0f)] private float stairHeight = 0.72f;

    private SnowBuildSite _site;
    private CharacterController _rider;
    private float _speed;
    private float _elapsed;

    public bool HasRidden { get; private set; }
    public event Action RideStarted;
    public event Action Finished;

    private void Awake()
    {
        _site = GetComponent<SnowBuildSite>();
    }

    private void OnDisable()
    {
        StopRide();
    }

    public bool CanRide(CharacterController player)
    {
        if (!isActiveAndEnabled || !_site.IsComplete || tube == null || _rider != null || !player.isGrounded)
            return false;

        Vector3 p = transform.InverseTransformPoint(player.transform.position);
        return Mathf.Abs(p.x) < 0.66f && p.z >= 1.1f && p.z <= 2.85f && Mathf.Abs(p.y - 3.96f) < 0.22f;
    }

    public void Walk(CharacterController player, Vector3 motion)
    {
        Vector3 p = transform.InverseTransformPoint(player.transform.position);
        float step = player.stepOffset;
        bool stairs = isActiveAndEnabled && _site.IsComplete && Mathf.Abs(p.x) < 0.9f &&
                      p.z > 2.45f && p.z < 6.1f && Vector3.Dot(motion, transform.forward) < 0f;
        if (stairs)
            player.stepOffset = Mathf.Min(player.height, stairHeight);

        player.Move(motion);

        if (stairs)
            player.stepOffset = step;
    }

    public void BeginRide(CharacterController player)
    {
        if (!CanRide(player))
            return;

        _rider = player;
        _elapsed = 0f;
        _speed = 2f;
        tube.gameObject.SetActive(true);
        UpdateTube();
        RideStarted?.Invoke();
    }

    public bool Ride(CharacterController player, float deltaTime)
    {
        if (_rider != player)
            return false;

        while (deltaTime > 0f)
        {
            float step = Mathf.Min(deltaTime, 0.016f);
            deltaTime -= step;
            _elapsed += step;
            Vector3 p = transform.InverseTransformPoint(player.transform.position);
            bool brakingZone = p.z <= -6.3f;
            _speed = Mathf.MoveTowards(_speed, brakingZone ? 0f : topSpeed, (brakingZone ? braking : acceleration) * step);
            float center = Mathf.Clamp(-p.x * 6f, -2f, 2f);
            Vector3 velocity = transform.right * center - transform.forward * _speed;
            velocity.y = -Mathf.Max(2f, _speed * 0.75f);
            CollisionFlags flags = player.Move(velocity * step);
            if (_speed <= 0f || _elapsed > 6f || (flags & CollisionFlags.Sides) != 0)
            {
                StopRide();
                if (brakingZone)
                {
                    HasRidden = true;
                    Finished?.Invoke();
                }

                return false;
            }
        }

        UpdateTube();
        return true;
    }

    private void UpdateTube()
    {
        Vector3 p = transform.InverseTransformPoint(_rider.transform.position);
        float pitch = 31f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 0.6f, p.z)) *
                      Mathf.InverseLerp(-4.9f, -4f, p.z);
        tube.position = _rider.transform.position - Vector3.up * 0.25f;
        tube.rotation = transform.rotation * Quaternion.Euler(-pitch, 0f, 0f);
    }

    public void StopRide()
    {
        _rider = null;
        if (tube != null)
            tube.gameObject.SetActive(false);
    }
}
