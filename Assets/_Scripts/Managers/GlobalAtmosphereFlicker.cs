using UnityEngine;
using UnityEngine.Rendering.Universal; // Necesario para controlar la Light 2D

public class GlobalAtmosphereFlicker : MonoBehaviour
{
    private Light2D globalLight;

    [Header("Configuración de Intensidad Global")]
    [Tooltip("La intensidad base de la oscuridad (ej. 0.05)")]
    public float baseIntensity = 0.5f;

    [Tooltip("Qué tanto sube y baja la intensidad respecto a la base")]
    public float fluctuationAmount = 0.02f;

    [Tooltip("Velocidad con la que oscila la luz")]
    public float pulseSpeed = 1.5f;

    [Header("Efecto de parpadeo rápido (Ocasional)")]
    public bool enableGlitch = true;
    public float glitchChance = 0.02f; // Probabilidad de un parpadeo rápido por frame

    void Start()
    {
        globalLight = GetComponent<Light2D>();
    }

    void Update()
    {
        if (globalLight == null) return;

        // Creamos una fluctuación suave usando la función Seno combinada con el tiempo
        float wave = Mathf.Sin(Time.time * pulseSpeed) * fluctuationAmount;

        // Aplicamos la variación base
        float targetIntensity = baseIntensity + wave;

        // Ocasionalmente hacemos un parpadeo rápido tipo "falla de energía"
        if (enableGlitch && Random.value < glitchChance)
        {
            targetIntensity += Random.Range(-0.03f, 0.04f);
        }

        // Nos aseguramos de que la intensidad nunca baje de 0 ni suba demasiado
        globalLight.intensity = Mathf.Clamp(targetIntensity, 0.01f, 0.2f);
    }
}