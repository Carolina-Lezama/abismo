using UnityEngine;
using UnityEngine.Rendering.Universal; // Librería obligatoria para controlar Luces 2D

public class FlickeringLight2D : MonoBehaviour
{
    private Light2D targetLight;
    
    [Header("Intensidad de la luz")]
    public float minIntensity = 0.5f;
    public float maxIntensity = 2.0f;
    
    [Header("Efecto de Fallo (Apagón)")]
    [Tooltip("Probabilidad de que la luz se apague por completo (0 = nunca, 1 = siempre)")]
    public float glitchProbability = 0.1f; 
    
    [Header("Velocidad del parpadeo")]
    public float minFlickerDelay = 0.05f;
    public float maxFlickerDelay = 0.2f;

    private float timer;
    private float currentDelay;

    void Start()
    {
        // Obtenemos el componente de luz del objeto
        targetLight = GetComponent<Light2D>();
        SetRandomDelay();
    }

    void Update()
    {
        if (targetLight == null) return;

        timer += Time.deltaTime;
        
        // Cuando el temporizador alcanza el tiempo límite, cambiamos la luz
        if (timer >= currentDelay)
        {
            // Probabilidad de "Glitch" (la luz se apaga repentinamente)
            if (Random.value < glitchProbability)
            {
                targetLight.intensity = 0f; 
            }
            else
            {
                // Parpadeo normal entre los valores asignados
                targetLight.intensity = Random.Range(minIntensity, maxIntensity);
            }
            
            // Reseteamos el temporizador con un nuevo tiempo aleatorio
            SetRandomDelay();
        }
    }

    private void SetRandomDelay()
    {
        timer = 0f;
        currentDelay = Random.Range(minFlickerDelay, maxFlickerDelay);
    }
}