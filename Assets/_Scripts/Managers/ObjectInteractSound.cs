using UnityEngine;
using System.Collections;

[RequireComponent(typeof(AudioSource))]
public class ObjectInteractSound : MonoBehaviour
{
    private AudioSource audioSource;

    [Header("Configuración de Audio")]
    public AudioClip soundClip;
    
    [Tooltip("Tiempo total que durará el efecto sonoro al interactuar (ej. 3 segundos)")]
    public float targetDuration = 3f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // Sonido 3D espacial si deseas que se atenúe con la distancia
    }

    // Método público que llamaremos cuando el jugador interactúe con el objeto
    public void TriggerInteractSound()
    {
        if (soundClip != null && audioSource != null)
        {
            // Detenemos cualquier reproducción previa por si interactúan rápido
            StopAllCoroutines();
            StartCoroutine(PlaySoundForSecondsRoutine());
        }
    }

    IEnumerator PlaySoundForSecondsRoutine()
    {
        float elapsedTimer = 0f;
        
        // Como tu pista dura 1 segundo y quieres que dure 3 segundos, 
        // repetiremos el clip de forma controlada durante el tiempo objetivo.
        while (elapsedTimer < targetDuration)
        {
            audioSource.PlayOneShot(soundClip);
            
            // Esperamos lo que dura el clip (o 1 segundo por defecto) antes de repetirlo
            float waitTime = soundClip != null ? soundClip.length : 1f;
            yield return new WaitForSeconds(waitTime);
            
            elapsedTimer += waitTime;
        }
    }
}