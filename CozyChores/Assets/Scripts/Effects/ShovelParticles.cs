using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public sealed class ShovelParticles : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerShovel shovel;

    [Header("Emission Settings")]
    [SerializeField, Min(0f)] private float particlesPerVolume = 120f;

    [SerializeField, Min(1)] private int maxParticlesPerEmission = 12;

    [Header("Spawn Settings")]
    [SerializeField, Min(0f)] private float spawnHeight = 0.12f;

    [SerializeField, Min(0f)] private float horizontalSpread = 0.57f;

    [Header("Velocity Settings")]
    [SerializeField] private float forwardSpeed = 0.8f;

    [SerializeField] private float sideSpeed = 3f;
    [SerializeField] private Vector2 verticalSpeed = new Vector2(0.7f, 1.9f);

    private ParticleSystem _particles;
    private float _emissionRemainder;

    private void Awake()
    {
        _particles = GetComponent<ParticleSystem>();
    }

    private void OnEnable()
    {
        if (shovel == null)
        {
            Debug.Log("PlayerShovel is not assigned.", this);
            enabled = false;
            return;
        }

        shovel.SnowCleared += OnSnowCleared;
    }

    private void OnDisable()
    {
        if (shovel != null)
            shovel.SnowCleared -= OnSnowCleared;

        _emissionRemainder = 0f;
    }

    private void OnSnowCleared(Vector3 position, Vector3 forward, float removedVolume)
    {
        _emissionRemainder += removedVolume * particlesPerVolume;
        int requestedCount = Mathf.FloorToInt(_emissionRemainder);

        if (requestedCount <= 0)
            return;

        _emissionRemainder -= requestedCount;
        int count = Mathf.Min(requestedCount, maxParticlesPerEmission);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        for (int i = 0; i < count; i++)
            EmitParticle(position, forward, right);
    }

    private void EmitParticle(Vector3 position, Vector3 forward, Vector3 right)
    {
        float side = Random.Range(-horizontalSpread, horizontalSpread);
        float upwardSpeed = Random.Range(verticalSpeed.x, verticalSpeed.y);
        Vector3 offset = right * side;
        Vector3 spawnPosition = position + offset + Vector3.up * spawnHeight;
        Vector3 velocity = forward * forwardSpeed + offset * sideSpeed + Vector3.up * upwardSpeed;

        ParticleSystem.EmitParams emitParams = new()
        {
            position = spawnPosition,
            velocity = velocity
        };

        _particles.Emit(emitParams, 1);
    }
}