using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(AudioSource))]
public class LightAudioEffect : MonoBehaviour
{
    private AudioSource audioSource;
    private FlickeringLight2D flickerScript; // Por si tiene el script de parpadeo

    [Header("Variaciones de Sonido de Luz")]
    public AudioClip[] lightSoundVersions; // Arrastra aquí tus 2 versiones de audio

    [Header("Configuración de Reproducción al Azar")]
    [Range(0f, 1f)]
    public float soundProbability = 0.3f; // Probabilidad de que suene en cada ciclo de parpadeo
    public float minTimeBetweenSounds = 2f;
    private float soundTimer;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        flickerScript = GetComponent<FlickeringLight2D>();
    }

    void Update()
    {
        soundTimer += Time.deltaTime;

        // Si la luz tiene asignado el script de parpadeo y queremos añadir sonido aleatorio
        if (lightSoundVersions != null && lightSoundVersions.Length > 0)
        {
            // Ocasionalmente reproducimos un sonido al azar si ha pasado el tiempo mínimo
            if (soundTimer >= minTimeBetweenSounds && Random.value < soundProbability)
            {
                PlayRandomLightSound();
                soundTimer = 0f;
                minTimeBetweenSounds = Random.Range(3f, 7f); // Tiempo aleatorio para el próximo sonido
            }
        }
    }

    public void PlayRandomLightSound()
    {
        if (lightSoundVersions.Length == 0 || audioSource == null) return;

        // Elegir un índice al azar entre las versiones disponibles (0 o 1)
        int randomIndex = Random.Range(0, lightSoundVersions.Length);
        AudioClip selectedClip = lightSoundVersions[randomIndex];

        // Reproducir el sonido seleccionado con un toque sutil de variación en el tono (Pitch)
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(selectedClip);
    }
}