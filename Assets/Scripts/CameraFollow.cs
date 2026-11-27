using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo a Seguir")]
    [SerializeField] private Transform target;

    [Header("Configuración de Seguimiento")]
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0, 0, -10f);

    private float shakeTimer;
    private float shakeIntensity;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void Shake(float duration = 0.18f, float intensity = 0.14f)
    {
        shakeTimer = duration;
        shakeIntensity = intensity;
    }

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            Vector3 next = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                next += (Vector3)(Random.insideUnitCircle * shakeIntensity);
            }
            transform.position = next;
        }
    }
}
