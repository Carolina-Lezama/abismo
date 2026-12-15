using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Persistencia en Escena")]
    [Tooltip("ID único generado automáticamente. Si duplicas un enemigo (Ctrl+D), usa clic derecho en el componente -> Regenerar ID Único.")]
    public string uniqueID;

    [Header("Simulación de Patrulla entre Escenas")]
    [Tooltip("Segundos mínimos fuera de la escena para que el enemigo se desplace a otro punto del mapa")]
    public float minAwayTimeToRelocate = 2.5f;
    [Tooltip("Distancia mínima que mantendrá respecto al jugador/puerta al regresar para no bloquear la entrada")]
    public float safeSpawnClearance = 6.5f;
    [Tooltip("Radio máximo en el que puede haberse desplazado mientras estabas en otra sala")]
    public float offlineRoamRadius = 8.0f;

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

    [Header("Modo Persecución Implacable (Escena de Escape)")]
    [Tooltip("Si está activo, el enemigo detecta al jugador a cualquier distancia, nunca lo pierde de vista y no se teletransporta al activarse")]
    public bool relentlessChaseMode = false;
    [Tooltip("Velocidad a la que corre el enemigo durante la persecución implacable (el jugador corre a 7.5)")]
    public float relentlessChaseSpeed = 6.7f;

    [Header("Control de Orientación (Zona Muerta)")]
    [Tooltip("Margen horizontal mínimo para evitar parpadeos al girar si el jugador pasa justo arriba o abajo")]
    public float horizontalDeadZone = 0.25f;

    [Header("Estabilidad de Giro")]
    [Tooltip("Tiempo mínimo en segundos entre cada volteo horizontal para evitar que gire sobre sí mismo")]
    public float flipCooldown = 0.35f;
    private float lastFlipTime = -10f;
    private float currentFacingSign = 1f;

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
    private Vector3 baseScale = Vector3.one;


    [Header("Evasión de Obstáculos (Whiskers)")]
    [Tooltip("Capas físicas de bordes o mobiliario que los enemigos deben rodear")]
    public LayerMask solidObstacleLayer;
    [Tooltip("Distancia de los sensores frontales para esquivar esquinas")]
    public float whiskerLength = 1.1f;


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
        baseScale = new Vector3(
            Mathf.Abs(transform.localScale.x),
            Mathf.Abs(transform.localScale.y),
            Mathf.Abs(transform.localScale.z)
        );
        currentFacingSign = Mathf.Sign(transform.localScale.x);
        if (currentFacingSign == 0f) currentFacingSign = 1f;

        rb2D.gravityScale = 0f;
        rb2D.freezeRotation = true;

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    protected virtual void Start()
    {
        if (GameManager.Instance != null && !string.IsNullOrEmpty(uniqueID))
        {
            if (GameManager.Instance.IsEntityRegistered(uniqueID) || GameManager.Instance.IsEnemyDefeated(uniqueID))
            {
                isDead = true;
                GameManager.Instance.RegisterEntity(uniqueID);
                GameManager.Instance.RemoveEnemyState(uniqueID);
                Destroy(gameObject);
                return;
            }

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }

            if (!relentlessChaseMode && GameManager.Instance.TryGetEnemyState(uniqueID, out Vector3 savedPos, out float elapsedSeconds))
            {
                Vector3 finalPos = SimulateOfflineMovement(savedPos, elapsedSeconds);
                transform.position = finalPos;
                if (rb2D != null)
                {
                    rb2D.position = finalPos;
                }
            }
        }

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        currentHealth = maxHealth;
    }

    private Vector3 SimulateOfflineMovement(Vector3 lastPos, float elapsedSeconds)
    {
        Vector2 playerPos = playerTransform != null ? (Vector2)playerTransform.position : (Vector2)lastPos;
        float distToDoor = Vector2.Distance(lastPos, playerPos);

        if (elapsedSeconds < minAwayTimeToRelocate && distToDoor >= safeSpawnClearance)
        {
            return lastPos;
        }

        float maxTravel = Mathf.Clamp(elapsedSeconds * walkSpeed * 0.7f, 3.0f, offlineRoamRadius);

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(solidObstacleLayer);
        filter.useTriggers = false;
        RaycastHit2D[] hits = new RaycastHit2D[1];

        Vector2 bestCandidate = lastPos;
        float bestDistanceFromPlayer = distToDoor;

        for (int i = 0; i < 12; i++)
        {
            float dirX = Random.value < 0.5f ? -1f : 1f;
            float offsetX = dirX * Random.Range(2.5f, maxTravel);
            float offsetY = Random.Range(-1.2f, 1.2f);

            Vector2 candidate = (Vector2)lastPos + new Vector2(offsetX, offsetY);
            Vector2 toCandidate = candidate - (Vector2)lastPos;
            float rayDist = toCandidate.magnitude;

            if (rayDist > 0.1f && Physics2D.Raycast(lastPos, toCandidate.normalized, filter, hits, rayDist + 0.5f) == 0)
            {
                float candidateDistToPlayer = Vector2.Distance(candidate, playerPos);
                if (candidateDistToPlayer >= safeSpawnClearance)
                {
                    return new Vector3(candidate.x, candidate.y, lastPos.z);
                }

                if (candidateDistToPlayer > bestDistanceFromPlayer)
                {
                    bestDistanceFromPlayer = candidateDistToPlayer;
                    bestCandidate = candidate;
                }
            }
        }

        return new Vector3(bestCandidate.x, bestCandidate.y, lastPos.z);
    }

    protected virtual void OnDestroy()
    {
        if (!isDead && GameManager.Instance != null && !string.IsNullOrEmpty(uniqueID))
        {
            GameManager.Instance.SaveEnemyState(uniqueID, transform.position);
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
        if (relentlessChaseMode) return true;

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
        if (relentlessChaseMode) return false;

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

        float desiredSign = Mathf.Sign(deltaX);
        if (Mathf.Approximately(desiredSign, currentFacingSign)) return;
        if (Time.time - lastFlipTime < flipCooldown) return;

        currentFacingSign = desiredSign;
        lastFlipTime = Time.time;
        transform.localScale = new Vector3(baseScale.x * currentFacingSign, baseScale.y, baseScale.z);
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
        isDead = true;

        if (GameManager.Instance != null && !string.IsNullOrEmpty(uniqueID))
        {
            GameManager.Instance.RegisterEntity(uniqueID);
            GameManager.Instance.RemoveEnemyState(uniqueID);
        }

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

    /// <summary>
    /// Corrige el vector de movimiento usando 3 rayos frontales (centro, izquierda, derecha)
    /// para rodear esquinas y muebles sin quedarse atascado.
    /// </summary>
    protected Vector2 GetAvoidanceDirection(Vector2 desiredDirection)
    {
        if (desiredDirection.sqrMagnitude < 0.01f || solidObstacleLayer == 0)
            return desiredDirection;

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(solidObstacleLayer);
        filter.useTriggers = false;

        RaycastHit2D[] results = new RaycastHit2D[1];
        Vector2 origin = transform.position;

        if (Physics2D.Raycast(origin, desiredDirection, filter, results, whiskerLength) == 0)
            return desiredDirection;

        Vector2 leftDir = Quaternion.Euler(0, 0, 45f) * desiredDirection;
        Vector2 rightDir = Quaternion.Euler(0, 0, -45f) * desiredDirection;

        bool leftBlocked = Physics2D.Raycast(origin, leftDir, filter, results, whiskerLength) > 0;
        bool rightBlocked = Physics2D.Raycast(origin, rightDir, filter, results, whiskerLength) > 0;

        if (!leftBlocked && rightBlocked) return leftDir.normalized;
        if (!rightBlocked && leftBlocked) return rightDir.normalized;
        if (!leftBlocked && !rightBlocked) return leftDir.normalized;

        return (Quaternion.Euler(0, 0, 90f) * desiredDirection).normalized;
    }

    /// <summary>
    /// Genera un punto de divagación horizontal y comprueba que el trayecto esté libre de paredes.
    /// </summary>
    protected Vector2 PickSafeHorizontalWanderPoint(float maxHorizontalRadius, float maxVerticalOffset = 1.1f)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(solidObstacleLayer);
        filter.useTriggers = false;
        RaycastHit2D[] hits = new RaycastHit2D[1];

        Vector2 origin = transform.position;

        for (int i = 0; i < 8; i++)
        {
            float dirX = Random.value < 0.5f ? -1f : 1f;
            float offsetX = dirX * Random.Range(2.0f, maxHorizontalRadius);
            float offsetY = Random.Range(-maxVerticalOffset, maxVerticalOffset);

            Vector2 candidate = origin + new Vector2(offsetX, offsetY);
            Vector2 toCandidate = candidate - origin;
            float dist = toCandidate.magnitude;

            if (dist > 0.1f && Physics2D.Raycast(origin, toCandidate.normalized, filter, hits, dist + 0.5f) == 0)
            {
                return candidate;
            }
        }

        return origin + new Vector2(-currentFacingSign * 1.5f, 0f);
    }

    public void ActivateRelentlessChase(float customSpeed = -1f)
    {
        relentlessChaseMode = true;
        if (customSpeed > 0f)
        {
            relentlessChaseSpeed = customSpeed;
        }
    }
}