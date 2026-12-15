using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ClockPuzzle : PuzzleBase
{
    private enum Hand { None, Hour, Minute }

    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;
    [SerializeField] private Transform secondHand;
    [SerializeField, Range(1, 12)] private int targetHour = 10;
    [SerializeField, Range(0, 59)] private int targetMinute = 10;
    [Tooltip("How many minutes early or late still count as the correct time.")]
    [SerializeField, Range(2, 7)] private int solveToleranceMinutes = 5;
    [SerializeField, Range(1, 12)] private int startingHour = 8;
    [SerializeField, Range(0, 59)] private int startingMinute = 25;
    [SerializeField] private Rigidbody keyReward;
    [SerializeField] private Vector3 keyDropOffset = new Vector3(0.026f, -0.15f, 0f);

    [Header("Solve feedback")]
    [SerializeField] private AudioClip solveSound;
    [SerializeField] private Transform solveSoundOrigin;
    [SerializeField, Range(0f, 1f)] private float solveSoundVolume = 0.6f;
    [SerializeField, Min(0.01f)] private float keyRiseDistance = 0.32f;
    [SerializeField, Min(0.01f)] private float keyRiseDuration = 2f;

    private Coroutine keyReveal;
    private XRGrabInteractable rewardGrab;
    private bool restoreGrab;
    private bool rewardWasKinematic;

    private const int MinutesPerHour = 60;
    private const int MinutesPerDial = 12 * MinutesPerHour;
    private const float DegreesPerTurn = 360f;

    private const float HourHandLength = 0.065f;
    private const float MinuteHandLength = 0.134f;
    private const float PivotDeadZone = 0.016f;
    private const float TouchTolerance = 0.012f;

    private Quaternion hourRest;
    private Quaternion minuteRest;
    private float displayedMinutes;
    private Hand activeHand;
    private IXRSelectInteractor activePointer;
    private float previousFingerAngle;
    private bool hasFingerAngle;

    private int TargetTime => (targetHour % 12) * MinutesPerHour + targetMinute;
    private int SolveTolerance => Mathf.Clamp(solveToleranceMinutes, 2, 7);
    private float HourAngle => displayedMinutes * DegreesPerTurn / MinutesPerDial;
    private float MinuteAngle => (displayedMinutes % MinutesPerHour) * DegreesPerTurn / MinutesPerHour;

    private bool MatchesTarget()
    {
        float difference = Mathf.Abs(displayedMinutes - TargetTime);
        return Mathf.Min(difference, MinutesPerDial - difference) <= SolveTolerance;
    }

    protected override void Awake()
    {
        base.Awake();
        if (hourHand == null || minuteHand == null)
        {
            Debug.LogError("ClockPuzzle requires the hour and minute hand transforms.", this);
            enabled = false;
            return;
        }

        hourRest = hourHand.localRotation;
        minuteRest = minuteHand.localRotation;
        if (secondHand != null)
            secondHand.gameObject.SetActive(false);

        displayedMinutes = (startingHour % 12) * MinutesPerHour + startingMinute;
        if (MatchesTarget())
            displayedMinutes = Mathf.Repeat(TargetTime + SolveTolerance + 1, MinutesPerDial);

        UpdateHands();
    }

    // XR selection carries the fingertip position used to turn the hands.
    public override void Interact() { }

    public override bool IsHoverableBy(IXRHoverInteractor interactor)
    {
        return !IsSolved && interactor is XRPokeInteractor && base.IsHoverableBy(interactor);
    }

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
    {
        return !IsSolved && interactor is XRPokeInteractor && base.IsSelectableBy(interactor) &&
            (activePointer == interactor || (activePointer == null && FindHand(GetFingerPoint(interactor)) != Hand.None));
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        Vector2 point = GetFingerPoint(args.interactorObject);
        activeHand = FindHand(point);
        if (activeHand == Hand.None)
            return;

        activePointer = args.interactorObject;
        previousFingerAngle = GetAngle(point);
        hasFingerAngle = true;
    }

    private void LateUpdate()
    {
        if (activePointer != null)
            UpdateDraggedHand();
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        if (activePointer != args.interactorObject)
            return;

        activePointer = null;
        activeHand = Hand.None;
        hasFingerAngle = false;
        displayedMinutes = Mathf.Repeat(Mathf.Round(displayedMinutes), MinutesPerDial);
        UpdateHands();
        if (!args.isCanceled && MatchesTarget() && CompletePuzzle())
            RevealReward();
    }

    private Vector2 GetFingerPoint(IXRInteractor interactor)
    {
        Vector3 local = transform.InverseTransformPoint(interactor.GetAttachTransform(this).position);
        return new Vector2(local.z, local.y);
    }

    private Hand FindHand(Vector2 point)
    {
        if (point.sqrMagnitude < PivotDeadZone * PivotDeadZone)
            return Hand.None;

        float hourDistance = DistanceToHand(point, HourAngle, HourHandLength);
        float minuteDistance = DistanceToHand(point, MinuteAngle, MinuteHandLength);
        if (Mathf.Min(hourDistance, minuteDistance) > TouchTolerance)
            return Hand.None;

        return hourDistance <= minuteDistance ? Hand.Hour : Hand.Minute;
    }

    private static float DistanceToHand(Vector2 point, float angle, float length)
    {
        float radians = angle * Mathf.Deg2Rad;
        var direction = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        float distanceAlongHand = Mathf.Clamp(Vector2.Dot(point, direction), PivotDeadZone, length);
        return Vector2.Distance(point, direction * distanceAlongHand);
    }

    private static float GetAngle(Vector2 point)
    {
        return Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg;
    }

    private void UpdateDraggedHand()
    {
        Vector2 point = GetFingerPoint(activePointer);
        if (point.sqrMagnitude < PivotDeadZone * PivotDeadZone)
        {
            hasFingerAngle = false;
            return;
        }

        float angle = GetAngle(point);
        if (hasFingerAngle)
        {
            float delta = Mathf.DeltaAngle(previousFingerAngle, angle);
            int minutesPerTurn = activeHand == Hand.Hour ? MinutesPerDial : MinutesPerHour;
            displayedMinutes = Mathf.Repeat(
                displayedMinutes + delta * minutesPerTurn / DegreesPerTurn, MinutesPerDial);
            UpdateHands();
        }

        previousFingerAngle = angle;
        hasFingerAngle = true;
    }

    private void UpdateHands()
    {
        hourHand.localRotation = Quaternion.AngleAxis(HourAngle, Vector3.right) * hourRest;
        minuteHand.localRotation = Quaternion.AngleAxis(MinuteAngle, Vector3.right) * minuteRest;
    }

    private void RevealReward()
    {
        if (solveSound != null)
            AudioSource.PlayClipAtPoint(
                solveSound,
                solveSoundOrigin != null ? solveSoundOrigin.position : transform.position,
                solveSoundVolume);

        if (keyReward != null)
            keyReveal = StartCoroutine(RaiseKey());
    }

    private IEnumerator RaiseKey()
    {
        Vector3 start = transform.TransformPoint(keyDropOffset);
        Vector3 end = start + Vector3.up * keyRiseDistance;
        rewardGrab = keyReward.GetComponent<XRGrabInteractable>();
        restoreGrab = rewardGrab != null && rewardGrab.enabled;
        if (restoreGrab)
            rewardGrab.enabled = false;

        rewardWasKinematic = keyReward.isKinematic;
        keyReward.isKinematic = true;
        keyReward.transform.SetPositionAndRotation(start, transform.rotation);
        keyReward.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < keyRiseDuration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / keyRiseDuration);
            keyReward.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, progress));
        }

        FinishKeyReveal();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (keyReveal == null)
            return;

        StopCoroutine(keyReveal);
        FinishKeyReveal();
    }

    private void FinishKeyReveal()
    {
        keyReveal = null;
        if (keyReward != null)
            keyReward.isKinematic = rewardWasKinematic;

        if (restoreGrab && rewardGrab != null)
            rewardGrab.enabled = true;
    }
}
