using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public sealed class SnowfallWind : MonoBehaviour
{
    [Header("Wind Settings")] [SerializeField]
    private float baseWind = 0.2f;

    [SerializeField, Min(0f)] private float windStrength = 0.65f;
    [SerializeField, Min(0f)] private float windFrequency = 0.08f;
    [SerializeField, Min(0.01f)] private float smoothTime = 2f;

    private ParticleSystem _particles;

    private float _noiseOffset;
    private float _currentWind;
    private float _windVelocity;

    private void Awake()
    {
        _particles = GetComponent<ParticleSystem>();

        _noiseOffset = Random.Range(0f, 1000f);
        _currentWind = baseWind;

        var velocity = _particles.velocityOverLifetime;

        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(_noiseOffset, Time.time * windFrequency);
        float targetWind = baseWind + (noise * 2f - 1f) * windStrength;
        _currentWind = Mathf.SmoothDamp(_currentWind, targetWind, ref _windVelocity, smoothTime);
        
        var velocity = _particles.velocityOverLifetime;
        velocity.x = _currentWind;
    }
}