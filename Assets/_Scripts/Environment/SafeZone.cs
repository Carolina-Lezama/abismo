using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class SafeZone : MonoBehaviour
{
    [Tooltip("Fuerza para impedir que los enemigos entren al rectángulo de zona segura")]
    public float enemyRepelSpeed = 4.5f;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            EnemyBase.isPlayerHidden = true;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            EnemyBase.isPlayerHidden = true;
        }
        else if (collision.GetComponent<EnemyBase>() != null)
        {
            // Empujar al enemigo hacia afuera del perímetro de la zona segura
            Vector2 pushDir = ((Vector2)collision.transform.position - (Vector2)transform.position).normalized;
            if (pushDir == Vector2.zero) pushDir = Vector2.down;
            collision.transform.position += (Vector3)(pushDir * enemyRepelSpeed * Time.deltaTime);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Player player = collision.GetComponent<Player>();
            // Solo quitar el estado oculto si el jugador no está dentro de un casillero
            if (player == null || !player.IsHidingInLocker())
            {
                EnemyBase.isPlayerHidden = false;
            }
        }
    }
}