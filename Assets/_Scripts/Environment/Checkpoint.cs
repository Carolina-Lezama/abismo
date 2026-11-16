using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Si lo que entra al Trigger es el Jugador...
        if (collision.CompareTag("Player"))
        {
            // Guardar posición en el GameManager
            GameManager.Instance.UpdateCheckpoint(transform.position);
        }
    }
}