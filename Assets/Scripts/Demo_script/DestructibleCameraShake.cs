
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public class DestructibleCameraShake : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("Camera Shake")]
    [SerializeField, Min(0f)]
    private float shakeDuration = 0.2f;

    [SerializeField, Min(0f)]
    private float shakeIntensity = 0.15f;

    [Header("Final Hit")]
    [SerializeField] private bool strongerFinalHit = true;

    [SerializeField, Min(0f)]
    private float finalShakeDuration = 0.5f;

    [SerializeField, Min(0f)]
    private float finalShakeIntensity = 0.35f;

    [Header("Camera Event")]
    [SerializeField] private bool intensityFirst = false;

    [Serializable]
    public class CameraShakeEvent : UnityEvent<float, float>
    {
    }

    [SerializeField] private CameraShakeEvent onCameraShake =
        new CameraShakeEvent();

    private FieldInfo healthField;
    private PropertyInfo healthProperty;

    private int previousHealth;
    private bool initialized;

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        if (enemyHealth == null)
        {
            Debug.LogWarning(
                "DestructibleCameraShake: EnemyHealth missing.",
                this
            );

            enabled = false;
            return;
        }

        // Access the existing health value without
        // modifying the EnemyHealth script.

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        healthField = enemyHealth.GetType().GetField(
            "currentHealth",
            flags
        );

        if (healthField != null &&
            healthField.FieldType != typeof(int))
        {
            healthField = null;
        }

        if (healthField == null)
        {
            healthProperty = enemyHealth.GetType().GetProperty(
                "CurrentHealth",
                flags
            );

            if (healthProperty != null &&
                (!healthProperty.CanRead ||
                 healthProperty.PropertyType != typeof(int)))
            {
                healthProperty = null;
            }
        }

        if (healthField == null && healthProperty == null)
        {
            Debug.LogWarning(
                "DestructibleCameraShake: Health value not found.",
                this
            );

            enabled = false;
        }
    }

    private void Start()
    {
        previousHealth = ReadHealth();
        initialized = true;
    }

    private void LateUpdate()
    {
        CheckForDamage();
    }

    private void CheckForDamage()
    {
        if (!initialized ||
            ReferenceEquals(enemyHealth, null))
        {
            return;
        }

        int currentHealth = ReadHealth();

        bool healthReduced =
            currentHealth < previousHealth;

        previousHealth = currentHealth;

        if (!healthReduced)
            return;

        if (currentHealth <= 0 && strongerFinalHit)
        {
            TriggerShake(
                finalShakeDuration,
                finalShakeIntensity
            );
        }
        else
        {
            TriggerShake(
                shakeDuration,
                shakeIntensity
            );
        }
    }

    private int ReadHealth()
    {
        if (healthField != null)
        {
            return (int)healthField.GetValue(enemyHealth);
        }

        if (healthProperty != null)
        {
            return (int)healthProperty.GetValue(enemyHealth);
        }

        return 0;
    }

    private void TriggerShake(float duration, float intensity)
    {
        if (intensityFirst)
        {
            onCameraShake.Invoke(intensity, duration);
        }
        else
        {
            onCameraShake.Invoke(duration, intensity);
        }
    }

    private void OnDisable()
    {
        // Detect the final hit if the object is disabled
        // before LateUpdate.
        if (Application.isPlaying)
        {
            CheckForDamage();
        }
    }

    private void OnDestroy()
    {
        if (Application.isPlaying)
        {
            CheckForDamage();
        }
    }
}
