using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TutorialGuideLight : MonoBehaviour
{
    [Header("Persistencia (Opcional)")]
    [Tooltip("ID único para recordar que esta señal ya fue vista/usada (ej. Tutorial_Puerta_01). Déjalo vacío si solo importa durante la visita actual.")]
    public string uniqueID = "";

    [Header("Configuración de Luz")]
    [Tooltip("Luz 2D que pulsará para llamar la atención del jugador")]
    public Light2D targetLight;
    public float pulseSpeed = 2.5f;
    public float minIntensity = 0.6f;
    public float maxIntensity = 1.6f;

    [Header("Cierre Automático (Opcional)")]
    [Tooltip("Si está marcado, la luz se apagará automáticamente en cuanto el jugador entre en el trigger de este objeto")]
    public bool dismissOnPlayerEnter = false;

    private bool isDismissed = false;

    private void Start()
    {
        if (targetLight == null)
        {
            targetLight = GetComponentInChildren<Light2D>();
        }

        // Si ya fue completado anteriormente en GameManager, apagar desde el inicio
        if (!string.IsNullOrEmpty(uniqueID) && GameManager.Instance != null)
        {
            if (GameManager.Instance.IsEntityRegistered(uniqueID))
            {
                isDismissed = true;
                if (targetLight != null)
                {
                    targetLight.gameObject.SetActive(false);
                }
            }
        }
    }

    private void Update()
    {
        if (isDismissed || targetLight == null || !targetLight.gameObject.activeSelf) return;

        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
    }

    /// <summary>
    /// Llama a este método desde cualquier script (ej. al abrir una puerta, recoger un ítem o salir del casillero)
    /// para apagar la luz guía permanentemente.
    /// </summary>
    public void DismissLight()
    {
        if (isDismissed) return;
        isDismissed = true;

        if (targetLight != null)
        {
            targetLight.gameObject.SetActive(false);
        }

        if (!string.IsNullOrEmpty(uniqueID) && GameManager.Instance != null)
        {
            GameManager.Instance.RegisterEntity(uniqueID);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (dismissOnPlayerEnter && collision.CompareTag("Player"))
        {
            DismissLight();
        }
    }
}