using UnityEngine;

public class TitanSeismicZone : MonoBehaviour
{
    [Header("Configuración de Onda Sísmica")]
    public int slamDamage = 35;
    [Tooltip("Fuerza con la que repele al jugador fuera del radio mientras excava")]
    public float repelSpeed = 9.0f;

    private bool hasDamagedThisSlam = false;

    private void OnEnable()
    {
        hasDamagedThisSlam = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ApplySeismicEffect(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        ApplySeismicEffect(collision);
    }

    private void ApplySeismicEffect(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        // 1. Aplicar daño una única vez por cada ataque sísmico
        if (!hasDamagedThisSlam)
        {
            Player player = collision.GetComponent<Player>();
            if (player != null)
            {
                player.TakeDamage(slamDamage);
                hasDamagedThisSlam = true;
            }
        }

        // 2. Empujar radialmente al jugador fuera del área mientras dure el ataque
        Vector2 pushDirection = ((Vector2)collision.transform.position - (Vector2)transform.position).normalized;
        if (pushDirection == Vector2.zero) pushDirection = Vector2.right;

        collision.transform.position += (Vector3)(pushDirection * repelSpeed * Time.deltaTime);
    }
}