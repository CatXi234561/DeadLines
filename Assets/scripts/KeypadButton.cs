using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRPokeFilter))]
public class KeypadButton : XRSimpleInteractable
{
    public enum ActionType { Digit, Submit, Clear, Backspace }

    [Header("Button action")]
    [SerializeField] private FinalDoorPuzzle doorPuzzle;
    [SerializeField] private ActionType actionType = ActionType.Digit;
    [SerializeField, Range(0, 9)] private int digit;

    [Header("Poke interaction")]
    [SerializeField] private XRPokeFilter pokeFilter;
    [SerializeField] private Collider pokeCollider;

    [Header("Button feedback")]
    [SerializeField] private TMP_Text numberLabel;
    [SerializeField] private Transform buttonFace;
    [SerializeField, Min(0f)] private float pressTravel = 0.003f;
    [SerializeField] private Color hoverColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color pressedColor = new Color(0.25f, 1f, 0.5f);
    [SerializeField] private Animator buttonAnimator;
    [SerializeField] private string pressTrigger = "Press";
    [SerializeField] private UnityEvent onPressed = new UnityEvent();

    [Header("Press audio")]
    [SerializeField] private AudioClip pressClick;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.22f;
    [SerializeField, Range(0f, 0.25f)] private float clickPitchVariation = 0.08f;

    private AudioSource clickSource;
    private Color idleColor;
    private Vector3 faceRestPosition;
    private float currentTravel;
    private float showPressUntil;

    protected override void Awake()
    {
        if (pokeFilter == null)
            pokeFilter = GetComponent<XRPokeFilter>();
        if (pokeCollider == null)
            pokeCollider = GetComponent<Collider>();

        if (pokeFilter != null && pokeCollider != null)
        {
            if (!colliders.Contains(pokeCollider))
                colliders.Add(pokeCollider);
            pokeFilter.pokeInteractable = this;
            pokeFilter.pokeCollider = pokeCollider;
        }

        base.Awake();

        if (numberLabel == null)
            numberLabel = GetComponentInChildren<TMP_Text>();
        if (numberLabel != null)
            idleColor = numberLabel.color;

        if (buttonFace != null)
            faceRestPosition = buttonFace.localPosition;

        if (pressClick != null)
        {
            clickSource = gameObject.AddComponent<AudioSource>();
            clickSource.playOnAwake = false;
            clickSource.spatialBlend = 1f;
            clickSource.dopplerLevel = 0f;
            clickSource.rolloffMode = AudioRolloffMode.Linear;
            clickSource.minDistance = 0.5f;
            clickSource.maxDistance = 4f;
        }
    }

    public override bool IsHoverableBy(IXRHoverInteractor interactor)
    {
        return interactor is XRPokeInteractor && base.IsHoverableBy(interactor);
    }

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
    {
        return interactor is XRPokeInteractor && base.IsSelectableBy(interactor);
    }

    protected override void OnHoverEntered(HoverEnterEventArgs args)
    {
        base.OnHoverEntered(args);
        RefreshLabel();
    }

    protected override void OnHoverExited(HoverExitEventArgs args)
    {
        base.OnHoverExited(args);
        RefreshLabel();
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        showPressUntil = Time.unscaledTime + 0.06f;
        RefreshLabel();
        Interact();
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        RefreshLabel();
    }

    private void LateUpdate()
    {
        if (buttonFace == null)
            return;

        bool pressed = isSelected || Time.unscaledTime < showPressUntil;
        currentTravel = Mathf.MoveTowards(currentTravel, pressed ? pressTravel : 0f, 0.08f * Time.unscaledDeltaTime);
        Vector3 inward = buttonFace.parent.InverseTransformVector(-transform.forward);
        buttonFace.localPosition = faceRestPosition + inward * currentTravel;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        currentTravel = 0f;
        showPressUntil = 0f;
        if (buttonFace != null)
            buttonFace.localPosition = faceRestPosition;
        if (numberLabel != null)
            numberLabel.color = idleColor;
    }

    private void RefreshLabel()
    {
        if (numberLabel != null)
            numberLabel.color = isSelected ? pressedColor : isHovered ? hoverColor : idleColor;
    }

    public void Interact()
    {
        if (doorPuzzle == null || doorPuzzle.IsSolved)
            return;

        switch (actionType)
        {
            case ActionType.Digit:
                doorPuzzle.PressDigit(digit);
                break;
            case ActionType.Submit:
                doorPuzzle.SubmitCode();
                break;
            case ActionType.Clear:
                doorPuzzle.ClearCode();
                break;
            case ActionType.Backspace:
                doorPuzzle.DeleteLastDigit();
                break;
        }

        if (buttonAnimator != null && !string.IsNullOrWhiteSpace(pressTrigger))
            buttonAnimator.SetTrigger(pressTrigger);

        if (clickSource != null)
        {
            clickSource.pitch = Random.Range(1f - clickPitchVariation, 1f + clickPitchVariation);
            clickSource.PlayOneShot(pressClick, clickVolume);
        }

        onPressed.Invoke();
    }
}
