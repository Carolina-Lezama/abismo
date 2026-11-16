using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [Tooltip("ID único que coincide con el ID que pide la puerta de la escena anterior")]
    public string spawnPointID;

    // Dibuja una esfera verde en el editor de Unity para visualizar fácilmente el punto
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.4f);
        Gizmos.DrawRay(transform.position, transform.up * 0.6f);
    }
}