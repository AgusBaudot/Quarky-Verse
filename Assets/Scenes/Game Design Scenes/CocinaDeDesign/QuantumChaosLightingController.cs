using System;
using UnityEngine;

public class QuantumChaosLightingController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Light _directionalLight;
    [SerializeField, Tooltip("Si se deja vacío, toma automáticamente el Skybox asignado en Lighting")]
    private Material _skyboxMaterial;

    [Header("Iluminación Sol (Día)")]
    [SerializeField] private Color _sunLightColor = new Color(1f, 0.92f, 0.78f);
    [SerializeField] private float _sunIntensity = 1.35f;
    [SerializeField] private Color _dayAmbientColor = new Color(0.45f, 0.52f, 0.68f);

    [Header("Iluminación Luna (Noche)")]
    [SerializeField] private Color _moonLightColor = new Color(0.45f, 0.72f, 1f);
    [SerializeField] private float _moonIntensity = 0.65f;
    [SerializeField] private Color _nightAmbientColor = new Color(0.16f, 0.14f, 0.28f);

    [Header("Opciones de Sincronización")]
    [SerializeField] private bool _syncRotation = true;
    [SerializeField] private bool _syncAmbientLight = true;
    [SerializeField, Tooltip("Destello extra de intensidad cuando ocurre un glitch cuántico")]
    private float _glitchIntensityBoost = 0.35f;

    private static readonly int CycleSpeedProp = Shader.PropertyToID("_CycleSpeed");
    private static readonly int ChaosAmountProp = Shader.PropertyToID("_ChaosAmount");

    private void Awake()
    {
        if (_directionalLight == null)
            _directionalLight = GetComponent<Light>();

        if (_skyboxMaterial == null)
            _skyboxMaterial = RenderSettings.skybox;
    }

    private void Update()
    {
        if (_directionalLight == null) return;

        Material mat = _skyboxMaterial != null ? _skyboxMaterial : RenderSettings.skybox;
        if (mat == null) return;

        float cycleSpeed = mat.HasProperty(CycleSpeedProp) ? mat.GetFloat(CycleSpeedProp) : 2.2f;
        float chaosAmount = mat.HasProperty(ChaosAmountProp) ? mat.GetFloat(ChaosAmountProp) : 1.0f;

        // Replica exacta del cálculo en QuantumChaosSkybox.shader (_Time.y == Time.time)
        float t = Time.time * cycleSpeed;

        float erraticWave = Mathf.Sin(t) + 0.45f * Mathf.Sin(t * 2.73f + 1.1f) + 0.25f * Mathf.Cos(t * 5.19f);
        float rawGlitch = Mathf.Sin(t * 3.7f) * Mathf.Cos(t * 6.3f);
        float glitchPulse = Mathf.SmoothStep(0.65f, 0.98f, rawGlitch) * chaosAmount;

        float swapFactor = Mathf.Clamp01(0.5f + 0.5f * (float)Math.Tanh(erraticWave * (1.4f + chaosAmount)));
        swapFactor = Mathf.Lerp(swapFactor, 1f - swapFactor, glitchPulse * 0.85f);

        // 1. Color e intensidad de la Directional Light
        Color targetColor = Color.Lerp(_sunLightColor, _moonLightColor, swapFactor);
        float targetIntensity = Mathf.Lerp(_sunIntensity, _moonIntensity, swapFactor) + (glitchPulse * _glitchIntensityBoost);

        _directionalLight.color = targetColor;
        _directionalLight.intensity = targetIntensity;

        // 2. Luz ambiental (mantiene legibles las sombras en modo noche)
        if (_syncAmbientLight)
        {
            RenderSettings.ambientLight = Color.Lerp(_dayAmbientColor, _nightAmbientColor, swapFactor);
        }

        // 3. Dirección de las sombras alineada con el astro dominante en el cielo
        if (_syncRotation)
        {
            float orbitAngle = t * 0.85f + Mathf.Sin(t * 1.9f) * 0.6f * chaosAmount;
            float tilt = Mathf.Sin(t * 0.6f) * 0.45f;

            Vector3 sunDir = new Vector3(
                Mathf.Cos(orbitAngle),
                0.42f + 0.32f * Mathf.Sin(orbitAngle * 1.3f),
                Mathf.Sin(orbitAngle) * Mathf.Cos(tilt)
            ).normalized;

            float moonAngle = orbitAngle + Mathf.PI + Mathf.Sin(t * 2.3f) * 1.1f * chaosAmount;
            Vector3 moonDir = new Vector3(
                Mathf.Cos(moonAngle),
                0.45f + 0.3f * Mathf.Cos(moonAngle * 1.2f),
                Mathf.Sin(moonAngle) * Mathf.Cos(-tilt)
            ).normalized;

            Vector3 activeBodyDir = Vector3.Lerp(sunDir, moonDir, swapFactor).normalized;

            // La luz apunta desde el astro hacia el suelo (-activeBodyDir)
            if (activeBodyDir.sqrMagnitude > 0.001f)
            {
                _directionalLight.transform.rotation = Quaternion.LookRotation(-activeBodyDir, Vector3.up);
            }
        }
    }
}