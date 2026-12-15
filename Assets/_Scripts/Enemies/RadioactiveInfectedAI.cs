using UnityEngine;

public class RadioactiveInfectedAI : EnemyBase
{
    private enum InfectedState
    {
        Wander,         // Divagando lentamente
        DesperateRush,  // Carrera violenta hacia el jugador
        Attack,         // Ejecutando zarpazo
        Recovery        // Congelado en Idle recuperándose tras atacar
    }

    [Header("Divagación (Patrulla Libre)")]
    [Tooltip("Radio alrededor de su posición actual para elegir puntos al divagar")]
    public float wanderRadius = 3.5f;
    [Tooltip("Tiempo que espera quieto antes de caminar a otro punto")]
    public float wanderWaitTime = 2.0f;

    [Header("Arremetida Desesperada")]
    [Tooltip("Velocidad de carrera al detectar al jugador")]
    public float rushSpeed = 6.8f;
    [Tooltip("Multiplicador de velocidad de la animación Walk durante la carrera")]
    public float rushAnimMultiplier = 2.2f;

    [Header("Combate y Recuperación")]
    [Tooltip("Distancia a la que frena para lanzar el zarpazo")]
    public float attackRange = 1.15f;
    [Tooltip("Duración aproximada del clip de ataque antes de pasar a recuperación")]
    public float attackDuration = 0.65f;
    [Tooltip("Segundos que queda inmóvil en Idle después de atacar")]
    public float recoveryDuration = 1.8f;

    [Header("Referencias de Ataque y Audio")]
    [Tooltip("Objeto hijo con el Collider2D (Trigger) de las garras")]
    public GameObject attackHitboxObject;
    public AudioClip alertScreamClip;
    public AudioClip slashClip;

    private InfectedState currentState = InfectedState.Wander;
    private Vector2 wanderTarget;
    private float stateTimer = 0f;
    private float walkTimeoutTimer = 0f;
    private AudioSource audioSource;

    private void Reset()
    {
        // Valores recomendados al agregar el componente por primera vez
        maxHealth = 60;
        walkSpeed = 1.8f;
        detectionRange = 6.0f;
        loseSightRange = 10.5f;
    }

    protected override void Awake()
    {
        base.Awake();
        audioSource = GetComponent<AudioSource>();
    }

    protected override void Start()
    {
        base.Start();

        if (attackHitboxObject != null)
        {
            attackHitboxObject.SetActive(false);
        }

        PickNewWanderPoint();

        if (relentlessChaseMode)
        {
            rushSpeed = relentlessChaseSpeed;
            StartDesperateRush();
        }
    }

    protected override void UpdateAI()
    {
        switch (currentState)
        {
            case InfectedState.Wander:
                HandleWanderState();
                break;

            case InfectedState.DesperateRush:
                HandleDesperateRushState();
                break;

            case InfectedState.Attack:
                HandleAttackState();
                break;

            case InfectedState.Recovery:
                HandleRecoveryState();
                break;
        }
    }

    #region Estados de la IA

    private void HandleWanderState()
    {
        // 1. Si detecta al jugador cerca, iniciar Arremetida Desesperada
        if (CanSeePlayer())
        {
            StartDesperateRush();
            return;
        }

        // 2. Caminar hacia el punto de divagación o esperar
        float distanceToTarget = Vector2.Distance(transform.position, wanderTarget);
        walkTimeoutTimer -= Time.deltaTime;

        if (distanceToTarget > 0.35f && walkTimeoutTimer > 0f)
        {
            Vector2 rawDirection = (wanderTarget - (Vector2)transform.position).normalized;
            Vector2 direction = GetAvoidanceDirection(rawDirection);
            rb2D.linearVelocity = direction * walkSpeed;

            FlipTowards(transform.position.x + direction.x);
            UpdateAnimatorMovement(rb2D.linearVelocity.sqrMagnitude, 1f);
        }
        else
        {
            rb2D.linearVelocity = Vector2.zero;
            UpdateAnimatorMovement(0f, 1f);

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                PickNewWanderPoint();
            }
        }
    }

    private void StartDesperateRush()
    {
        currentState = InfectedState.DesperateRush;

        if (audioSource != null && alertScreamClip != null)
        {
            audioSource.PlayOneShot(alertScreamClip);
        }
    }

    private void HandleDesperateRushState()
    {
        // 1. Si el jugador se escondió en el casillero o se alejó mucho, volver a divagar
        if (HasLostPlayer())
        {
            rb2D.linearVelocity = Vector2.zero;
            PickNewWanderPoint();
            currentState = InfectedState.Wander;
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        // 2. Si ya está a rango de golpe, lanzar zarpazo
        if (distanceToPlayer <= attackRange)
        {
            StartAttack();
            return;
        }

        // 3. Correr violentamente hacia el jugador
        float activeRushSpeed = relentlessChaseMode ? relentlessChaseSpeed : rushSpeed;
        Vector2 rawDirection = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
        Vector2 direction = GetAvoidanceDirection(rawDirection);
        rb2D.linearVelocity = direction * activeRushSpeed;

        FlipTowards(playerTransform.position.x);
        UpdateAnimatorMovement(rb2D.linearVelocity.sqrMagnitude, rushAnimMultiplier);
    }

    private void StartAttack()
    {
        currentState = InfectedState.Attack;
        stateTimer = attackDuration;

        // Frenar el movimiento continuo y orientar hacia el jugador antes del golpe
        rb2D.linearVelocity = Vector2.zero;
        if (playerTransform != null)
        {
            FlipTowards(playerTransform.position.x);
        }

        anim.SetFloat("Speed", 0f);
        anim.SetFloat("AnimSpeed", 1f);
        anim.SetBool("IsAttacking", true);
        anim.SetTrigger("AttackTrigger");

        if (audioSource != null && slashClip != null)
        {
            audioSource.PlayOneShot(slashClip);
        }
    }

    private void HandleAttackState()
    {
        rb2D.linearVelocity = Vector2.zero;
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            StartRecovery();
        }
    }

    private void StartRecovery()
    {
        currentState = InfectedState.Recovery;
        stateTimer = recoveryDuration;

        // Asegurar que el hitbox quede apagado y volver a Idle
        DisableAttackHitbox();
        rb2D.linearVelocity = Vector2.zero;
        anim.SetBool("IsAttacking", false);
        UpdateAnimatorMovement(0f, 1f);
    }

    private void HandleRecoveryState()
    {
        // Permanece congelado en Idle sin girar ni moverse durante recoveryDuration
        rb2D.linearVelocity = Vector2.zero;
        UpdateAnimatorMovement(0f, 1f);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            // Al recuperarse, evalúa si sigue viendo al jugador o vuelve a divagar
            if (CanSeePlayer())
            {
                currentState = InfectedState.DesperateRush;
            }
            else
            {
                PickNewWanderPoint();
                currentState = InfectedState.Wander;
            }
        }
    }

    #endregion

    #region Helpers y Eventos de Animación

    private void PickNewWanderPoint()
    {
        wanderTarget = PickSafeHorizontalWanderPoint(wanderRadius, 1.0f);
        stateTimer = wanderWaitTime;
        walkTimeoutTimer = 4.0f;
    }

    private void UpdateAnimatorMovement(float speedSqr, float animMultiplier)
    {
        if (anim == null) return;
        anim.SetFloat("Speed", speedSqr);
        anim.SetFloat("AnimSpeed", animMultiplier);
    }

    /// <summary>
    /// Llamado desde el Animation Event en el frame donde estira las garras.
    /// </summary>
    public override void EnableAttackHitbox()
    {
        if (isDead || currentState != InfectedState.Attack) return;

        if (attackHitboxObject != null)
        {
            attackHitboxObject.SetActive(true);
        }
    }

    /// <summary>
    /// Llamado desde el Animation Event cuando recoge el brazo.
    /// </summary>
    public override void DisableAttackHitbox()
    {
        if (attackHitboxObject != null)
        {
            attackHitboxObject.SetActive(false);
        }
    }

    protected override void OnEnemyDeath()
    {
        DisableAttackHitbox();
        base.OnEnemyDeath();
    }

    #endregion
}