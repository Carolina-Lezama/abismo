using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [Tooltip("Daño que inflige este golpe al jugador")]
    public int damage = 20;

    private bool hasHitThisSwing = false;

    private void OnEnable()
    {
        // Reiniciar el seguro cada vez que la animación activa el golpe
        hasHitThisSwing = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHitThisSwing) return;

        if (collision.CompareTag("Player"))
        {
            Player player = collision.GetComponent<Player>();
            if (player != null)
            {
                player.TakeDamage(damage);
                hasHitThisSwing = true;
            }
        }
    }
}