
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ButtonFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Hover Visual")]
    [SerializeField] private GameObject hoverOutline;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;

    private Button button;
    private bool isHovered;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        SetOutline(false);
    }

    private void OnEnable()
    {
        isHovered = false;

        SetOutline(false);

        button.onClick.AddListener(PlayClickSound);
    }

    private void OnDisable()
    {
        isHovered = false;

        SetOutline(false);

        button.onClick.RemoveListener(PlayClickSound);
    }

    private void Update()
    {
        if (!isHovered) return;

        if (!button.IsInteractable() ||
            EventSystem.current == null ||
            !EventSystem.current.isActiveAndEnabled)
        {
            isHovered = false;

            SetOutline(false);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.IsInteractable() || isHovered) return;

        isHovered = true;

        SetOutline(true);

        PlaySound(hoverSound, hoverVolume);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        SetOutline(false);
    }

    private void PlayClickSound()
    {
        PlaySound(clickSound, clickVolume);
    }

    private void SetOutline(bool visible)
    {
        if (hoverOutline != null)
            hoverOutline.SetActive(visible);
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource == null || clip == null) return;

        audioSource.PlayOneShot(clip, volume);
    }
}
