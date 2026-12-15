using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public enum SessionState { NotStarted, Running, Won, Lost }

    public static GameManager Instance { get; private set; }
    [SerializeField] private float muteTime = 6f;
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private PuzzleProgress puzzleProgress;
    [SerializeField] private UnityEvent onGameStarted = new UnityEvent();
    [SerializeField] private UnityEvent onGameWon = new UnityEvent();
    [SerializeField] private UnityEvent onGameLost = new UnityEvent();

    private Coroutine audioMute;
    private float volumeBeforeMute;

    public SessionState State { get; private set; } = SessionState.NotStarted;
    public PuzzleProgress Progress => puzzleProgress;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one GameManager should be active in a scene.", this);
            enabled = false;
            return;
        }

        Instance = this;
        StartGame();
        if (countdownTimer == null)
            countdownTimer = FindFirstObjectByType<CountdownTimer>();

        if (puzzleProgress == null)
            puzzleProgress = FindFirstObjectByType<PuzzleProgress>();

        if (countdownTimer == null)
            Debug.LogWarning("GameManager has no CountdownTimer assigned.", this);

        if (puzzleProgress == null)
            Debug.LogWarning("GameManager has no PuzzleProgress assigned.", this);
    }

    private void OnEnable()
    {
        if (countdownTimer != null)
            countdownTimer.Finished += LoseGame;
    }

    private void OnDisable()
    {
        if (audioMute != null)
        {
            StopCoroutine(audioMute);
            RestoreAudioVolume();
        }

        if (countdownTimer != null)
            countdownTimer.Finished -= LoseGame;

        if (Instance == this)
            Instance = null;
    }

    public void MuteAudioForOneSecond()
    {
        if (!isActiveAndEnabled)
            return;

        if (audioMute == null)
            volumeBeforeMute = AudioListener.volume;
        else
            StopCoroutine(audioMute);

        AudioListener.volume = 0f;
        audioMute = StartCoroutine(RestoreAudioAfterDelay());
    }

    private IEnumerator RestoreAudioAfterDelay()
    {
        yield return new WaitForSecondsRealtime(muteTime);
        RestoreAudioVolume();
    }

    private void RestoreAudioVolume()
    {
        AudioListener.volume = volumeBeforeMute;
        audioMute = null;
    }

    public void StartGame()
    {
        if (State == SessionState.Running)
            return;

        State = SessionState.Running;
        // countdownTimer?.StartTimer();
        // invoke test after 2 seconds
        Invoke(nameof(test), 0.5f);
    }

    public void WinGame()
    {
        if (State != SessionState.Running)
            return;
        if (State == SessionState.Lost)
            return;
        State = SessionState.Won;
        // countdownTimer?.StopTimer();
        onGameWon.Invoke();
    }

    public void LoseGame()
    {   
        if (State == SessionState.NotStarted)
            return;
        if (State != SessionState.Running)
            return;
        if (State == SessionState.Won)
            return;
        State = SessionState.Lost;
        // countdownTimer?.StopTimer();
        onGameLost.Invoke();
    }
    public void test()
    {onGameStarted.Invoke();}
}
