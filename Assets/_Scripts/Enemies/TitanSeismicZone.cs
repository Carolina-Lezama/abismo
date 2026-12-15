using UnityEngine;

public class TitanSeismicZone : MonoBehaviour
{
    [Header("Configuración de Onda Sísmica")]
    public int slamDamage = 35;
    [Tooltip("Fuerza con la que repele al jugador fuera del radio mientras excava")]
    public float repelSpeed = 9.0f;

    private bool hasDamagedThisSlam = false;
    private bool hasWarnedMissingPlayer = false;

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
        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();

        if (player == null)
        {
            if (collision.CompareTag("Player") && !hasWarnedMissingPlayer)
            {
                Debug.LogWarning("TitanSeismicZone: un collider con tag 'Player' no tiene el componente Player en sí mismo ni en sus padres.", collision);
                hasWarnedMissingPlayer = true;
            }

            return;
        }

        if (!hasDamagedThisSlam)
        {
            player.TakeDamage(slamDamage);
            hasDamagedThisSlam = true;
        }

        Vector2 pushDirection = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
        if (pushDirection == Vector2.zero) pushDirection = Vector2.right;

        player.transform.position += (Vector3)(pushDirection * repelSpeed * Time.deltaTime);
    }
}