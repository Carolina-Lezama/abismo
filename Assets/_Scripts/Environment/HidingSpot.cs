using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(BoxCollider2D))]
public class HidingSpot : MonoBehaviour
{
    [Header("Textos de Interacción")]
    public string enterPrompt = "Esconderse";
    public string exitPrompt = "Salir del escondite";

    [Header("Señal Visual de Tutorial (Primer Uso)")]
    [Tooltip("ID único opcional para recordar que este casillero ya fue usado (ej. Tutorial_Casillero_01). Déjalo vacío en casilleros normales.")]
    public string tutorialUniqueID = "";
    [Tooltip("Luz 2D hija que rodea el casillero para guiar al jugador la primera vez")]
    public Light2D tutorialGuideLight;
    [Tooltip("Velocidad del pulso de brillo de la luz guía")]
    public float pulseSpeed = 2.5f;
    public float minPulseIntensity = 0.6f;
    public float maxPulseIntensity = 1.6f;

    [Header("Punto Interior (Opcional)")]
    [Tooltip("Posición exacta donde se centrará el jugador al ocultarse. Si se deja vacío, usará el centro de este objeto.")]
    public Transform hideAnchor;

    [Header("Audio Opcional")]
    public AudioClip enterClip;
    public AudioClip exitClip;

    private bool isPlayerInRange = false;
    private bool isOccupied = false;
    private bool hasBeenUsedOnce = false;
    private Player cachedPlayer;
    private Vector3 previousPlayerPosition;
    private AudioSource audioSource;

    private void Awake()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // Audio 2D claro
    }

    private void Start()
    {
        // Si tiene un ID de tutorial y ya fue registrado como usado en GameManager, apagar la luz desde el inicio
        if (!string.IsNullOrEmpty(tutorialUniqueID) && GameManager.Instance != null)
        {
            if (GameManager.Instance.IsEntityRegistered(tutorialUniqueID))
            {
                hasBeenUsedOnce = true;
                if (tutorialGuideLight != null)
                {
                    tutorialGuideLight.gameObject.SetActive(false);
                }
            }
        }
    }

    private void Update()
    {
        // Efecto de pulso suave en la luz guía mientras no haya sido usado por primera vez
        if (!hasBeenUsedOnce && tutorialGuideLight != null && tutorialGuideLight.gameObject.activeSelf)
        {
            float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            tutorialGuideLight.intensity = Mathf.Lerp(minPulseIntensity, maxPulseIntensity, t);
        }

        // Si el jugador está escondido aquí adentro, permitir salir con E
        if (isOccupied && cachedPlayer != null)
        {
            if (IsUIBlocking()) return;

            if (Input.GetKeyDown(KeyCode.E))
            {
                ExitHidingSpot();
            }
            return;
        }

        // Si el jugador está fuera pero dentro del rectángulo Trigger
        if (isPlayerInRange && cachedPlayer != null && !EnemyBase.isPlayerHidden)
        {
            if (IsUIBlocking()) return;

            if (Input.GetKeyDown(KeyCode.E))
            {
                EnterHidingSpot();
            }
        }
    }

    private void EnterHidingSpot()
    {
        isOccupied = true;
        previousPlayerPosition = cachedPlayer.transform.position;

        Vector3 targetPos = hideAnchor != null ? hideAnchor.position : transform.position;
        cachedPlayer.SetHiddenState(true, targetPos);

        if (audioSource != null && enterClip != null)
        {
            audioSource.PlayOneShot(enterClip);
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowPrompt(exitPrompt);
        }
    }

    private void ExitHidingSpot()
    {
        isOccupied = false;
        cachedPlayer.SetHiddenState(false, previousPlayerPosition);

        // Apagar definitivamente la luz guía tras usarlo y salir por primera vez
        if (!hasBeenUsedOnce)
        {
            hasBeenUsedOnce = true;

            if (tutorialGuideLight != null)
            {
                tutorialGuideLight.gameObject.SetActive(false);
            }

            if (!string.IsNullOrEmpty(tutorialUniqueID) && GameManager.Instance != null)
            {
                GameManager.Instance.RegisterEntity(tutorialUniqueID);
            }
        }

        if (audioSource != null && exitClip != null)
        {
            audioSource.PlayOneShot(exitClip);
        }

        if (DialogueManager.Instance != null)
        {
            if (isPlayerInRange)
            {
                DialogueManager.Instance.ShowPrompt(enterPrompt);
            }
            else
            {
                DialogueManager.Instance.HidePrompt();
            }
        }
    }

    private bool IsUIBlocking()
    {
        bool dialogueBlocking = DialogueManager.Instance != null && DialogueManager.Instance.IsImageBlockingPlayer();
        bool inventoryBlocking = InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen();
        return dialogueBlocking || inventoryBlocking;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Player player = collision.GetComponent<Player>();
            if (player != null)
            {
                cachedPlayer = player;
                isPlayerInRange = true;

                if (!isOccupied && DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.ShowPrompt(enterPrompt);
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && !isOccupied)
        {
            isPlayerInRange = false;
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.HidePrompt();
            }
        }
    }
}