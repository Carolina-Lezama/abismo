using UnityEngine;

public class ExitGate : MonoBehaviour
{
    [Header("Escena a Cargar")]
    public string nextSceneName = "Level_02_Labs"; // Nombre exacto de la siguiente escena

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            GameManager.Instance.LoadNextScene(nextSceneName);
        }
    }
}