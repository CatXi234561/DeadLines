using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class FinalDoorPuzzle : PuzzleBase
{
    [Header("Keypad display")]
    [SerializeField] private TMP_Text codeDisplay;
    [SerializeField] private Color inputColor = new Color(0.25f, 1f, 0.5f);
    [SerializeField] private Color nextDigitColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color errorColor = new Color(1f, 0.35f, 0.3f);


    [Header("Unlock requirements")]
    [SerializeField] private DoorKeySocket keySocket;
    [SerializeField] private string correctDateCode = "12021975";

    [Header("Door animation")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string openTrigger = "Open";

    [Header("Events")]
    [SerializeField] private UnityEvent onKeypadOpened = new UnityEvent();
    [SerializeField] private UnityEvent onCodeChanged = new UnityEvent();
    [SerializeField] private UnityEvent onMissingKey = new UnityEvent();
    [SerializeField] private UnityEvent onWrongCode = new UnityEvent();
    [SerializeField] private UnityEvent onDoorOpened = new UnityEvent();

    private string enteredCode = string.Empty;

    public string EnteredCode => enteredCode;
    public int RequiredDigitCount => correctDateCode == null ? 0 : correctDateCode.Length;

    private void Start()
    {
        RefreshDisplay();
    }

    private void RefreshDisplay(string status = null)
    {
        if (codeDisplay == null)
            return;

        codeDisplay.color = status == null || IsSolved ? inputColor : errorColor;
        if (status != null)
        {
            codeDisplay.text = status;
            return;
        }

        codeDisplay.text = enteredCode;
        if (enteredCode.Length < RequiredDigitCount)
        {
            string nextColor = ColorUtility.ToHtmlStringRGB(nextDigitColor);
            codeDisplay.text += $"<color=#{nextColor}>_</color>";
            codeDisplay.text += new string('_', RequiredDigitCount - enteredCode.Length - 1);
        }
    }

    private void NotifyCodeChanged()
    {
        RefreshDisplay();
        onCodeChanged.Invoke();
    }


    public override void Interact()
    {
        if (!IsSolved)
            onKeypadOpened.Invoke();
    }

    public bool PressDigit(int digit)
    {
        if (IsSolved || digit < 0 || digit > 9 || enteredCode.Length >= RequiredDigitCount)
            return false;

        enteredCode += (char)('0' + digit);
        NotifyCodeChanged();
        return true;
    }

    public void ClearCode()
    {
        if (IsSolved)
            return;

        enteredCode = string.Empty;
        NotifyCodeChanged();
    }

    public void DeleteLastDigit()
    {
        if (IsSolved || enteredCode.Length == 0)
            return;

        enteredCode = enteredCode.Substring(0, enteredCode.Length - 1);
        NotifyCodeChanged();
    }

    public bool SubmitCode()
    {
        if (IsSolved || RequiredDigitCount == 0)
            return false;
        if (enteredCode.Length != RequiredDigitCount)
        {
            RefreshDisplay("ENTER ALL DIGITS");
            return false;
        }

        if (keySocket == null || !keySocket.HasInsertedKey)
        {
            RefreshDisplay("INSERT KEY");
            onMissingKey.Invoke();
            return false;
        }

        if (!string.Equals(enteredCode, correctDateCode, System.StringComparison.Ordinal))
        {
            ClearCode();
            RefreshDisplay("WRONG CODE");
            onWrongCode.Invoke();
            return false;
        }

        CompletePuzzle();
        RefreshDisplay("UNLOCKED");

        if (doorAnimator != null && !string.IsNullOrWhiteSpace(openTrigger))
            doorAnimator.SetTrigger(openTrigger);

        onDoorOpened.Invoke();
        GameManager.Instance?.WinGame();
        return true;
    }
}
