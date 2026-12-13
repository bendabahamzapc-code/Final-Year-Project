using System;
using System.Reflection;
using UnityEngine;

// Effet visuel indépendant : ne modifie ni les HP, ni l'IA, ni l'Animator.
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public class EnemyDamageFlash : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Damage Flash")]
    [SerializeField] private Color damageFlashColor = Color.red;
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.12f;
    [SerializeField] private bool blink = false;
    [SerializeField, Min(0.01f)] private float blinkInterval = 0.06f;

    [Header("Damage Detection")]
    [Tooltip("Detecte une baisse des HP. Desactiver si PlayDamageFlash est appele directement par EnemyHealth.")]
    [SerializeField] private bool detectHealthDecrease = true;
    [Tooltip("Nom exact du champ ou de la propriete contenant les HP actuels. Vide = recherche automatique.")]
    [SerializeField] private string healthMemberOverride = "";

    private static readonly string[] HealthNames =
    {
        "CurrentHealth", "currentHealth", "CurrentHP", "currentHP",
        "CurrentHp", "currentHp", "Health", "health", "HP", "hp"
    };

    private FieldInfo healthField;
    private PropertyInfo healthProperty;
    private bool hasPreviousHealth;
    private double previousHealth;
    private bool flashActive;
    private float flashStart;
    private Color normalColor;

    private void Awake()
    {
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (spriteRenderer == null)
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator != null)
                spriteRenderer = animator.GetComponentInChildren<SpriteRenderer>(true);
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }
    }

    private void Start()
    {
        if (spriteRenderer == null)
            Debug.LogWarning("EnemyDamageFlash : Sprite Renderer manquant.", this);

        if (!detectHealthDecrease) return;
        if (enemyHealth == null || !FindHealthMember())
        {
            Debug.LogWarning("EnemyDamageFlash : HP actuels introuvables. Renseigne Health Member Override ou appelle PlayDamageFlash() depuis EnemyHealth.", this);
            return;
        }
        hasPreviousHealth = TryReadHealth(out previousHealth);
    }

    private void LateUpdate()
    {
        if (detectHealthDecrease && TryReadHealth(out double health))
        {
            if (hasPreviousHealth && health < previousHealth)
                PlayDamageFlash();
            previousHealth = health;
            hasPreviousHealth = true;
        }

        if (!flashActive) return;
        float elapsed = Time.time - flashStart;
        if (elapsed >= damageFlashDuration || spriteRenderer == null)
        {
            StopFlash();
            return;
        }

        bool showFlash = !blink || Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, blinkInterval)) % 2 == 0;
        spriteRenderer.color = showFlash ? damageFlashColor : normalColor;
    }

    // Peut aussi etre appele directement apres un degat reellement applique.
    public void PlayDamageFlash()
    {
        if (!isActiveAndEnabled || spriteRenderer == null || damageFlashDuration <= 0f) return;
        if (!flashActive) normalColor = spriteRenderer.color;
        flashActive = true;
        flashStart = Time.time;
        spriteRenderer.color = damageFlashColor;
    }

    private void StopFlash()
    {
        if (!flashActive) return;
        if (spriteRenderer != null) spriteRenderer.color = normalColor;
        flashActive = false;
    }

    private void OnDisable()
    {
        StopFlash();
        hasPreviousHealth = false;
    }

    private bool FindHealthMember()
    {
        healthField = null;
        healthProperty = null;
        if (!string.IsNullOrWhiteSpace(healthMemberOverride))
            return BindMember(healthMemberOverride.Trim());
        foreach (string name in HealthNames)
            if (BindMember(name)) return true;
        return false;
    }

    private bool BindMember(string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (Type type = enemyHealth.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, flags);
            if (field != null && IsNumeric(field.FieldType))
            {
                healthField = field;
                return true;
            }
            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null && property.CanRead && property.GetIndexParameters().Length == 0 && IsNumeric(property.PropertyType))
            {
                healthProperty = property;
                return true;
            }
        }
        return false;
    }

    private static bool IsNumeric(Type type)
    {
        return type == typeof(int) || type == typeof(float) || type == typeof(double) ||
               type == typeof(long) || type == typeof(short) || type == typeof(uint) ||
               type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(ulong) || type == typeof(decimal);
    }

    private bool TryReadHealth(out double value)
    {
        value = 0;
        if (enemyHealth == null || (healthField == null && healthProperty == null)) return false;
        try
        {
            object raw = healthField != null ? healthField.GetValue(enemyHealth) : healthProperty.GetValue(enemyHealth, null);
            value = Convert.ToDouble(raw);
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("EnemyDamageFlash : lecture des HP impossible : " + exception.Message, this);
            healthField = null;
            healthProperty = null;
            return false;
        }
    }
}
