using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class RotaryPhonePuzzle : PuzzleBase
{
    [SerializeField] private string correctNumber = "666";
    [SerializeField] private Transform disc;
    [SerializeField] private Transform fingerStop;
    [SerializeField] private TMP_Text[] digits;
    [SerializeField] private Rigidbody reward;
    [SerializeField] private Transform rewardDropPoint;
    [SerializeField, Min(1f)] private float dialResetDelay = 12f;
    [SerializeField, Min(1f)] private float returnSpeed = 600f;
    [SerializeField] private UnityEvent onPhoneOpened = new UnityEvent();
    [SerializeField] private UnityEvent onWrongNumber = new UnityEvent();

    private const float StopTolerance = 7f;
    private const float DigitTouchRadius = 0.023f;
    private const float CenterDeadZone = 0.025f;

    private readonly Vector2[] digitPositions = new Vector2[10];
    private Quaternion discRestRotation;
    private float stopAngle;
    private float dialAngle;
    private float turnLimit;
    private float previousFingerAngle;
    private float lastDigitTime;
    private bool hasFingerAngle;
    private string dialedNumber = string.Empty;
    private int activeDigit = -1;
    private Color digitRestColor;
    private IXRSelectInteractor activePointer;

    protected override void Awake()
    {
        base.Awake();
        if (disc == null || fingerStop == null || reward == null || rewardDropPoint == null ||
            digits == null || digits.Length != digitPositions.Length)
        {
            Debug.LogError("RotaryPhonePuzzle requires a disc, finger stop, ten digit labels and a ceiling reward.", this);
            enabled = false;
            return;
        }

        discRestRotation = disc.localRotation;
        stopAngle = GetAngle(ProjectPoint(fingerStop.position));
        for (int digit = 0; digit < digits.Length; digit++)
        {
            if (digits[digit] == null)
            {
                Debug.LogError($"RotaryPhonePuzzle is missing the label for digit {digit}.", this);
                enabled = false;
                return;
            }

            digitPositions[digit] = ProjectPoint(digits[digit].transform.position);
        }
    }

    public override void Interact()
    {
        if (!IsSolved)
            onPhoneOpened.Invoke();
    }

    public override bool IsHoverableBy(IXRHoverInteractor interactor)
    {
        return !IsSolved && interactor is XRPokeInteractor && base.IsHoverableBy(interactor);
    }

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
    {
        return !IsSolved && interactor is XRPokeInteractor && base.IsSelectableBy(interactor) &&
            (activePointer == interactor ||
             (activePointer == null && dialAngle == 0f && FindDigit(GetFingerPoint(interactor)) >= 0));
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        Vector2 point = GetFingerPoint(args.interactorObject);
        activeDigit = FindDigit(point);
        Debug.Log($"Phone touch: point={point}, digit={activeDigit}", this);
        if (activeDigit < 0)
            return;

        activePointer = args.interactorObject;
        previousFingerAngle = GetAngle(point);
        hasFingerAngle = true;
        turnLimit = Mathf.Repeat(stopAngle - GetAngle(digitPositions[activeDigit]), 360f);
        digitRestColor = digits[activeDigit].color;
        UpdateDigitColor();
        Interact();
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        if (activePointer != args.interactorObject)
            return;

        int digit = activeDigit;
        bool reachedStop = dialAngle >= turnLimit - StopTolerance;
        ClearTouch();
        if (!args.isCanceled && reachedStop)
            RecordDigit(digit);

        Debug.Log(
            $"Phone release: samePointer={activePointer == args.interactorObject}, " +
            $"canceled={args.isCanceled}, digit={activeDigit}, angle={dialAngle}, stop={turnLimit}",
            this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ClearTouch();
        dialedNumber = string.Empty;
        dialAngle = 0f;
        if (disc != null && discRestRotation != default)
            disc.localRotation = discRestRotation;
    }

    private void LateUpdate()
    {
        if (activePointer != null)
        {
            Vector2 point = GetFingerPoint(activePointer);
            if (point.sqrMagnitude < CenterDeadZone * CenterDeadZone)
            {
                hasFingerAngle = false;
                return;
            }

            float angle = GetAngle(point);
            if (hasFingerAngle)
                dialAngle = Mathf.Clamp(dialAngle + Mathf.DeltaAngle(previousFingerAngle, angle), 0f, turnLimit);

            hasFingerAngle = true;
            previousFingerAngle = angle;
            UpdateDigitColor();
        }
        else
        {
            dialAngle = Mathf.MoveTowards(dialAngle, 0f, returnSpeed * Time.deltaTime);
            if (Time.time >= lastDigitTime + dialResetDelay)
                dialedNumber = string.Empty;
        }

        disc.localRotation = Quaternion.AngleAxis(dialAngle, Vector3.up) * discRestRotation;
    }

    private Vector2 GetFingerPoint(IXRInteractor interactor)
    {
        return ProjectPoint(interactor.GetAttachTransform(this).position);
    }

    private Vector2 ProjectPoint(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        return new Vector2(local.x, local.z);
    }

    private int FindDigit(Vector2 point)
    {
        int closestDigit = -1;
        float closestDistance = DigitTouchRadius * DigitTouchRadius;
        for (int digit = 0; digit < digitPositions.Length; digit++)
        {
            float distance = (point - digitPositions[digit]).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDigit = digit;
                closestDistance = distance;
            }
        }

        return closestDigit;
    }

    private static float GetAngle(Vector2 point)
    {
        return Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg;
    }

    private void UpdateDigitColor()
    {
        digits[activeDigit].color = dialAngle >= turnLimit - StopTolerance
            ? new Color(0.35f, 1f, 0.45f)
            : new Color(1f, 0.78f, 0.24f);
    }

    private void ClearTouch()
    {
        if (activeDigit >= 0)
            digits[activeDigit].color = digitRestColor;

        activeDigit = -1;
        activePointer = null;
        hasFingerAngle = false;
    }

    private void RecordDigit(int digit)
    {
        dialedNumber += (char)('0' + digit);
        lastDigitTime = Time.time;
        if (dialedNumber.Length < correctNumber.Length)
            return;

        string number = dialedNumber;
        dialedNumber = string.Empty;

        Debug.Log($"Rotary phone submitted '{number}'", this);
        TrySubmitNumber(number);
    }

    public bool TrySubmitNumber(string number)
    {
        if (IsSolved || !isActiveAndEnabled)
            return false;

        if (!string.Equals(number?.Trim(), correctNumber, System.StringComparison.Ordinal))
        {
            Debug.LogWarning(
                $"Rotary phone got '{number}', expected '{correctNumber}'", this);
            onWrongNumber.Invoke();
            return false;
        }

        reward.transform.SetPositionAndRotation(rewardDropPoint.position, rewardDropPoint.rotation);
        reward.gameObject.SetActive(true);
        reward.isKinematic = false;
        reward.useGravity = true;
        reward.WakeUp();
        return CompletePuzzle();
    }
}
