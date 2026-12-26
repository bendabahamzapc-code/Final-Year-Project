
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ButtonFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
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
    private bool isSelected;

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
        isSelected = false;

        SetOutline(false);

        button.onClick.AddListener(PlayClickSound);
    }

    private void OnDisable()
    {
        isHovered = false;
        isSelected = false;

        SetOutline(false);

        button.onClick.RemoveListener(PlayClickSound);
    }

    private void Update()
    {
        if (!button.IsInteractable() ||
            EventSystem.current == null ||
            !EventSystem.current.isActiveAndEnabled)
        {
            isHovered = false;
            isSelected = false;

            SetOutline(false);
            return;
        }

        isSelected =
            EventSystem.current.currentSelectedGameObject ==
            gameObject;

        RefreshOutline();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.IsInteractable() || isHovered) return;

        isHovered = true;

        RefreshOutline();

        if (!MenuNavigation.UsingGamepad)
            PlaySound(hoverSound, hoverVolume);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        RefreshOutline();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!button.IsInteractable() || isSelected) return;

        isSelected = true;

        RefreshOutline();

        if (MenuNavigation.UsingGamepad)
            PlaySound(hoverSound, hoverVolume);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;

        RefreshOutline();
    }

    private void RefreshOutline()
    {
        bool visible = MenuNavigation.UsingGamepad
            ? isSelected
            : isHovered;

        SetOutline(
            button.IsInteractable() &&
            visible
        );
    }

    private void PlayClickSound()
    {
        PlaySound(clickSound, clickVolume);
    }

    private void SetOutline(bool visible)
    {
        if (hoverOutline != null &&
            hoverOutline.activeSelf != visible)
        {
            hoverOutline.SetActive(visible);
        }
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource == null || clip == null) return;

        audioSource.PlayOneShot(clip, volume);
    }
}
