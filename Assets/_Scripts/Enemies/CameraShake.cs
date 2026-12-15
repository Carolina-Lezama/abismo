using UnityEngine;
using Unity.Cinemachine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    private CinemachineBasicMultiChannelPerlin perlinNoise;
    private float shakeTimer = 0f;
    private float initialIntensity = 0f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        // Buscar el módulo de ruido en la CinemachineCamera de la escena
        perlinNoise = FindFirstObjectByType<CinemachineBasicMultiChannelPerlin>();
        if (perlinNoise != null)
        {
            perlinNoise.AmplitudeGain = 0f;
        }
    }

    public void Shake(float intensity, float duration)
    {
        if (perlinNoise == null) return;
        if (shakeTimer > 0f && intensity < initialIntensity) return;

        // Multiplicamos por 4 para adaptar las intensidades (ej. 0.35 -> 1.4 de amplitud)
        initialIntensity = intensity * 4f;
        shakeTimer = duration;
        perlinNoise.AmplitudeGain = initialIntensity;
    }

    private void Update()
    {
        if (perlinNoise == null) return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            if (shakeTimer <= 0f)
            {
                perlinNoise.AmplitudeGain = 0f;
            }
        }
    }
}