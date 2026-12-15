using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ChaseAmbushTrigger : MonoBehaviour
{
    [Header("Referencias de la Emboscada")]
    [Tooltip("Arrastra aquí el objeto padre ENTITIES (que empieza desactivado en la escena)")]
    public GameObject entitiesContainer;

    [Tooltip("Velocidad a la que perseguirán los infectados (el jugador corre a 7.5)")]
    public float chaseSpeed = 6.9f;

    [Header("Configuración del Jugador")]
    [Tooltip("Activa estamina infinita para el jugador en esta escena de escape")]
    public bool grantInfiniteStamina = true;

    [Header("Audio Opcional de Alarma / Emboscada")]
    public AudioClip ambushAlarmClip;

    private bool triggered = false;

    private void Awake()
    {
        // Asegurar que el jugador pueda atravesar esta pared sin chocar
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
    }

    private void Start()
    {
        // Garantizar que los enemigos empiecen ocultos/desactivados al entrar al pasillo
        if (entitiesContainer != null && !triggered)
        {
            entitiesContainer.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (triggered || !collision.CompareTag("Player")) return;
        triggered = true;

        // 1. Dar estamina infinita al jugador para la huida
        if (grantInfiniteStamina)
        {
            Player player = collision.GetComponent<Player>();
            if (player != null)
            {
                player.SetInfiniteStamina(true);
            }
        }

        // 2. Activar ENTITIES y poner a todos los enemigos en modo persecución implacable
        if (entitiesContainer != null)
        {
            entitiesContainer.SetActive(true);

            EnemyBase[] enemies = entitiesContainer.GetComponentsInChildren<EnemyBase>(true);
            foreach (EnemyBase enemy in enemies)
            {
                enemy.ActivateRelentlessChase(chaseSpeed);
            }
        }

        // 3. Reproducir sonido de impacto/alarma en 2D
        if (ambushAlarmClip != null)
        {
            GameObject audioObj = new GameObject("AmbushAlarmAudio");
            AudioSource source = audioObj.AddComponent<AudioSource>();
            source.clip = ambushAlarmClip;
            source.spatialBlend = 0f;
            source.Play();
            DontDestroyOnLoad(audioObj);
            Destroy(audioObj, ambushAlarmClip.length + 0.1f);
        }
    }
}