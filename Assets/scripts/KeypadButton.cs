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
    [SerializeField] private Color hoverColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color pressedColor = new Color(0.25f, 1f, 0.5f);
    [SerializeField] private Animator buttonAnimator;
    [SerializeField] private string pressTrigger = "Press";
    [SerializeField] private UnityEvent onPressed = new UnityEvent();

    private Color idleColor;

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
        RefreshLabel();
        Interact();
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        RefreshLabel();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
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

        onPressed.Invoke();
    }
}
