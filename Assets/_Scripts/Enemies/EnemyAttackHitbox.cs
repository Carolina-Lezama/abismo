using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [Tooltip("Daño que inflige este golpe al jugador")]
    public int damage = 20;

    private bool hasHitThisSwing = false;
    private bool hasWarnedMissingPlayer = false;

    private void OnEnable()
    {
        hasHitThisSwing = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryDamagePlayer(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        TryDamagePlayer(collision);
    }

    private void TryDamagePlayer(Collider2D collision)
    {
        if (hasHitThisSwing) return;

        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();

        if (player == null)
        {
            if (collision.CompareTag("Player") && !hasWarnedMissingPlayer)
            {
                Debug.LogWarning("EnemyAttackHitbox: un collider con tag 'Player' no tiene el componente Player en sí mismo ni en sus padres.", collision);
                hasWarnedMissingPlayer = true;
            }

            return;
        }

        player.TakeDamage(damage);
        hasHitThisSwing = true;
    }
}