using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Persistencia en Escena")]
    [Tooltip("ID único generado automáticamente. Si duplicas un enemigo (Ctrl+D), usa clic derecho en el componente -> Regenerar ID Único.")]
    public string uniqueID;

    [Header("Estadísticas Base")]
    public int maxHealth = 60;
    public int currentHealth;
    public float walkSpeed = 1.8f;

    [Header("Radios de Detección y Divagación")]
    [Tooltip("Radio cercano en el que el enemigo detecta al jugador")]
    public float detectionRange = 5.0f;

    [Tooltip("Multiplicador de detección si el jugador lleva la linterna encendida")]
    public float flashlightDetectionMultiplier = 1.25f;

    [Tooltip("Si el jugador se aleja más allá de este radio durante una persecución, el enemigo deja de seguirlo y vuelve a divagar")]
    public float loseSightRange = 9.5f;

    [Header("Control de Orientación (Zona Muerta)")]
    [Tooltip("Margen horizontal mínimo para evitar parpadeos al girar si el jugador pasa justo arriba o abajo")]
    public float horizontalDeadZone = 0.25f;

    [Header("Feedback Visual")]
    public Color damageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    public float flashDuration = 0.12f;

    // Estado global compartido cuando el jugador se oculta en un casillero
    public static bool isPlayerHidden = false;

    protected Rigidbody2D rb2D;
    protected Animator anim;
    protected SpriteRenderer spriteRenderer;
    protected Transform playerTransform;

    protected bool isDead = false;
    protected bool isFrozenByUI = false;
    private Color originalColor = Color.white;

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(uniqueID))
        {
            uniqueID = System.Guid.NewGuid().ToString();
        }
    }

    [ContextMenu("Regenerar ID Único")]
    public void RegenerateUniqueID()
    {
        uniqueID = System.Guid.NewGuid().ToString();
    }

    protected virtual void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb2D.gravityScale = 0f;
        rb2D.freezeRotation = true;

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    protected virtual void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsEnemyDefeated(uniqueID))
        {
            Destroy(gameObject);
            return;
        }

        currentHealth = maxHealth;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    protected virtual void Update()
    {
        if (isDead) return;

        // Pausa automática si el jugador tiene abierto el inventario o inspecciona un objeto
        if (IsUIBlocking())
        {
            if (!isFrozenByUI)
            {
                FreezeEnemy();
                isFrozenByUI = true;
            }
            return;
        }
        else if (isFrozenByUI)
        {
            UnfreezeEnemy();
            isFrozenByUI = false;
        }

        UpdateAI();
    }

    protected abstract void UpdateAI();

    #region Sensores por Radio y Sigilo

    /// <summary>
    /// Devuelve true si el jugador no está escondido y se encuentra dentro del radio cercano.
    /// </summary>
    protected bool CanSeePlayer()
    {
        if (playerTransform == null || isPlayerHidden) return false;

        float effectiveRange = detectionRange;
        if (FlashlightController.Instance != null && FlashlightController.Instance.isOn)
        {
            effectiveRange *= flashlightDetectionMultiplier;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        return distanceToPlayer <= effectiveRange;
    }

    /// <summary>
    /// Devuelve true si el jugador se escondió en un casillero o se alejó más allá de loseSightRange.
    /// </summary>
    protected bool HasLostPlayer()
    {
        if (playerTransform == null || isPlayerHidden) return true;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        return distanceToPlayer > loseSightRange;
    }

    /// <summary>
    /// Orienta el sprite horizontalmente hacia targetX respetando la zona muerta.
    /// </summary>
    protected void FlipTowards(float targetX)
    {
        float deltaX = targetX - transform.position.x;
        if (Mathf.Abs(deltaX) < horizontalDeadZone) return;

        float directionSign = Mathf.Sign(deltaX);
        transform.localScale = new Vector3(directionSign, 1f, 1f);
    }

    #endregion

    #region Eventos de Animación Base

    public virtual void EnableAttackHitbox() { }
    public virtual void DisableAttackHitbox() { }

    #endregion

    #region Salud, Daño y Muerte

    public virtual void TakeDamage(int amount)
    {
        if (isDead) return;

        currentHealth -= amount;
        currentHealth = Mathf.Max(currentHealth, 0);

        if (spriteRenderer != null)
        {
            StopCoroutine(nameof(DamageFlashRoutine));
            StartCoroutine(nameof(DamageFlashRoutine));
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator DamageFlashRoutine()
    {
        spriteRenderer.color = damageFlashColor;
        yield return new WaitForSeconds(flashDuration);
        if (!isDead && spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }

    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;

        rb2D.linearVelocity = Vector2.zero;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in colliders)
        {
            col.enabled = false;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterDefeatedEnemy(uniqueID);
        }

        OnEnemyDeath();
    }

    protected virtual void OnEnemyDeath()
    {
        Destroy(gameObject, 0.35f);
    }

    #endregion

    #region Bloqueo de UI

    protected bool IsUIBlocking()
    {
        bool dialogueBlocking = DialogueManager.Instance != null && DialogueManager.Instance.IsImageBlockingPlayer();
        bool inventoryBlocking = InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen();
        return dialogueBlocking || inventoryBlocking;
    }

    protected virtual void FreezeEnemy()
    {
        if (rb2D != null) rb2D.linearVelocity = Vector2.zero;
        if (anim != null) anim.speed = 0f;
    }

    protected virtual void UnfreezeEnemy()
    {
        if (anim != null) anim.speed = 1f;
    }

    #endregion

    #region Gizmos de Depuración en Editor

    protected virtual void OnDrawGizmosSelected()
    {
        // Círculo amarillo: Radio cercano de detección
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Círculo rojo tenue: Radio límite antes de perder al jugador y volver a divagar
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.65f);
        Gizmos.DrawWireSphere(transform.position, loseSightRange);
    }

    #endregion
}