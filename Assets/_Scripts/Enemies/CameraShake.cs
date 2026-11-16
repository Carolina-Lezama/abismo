using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    private float shakeTimer = 0f;
    private float shakeIntensity = 0f;
    private Vector3 lastOffset = Vector3.zero;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
        }
    }

    /// <summary>
    /// Activa una vibración temporal en la cámara.
    /// </summary>
    public void Shake(float intensity, float duration)
    {
        // Si ya hay una vibración más fuerte activa, conservar la mayor
        if (shakeTimer > 0f && intensity < shakeIntensity) return;

        shakeIntensity = intensity;
        shakeTimer = duration;
    }

    private void LateUpdate()
    {
        // Limpiar el desplazamiento del frame anterior
        transform.position -= lastOffset;
        lastOffset = Vector3.zero;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;

            Vector2 randomCircle = Random.insideUnitCircle * shakeIntensity;
            lastOffset = new Vector3(randomCircle.x, randomCircle.y, 0f);
            transform.position += lastOffset;
        }
    }
}