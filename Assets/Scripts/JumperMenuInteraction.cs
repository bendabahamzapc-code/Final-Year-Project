
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class JumperMenuInteraction : MonoBehaviour, IPointerClickHandler
{
    [Header("Jumper Animation")]
    [SerializeField] private Animator jumperAnimator;
    [SerializeField] private string reactionTrigger = "MenuReaction";

    [Header("Heart Effect")]
    [SerializeField] private GameObject heartEffectPrefab;
    [SerializeField] private Transform heartEffectAnchor;
    [SerializeField] private Vector3 heartEffectOffset = Vector3.zero;
    [SerializeField, Min(0.01f)] private float heartEffectLifetime = 1f;

    [Header("Interaction")]
    [SerializeField, Min(0f)] private float clickCooldown = 1f;

    [Header("Click Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.5f;

    private float nextClickTime;

    private void Awake()
    {
        if (jumperAnimator == null)
            jumperAnimator = GetComponentInChildren<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (ScenePixelTransition.InputLocked) return;

        PlayClickSound();

        if (Time.unscaledTime < nextClickTime) return;

        nextClickTime = Time.unscaledTime + clickCooldown;

        PlayJumperReaction();
        SpawnHeartEffect();
    }

    private void PlayJumperReaction()
    {
        if (jumperAnimator == null) return;
        if (string.IsNullOrEmpty(reactionTrigger)) return;

        jumperAnimator.ResetTrigger(reactionTrigger);
        jumperAnimator.SetTrigger(reactionTrigger);
    }

    private void SpawnHeartEffect()
    {
        if (heartEffectPrefab == null) return;

        Transform anchor = heartEffectAnchor != null
            ? heartEffectAnchor
            : transform;

        GameObject effect = Instantiate(
            heartEffectPrefab,
            anchor
        );

        effect.transform.localPosition = heartEffectOffset;
        effect.transform.localRotation = Quaternion.identity;

        Destroy(effect, heartEffectLifetime);
    }

    private void PlayClickSound()
    {
        if (audioSource == null || clickSound == null) return;

        audioSource.PlayOneShot(clickSound, clickVolume);
    }
}
