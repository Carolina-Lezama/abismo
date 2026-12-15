using UnityEngine;

public class ArmoredTitanAI : EnemyBase
{
    private enum TitanState
    {
        Wander,     // Divagando lentamente
        Stalk,      // Acechando al jugador con pisadas pesadas
        Attack,     // Excavando/golpeando el suelo (genera vibración y área de repulsión)
        Recovery    // Congelado en Idle recomponiéndose tras el golpe
    }

    [Header("Divagación (Patrulla Lenta)")]
    public float wanderRadius = 3.0f;
    public float wanderWaitTime = 2.5f;

    [Header("Acecho y Pisadas Pesadas")]
    [Tooltip("Intervalo en segundos entre cada vibración de pisada al caminar")]
    public float footstepShakeInterval = 0.65f;
    public float footstepShakeIntensity = 0.06f;

    [Header("Ataque Sísmico (Excavación)")]
    [Tooltip("Distancia a la que el Titán se detiene para excavar/golpear el suelo")]
    public float attackRange = 2.2f;
    [Tooltip("Radio del área sísmica que vibra y destruye coberturas")]
    public float shockwaveRadius = 2.6f;
    [Tooltip("Duración total del clip de ataque antes de pasar a recuperación")]
    public float attackDuration = 1.1f;
    [Tooltip("Segundos que permanece en Idle antes de volver a caminar y atacar")]
    public float recoveryDuration = 2.8f;

    [Header("Vibración Sísmica en Cámara")]
    public float slamShakeIntensity = 0.35f;
    public float slamShakeDuration = 0.55f;

    [Header("Referencias de Zona Sísmica y Audio")]
    [Tooltip("Objeto hijo con CircleCollider2D (Trigger) y TitanSeismicZone")]
    public GameObject seismicZoneObject;
    public AudioClip heavyStepClip;
    public AudioClip groundSlamClip;

    private TitanState currentState = TitanState.Wander;
    private Vector2 wanderTarget;
    private float stateTimer = 0f;
    private float walkTimeoutTimer = 0f;
    private float stepTimer = 0f;
    private AudioSource audioSource;

    private void Reset()
    {
        maxHealth = 220;
        walkSpeed = 1.2f;
        detectionRange = 7.5f;
        loseSightRange = 12.0f;
    }

    protected override void Awake()
    {
        base.Awake();
        audioSource = GetComponent<AudioSource>();
    }

    protected override void Start()
    {
        base.Start();

        if (seismicZoneObject != null)
        {
            seismicZoneObject.SetActive(false);
        }

        PickNewWanderPoint();
    }

    protected override void UpdateAI()
    {
        switch (currentState)
        {
            case TitanState.Wander:
                HandleWanderState();
                break;

            case TitanState.Stalk:
                HandleStalkState();
                break;

            case TitanState.Attack:
                HandleAttackState();
                break;

            case TitanState.Recovery:
                HandleRecoveryState();
                break;
        }
    }

    #region Estados de la IA

    private void HandleWanderState()
    {
        if (CanSeePlayer())
        {
            currentState = TitanState.Stalk;
            return;
        }

        float distanceToTarget = Vector2.Distance(transform.position, wanderTarget);
        walkTimeoutTimer -= Time.deltaTime;

        if (distanceToTarget > 0.35f && walkTimeoutTimer > 0f)
        {
            Vector2 rawDirection = (wanderTarget - (Vector2)transform.position).normalized;
            Vector2 direction = GetAvoidanceDirection(rawDirection);
            rb2D.linearVelocity = direction * walkSpeed;

            FlipTowards(transform.position.x + direction.x);
            UpdateAnimator(rb2D.linearVelocity.sqrMagnitude);
            HandleHeavyFootsteps(false);
        }
        else
        {
            rb2D.linearVelocity = Vector2.zero;
            UpdateAnimator(0f);

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                PickNewWanderPoint();
            }
        }
    }

    private void HandleStalkState()
    {
        if (HasLostPlayer())
        {
            rb2D.linearVelocity = Vector2.zero;
            PickNewWanderPoint();
            currentState = TitanState.Wander;
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer <= attackRange)
        {
            StartSeismicAttack();
            return;
        }

        Vector2 rawDirection = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
        Vector2 direction = GetAvoidanceDirection(rawDirection);
        rb2D.linearVelocity = direction * walkSpeed;

        FlipTowards(playerTransform.position.x);
        UpdateAnimator(rb2D.linearVelocity.sqrMagnitude);
        HandleHeavyFootsteps(true);
    }

    private void StartSeismicAttack()
    {
        currentState = TitanState.Attack;
        stateTimer = attackDuration;

        rb2D.linearVelocity = Vector2.zero;
        if (playerTransform != null)
        {
            FlipTowards(playerTransform.position.x);
        }

        anim.SetFloat("Speed", 0f);
        anim.SetFloat("AnimSpeed", 1f);
        anim.SetBool("IsAttacking", true);
        anim.SetTrigger("AttackTrigger");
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
        currentState = TitanState.Recovery;
        stateTimer = recoveryDuration;

        DisableAttackHitbox();
        rb2D.linearVelocity = Vector2.zero;
        anim.SetBool("IsAttacking", false);
        UpdateAnimator(0f);
    }

    private void HandleRecoveryState()
    {
        // Permanece en Idle recuperándose antes de volver a caminar y atacar
        rb2D.linearVelocity = Vector2.zero;
        UpdateAnimator(0f);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            if (CanSeePlayer())
            {
                currentState = TitanState.Stalk;
            }
            else
            {
                PickNewWanderPoint();
                currentState = TitanState.Wander;
            }
        }
    }

    #endregion

    #region Vibraciones, Eventos de Animación y Helpers

    private void HandleHeavyFootsteps(bool triggerCameraShake)
    {
        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            stepTimer = footstepShakeInterval;

            if (audioSource != null && heavyStepClip != null)
            {
                audioSource.PlayOneShot(heavyStepClip, 0.6f);
            }

            if (triggerCameraShake && CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(footstepShakeIntensity, 0.12f);
            }
        }
    }

    private void PickNewWanderPoint()
    {
        wanderTarget = PickSafeHorizontalWanderPoint(wanderRadius, 1.0f);
        stateTimer = wanderWaitTime;
        walkTimeoutTimer = 4.5f;
    }

    private void UpdateAnimator(float speedSqr)
    {
        if (anim == null) return;
        anim.SetFloat("Speed", speedSqr);
        anim.SetFloat("AnimSpeed", 1f);
    }

    /// <summary>
    /// Llamado desde el Animation Event en el frame exacto donde golpea/excava el suelo.
    /// </summary>
    public override void EnableAttackHitbox()
    {
        if (isDead || currentState != TitanState.Attack) return;

        // 1. Activar zona circular de repulsión y daño
        if (seismicZoneObject != null)
        {
            seismicZoneObject.SetActive(true);
        }

        // 2. Disparar vibración fuerte en la cámara
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(slamShakeIntensity, slamShakeDuration);
        }

        // 3. Reproducir sonido del impacto sísmico
        if (audioSource != null && groundSlamClip != null)
        {
            audioSource.PlayOneShot(groundSlamClip);
        }

        // 4. Destruir coberturas cercanas dentro del radio de la onda
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, shockwaveRadius);
        foreach (Collider2D hit in hits)
        {
            DestructibleCover cover = hit.GetComponent<DestructibleCover>();
            if (cover != null)
            {
                cover.Shatter();
            }
        }
    }

    /// <summary>
    /// Llamado desde el Animation Event cuando termina de excavar y levanta los brazos.
    /// </summary>
    public override void DisableAttackHitbox()
    {
        if (seismicZoneObject != null)
        {
            seismicZoneObject.SetActive(false);
        }
    }

    protected override void OnEnemyDeath()
    {
        DisableAttackHitbox();
        base.OnEnemyDeath();
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        // Círculo cyan: Radio de alcance del golpe sísmico
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, shockwaveRadius);
    }

    #endregion
}