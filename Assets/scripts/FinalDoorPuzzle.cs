using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

[RequireComponent(typeof(XRPokeFilter))]
public class FinalDoorPuzzle : PuzzleBase
{
    [Header("Poke interaction")]
    [SerializeField] private XRPokeFilter pokeFilter;
    [Tooltip("Use a small collider on the keypad or door interaction surface.")]
    [SerializeField] private Collider pokeCollider;

    [Header("Unlock requirements")]
    [SerializeField] private string requiredKeyId = "key";
    [SerializeField] private string correctDateCode = "12021975";

    [Header("Door animation")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string openTrigger = "Open";

    [Header("Events")]
    [SerializeField] private UnityEvent onKeypadOpened = new UnityEvent();
    [SerializeField] private UnityEvent onMissingKey = new UnityEvent();
    [SerializeField] private UnityEvent onWrongCode = new UnityEvent();
    [SerializeField] private UnityEvent onDoorOpened = new UnityEvent();

    private void Reset()
    {
        ConfigurePokeFilter();
    }

    private void Awake()
    {
        ConfigurePokeFilter();
    }

    private void ConfigurePokeFilter()
    {
        if (pokeFilter == null)
            pokeFilter = GetComponent<XRPokeFilter>();

        if (pokeCollider == null)
            pokeCollider = GetComponent<Collider>();

        if (pokeCollider == null)
            pokeCollider = GetComponentInChildren<Collider>();

        if (pokeFilter == null)
            return;

        pokeFilter.pokeInteractable = this;

        if (pokeCollider != null)
        {
            pokeFilter.pokeCollider = pokeCollider;

            if (!colliders.Contains(pokeCollider))
                colliders.Add(pokeCollider);
        }
        else
        {
            Debug.LogWarning("Assign a poke collider to FinalDoorPuzzle, preferably a small collider on the keypad.", this);
        }
    }

    public override void Interact()
    {
        if (!IsSolved)
            onKeypadOpened.Invoke();
    }

    public bool TryUnlock(string enteredCode)
    {
        if (IsSolved)
            return false;

        var progress = Progress;
        if (progress == null)
            return false;

        if (!progress.HasItem(requiredKeyId))
        {
            onMissingKey.Invoke();
            return false;
        }

        if (!string.Equals(enteredCode?.Trim(), correctDateCode?.Trim(), System.StringComparison.Ordinal))
        {
            onWrongCode.Invoke();
            return false;
        }

        CompletePuzzle();

        if (doorAnimator != null && !string.IsNullOrWhiteSpace(openTrigger))
            doorAnimator.SetTrigger(openTrigger);

        onDoorOpened.Invoke();
        GameManager.Instance?.WinGame();
        return true;
    }
}
