using UnityEngine;
using System;

public class Player : MonoBehaviour
{
    [Header("Estadísticas Base")]
    public int maxHealth = 100;
    public int currentHealth;
    public float maxEnergy = 100f; // Usado como Estamina
    public float currentEnergy;

    public event Action<float> OnHealthChanged;
    public event Action<float> OnEnergyChanged;

    [Header("Movimiento Top-Down")]
    public float walkSpeed = 4f;
    public float runSpeed = 7.5f;

    [Header("Configuración de Retroceso")]
    [Tooltip("Multiplicador de velocidad al retroceder mirando al lado opuesto (ej. 0.8 = 20% más lento)")]
    public float backwardsSpeedMultiplier = 0.8f;
    private bool isMovingBackwards = false;

    [Header("Sistema de Estamina / Correr")]
    public float staminaDrainRate = 25f; // Estamina consumida por segundo
    public float staminaRegenRate = 15f; // Estamina regenerada por segundo
    public float regenDelay = 0.8f;      // Espera antes de empezar a regenerar

    private float regenTimer;
    private bool isRunning;

    private Rigidbody2D rb2D;
    private Vector2 moveInput;
    private int facingDirection = 1;
    private Animator anim;

    private AudioSource footstepAudio;

    [Header("Sonidos de Pasos")]
    public AudioClip walkClip; // Pista MP3 para caminar
    public AudioClip runClip;  // Pista MP3 para correr

    private Interactable currentInteractable;
    private FlashlightAim flashlightAim;

    void Start()
    {
        rb2D = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        footstepAudio = GetComponent<AudioSource>();
        flashlightAim = GetComponent<FlashlightAim>();

        // Cargar estadísticas y posición desde GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadPlayerStats(this);
            PositionPlayerAtSpawnPoint();
        }
        else
        {
            currentHealth = maxHealth;
            currentEnergy = maxEnergy;
        }

        OnHealthChanged?.Invoke((float)currentHealth / maxHealth);
        OnEnergyChanged?.Invoke(currentEnergy / maxEnergy);
    }

void Update()
    {
        // Detectar caída al vacío
        if (transform.position.y < -15f)
        {
            Die();
        }

        // --- BLOQUEO DE ACCIÓN Y UI ---
        if (IsUIBlockingPlayer())
        {
            StopMovementAndAudio();
            return;
        }

        // Leer entrada de movimiento
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");

        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        bool wantsToRun = Input.GetKey(KeyCode.LeftShift);

        // Detección de Retroceso
        int currentFacing = (int)Mathf.Sign(transform.localScale.x);
        isMovingBackwards = isMoving && (moveInput.x * currentFacing < -0.1f);

        // Lógica de Correr y Estamina
        if (wantsToRun && isMoving && currentEnergy > 0f)
        {
            isRunning = true;
            currentEnergy -= staminaDrainRate * Time.deltaTime;
            currentEnergy = Mathf.Max(currentEnergy, 0f);
            regenTimer = regenDelay;

            OnEnergyChanged?.Invoke(currentEnergy / maxEnergy);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SavePlayerStats(currentHealth, currentEnergy);
            }
        }
        else
        {
            isRunning = false;
            if (currentEnergy < maxEnergy)
            {
                if (regenTimer > 0f) regenTimer -= Time.deltaTime;
                else
                {
                    currentEnergy += staminaRegenRate * Time.deltaTime;
                    currentEnergy = Mathf.Min(currentEnergy, maxEnergy);
                    OnEnergyChanged?.Invoke(currentEnergy / maxEnergy);

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.SavePlayerStats(currentHealth, currentEnergy);
                    }
                }
            }
        }

        // Control del sonido de pasos
        HandleFootsteps(isMoving);

        // --- CONTROL DEL ANIMATOR CON MULTIPLICADOR ---
        if (anim != null)
        {
            anim.speed = 1f; // Mantenemos la velocidad global del Animator siempre en 1
            anim.SetFloat("Speed", moveInput.sqrMagnitude);
            anim.SetBool("isRunning", isRunning);

            // Enviamos la dirección de la animación (-0.8f para retroceder, 1f para avanzar)
            float targetAnimSpeed = isMovingBackwards ? -backwardsSpeedMultiplier : 1f;
            anim.SetFloat("AnimSpeed", targetAnimSpeed);
        }

        // Orientación con linterna activa/inactiva
        bool isFlashlightActive = flashlightAim != null && 
                                 flashlightAim.flashlightLightObject != null && 
                                 flashlightAim.flashlightLightObject.activeInHierarchy;

        if (!isFlashlightActive && moveInput.x != 0)
        {
            facingDirection = (int)Mathf.Sign(moveInput.x);
            transform.localScale = new Vector3(facingDirection, 1, 1);
        }

        // --- SISTEMA DE INTERACCIÓN ---
        HandleInteraction();
    }

    private void FixedUpdate()
    {
        if (IsUIBlockingPlayer())
        {
            rb2D.linearVelocity = Vector2.zero;
            return;
        }

        float baseSpeed = isRunning ? runSpeed : walkSpeed;

        // FASE 2: Aplicar penalización de velocidad al retroceder
        float speedMultiplier = isMovingBackwards ? backwardsSpeedMultiplier : 1f;

        rb2D.linearVelocity = moveInput.normalized * (baseSpeed * speedMultiplier);
    }

    private bool IsUIBlockingPlayer()
    {
        bool dialogueBlocking = DialogueManager.Instance != null && DialogueManager.Instance.IsImageBlockingPlayer();
        bool inventoryBlocking = InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen();

        return dialogueBlocking || inventoryBlocking;
    }

    private void StopMovementAndAudio()
    {
        moveInput = Vector2.zero;
        isRunning = false;
        isMovingBackwards = false;

        if (rb2D != null)
        {
            rb2D.linearVelocity = Vector2.zero;
        }

        if (footstepAudio != null)
        {
            if (footstepAudio.isPlaying) footstepAudio.Stop();
            footstepAudio.pitch = 1.0f;
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetFloat("Speed", 0f);
            anim.SetBool("isRunning", false);
        }
    }

    private void HandleInteraction()
    {
        if (DialogueManager.Instance == null) return;

        if (DialogueManager.Instance.IsMessageActive())
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
            {
                DialogueManager.Instance.HideMessage();

                if (currentInteractable != null)
                {
                    DialogueManager.Instance.ShowPrompt(currentInteractable.promptAction);
                }
            }
            return;
        }

        if (currentInteractable != null && Input.GetKeyDown(KeyCode.E))
        {
            currentInteractable.ExecuteAction();
        }
    }

    private void HandleFootsteps(bool isMoving)
    {
        if (footstepAudio == null) return;

        if (isMoving)
        {
            AudioClip targetClip = isRunning ? runClip : walkClip;
            if (targetClip == null) return;

            // FASE 3: Sincronizar el ritmo/pitch del audio con la velocidad de retroceso
            footstepAudio.pitch = isMovingBackwards ? backwardsSpeedMultiplier : 1.0f;

            if (footstepAudio.clip != targetClip || !footstepAudio.isPlaying)
            {
                footstepAudio.clip = targetClip;
                footstepAudio.Play();
            }
        }
        else
        {
            if (footstepAudio.isPlaying)
            {
                footstepAudio.Stop();
            }
            footstepAudio.pitch = 1.0f; // Restaurar el pitch original al detenerse
        }
    }

    private void PositionPlayerAtSpawnPoint()
    {
        if (GameManager.Instance == null) return;

        string targetID = GameManager.Instance.targetSpawnPointID;

        if (string.IsNullOrEmpty(targetID)) return;

        SpawnPoint[] spawnPoints = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);

        foreach (SpawnPoint sp in spawnPoints)
        {
            if (sp.spawnPointID == targetID)
            {
                transform.position = sp.transform.position;
                break;
            }
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        OnHealthChanged?.Invoke((float)currentHealth / maxHealth);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SavePlayerStats(currentHealth, currentEnergy);
        }

        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        GameManager.Instance.RespawnPlayer(this.gameObject);
    }

    public void ResetStats()
    {
        currentHealth = maxHealth;
        currentEnergy = maxEnergy;
        isRunning = false;

        OnHealthChanged?.Invoke(1f);
        OnEnergyChanged?.Invoke(1f);

        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool("isRunning", false);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable"))
        {
            Interactable interactable = collision.GetComponent<Interactable>();
            if (interactable != null)
            {
                currentInteractable = interactable;
                if (DialogueManager.Instance != null && !DialogueManager.Instance.IsMessageActive())
                {
                    DialogueManager.Instance.ShowPrompt(currentInteractable.promptAction);
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable"))
        {
            Interactable interactable = collision.GetComponent<Interactable>();
            if (interactable != null && interactable == currentInteractable)
            {
                currentInteractable = null;
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.HidePrompt();
                }
            }
        }
    }
}