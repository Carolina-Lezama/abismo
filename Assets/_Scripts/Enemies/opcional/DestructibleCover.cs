using UnityEngine;

public class DestructibleCover : MonoBehaviour
{
    private bool isShattered = false;

    public void Shatter()
    {
        if (isShattered) return;

        isShattered = true;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D collider in colliders)
        {
            collider.enabled = false;
        }

        SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        Destroy(gameObject, 0.15f);
    }
}
