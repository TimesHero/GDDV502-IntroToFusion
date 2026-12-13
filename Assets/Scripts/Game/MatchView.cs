using Fusion;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchView : MonoBehaviour
{
    [SerializeField] private MatchState match;

    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text readyButtonText;
    [SerializeField] private TMP_Text readyText;
    
    [SerializeField] private string readyLabel = "Ready?";
    [SerializeField] private string cancelLabel = "Cancel Ready";

    [SerializeField] private Button modeButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text firstText;
    [SerializeField] private TMP_Text secondText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text announceText;
    [SerializeField] private float announceSeconds = 2f;

    [Header("Announcer Voice")]
    [SerializeField] private AudioSource voice;
    [SerializeField] private AudioClip getReadyClip;
    [SerializeField] private AudioClip goClip;
    [SerializeField] private AudioClip gameClip;
    [SerializeField] private AudioClip timeClip;
    [SerializeField] private AudioClip drawClip;
    [SerializeField] private AudioClip p1WinsClip;
    [SerializeField] private AudioClip p2WinsClip;
    [SerializeField] private AudioClip tenSecondsClip;

    [SerializeField] private TMP_Text modeButtonText;
    [SerializeField] private string modeLabel = "Mode: ";

    private readonly Queue<string> announcements = new();
    private float nextAnnounceTime;

    private void Awake()
    {
        readyButton.gameObject.SetActive(false);

        modeButton.gameObject.SetActive(false);

        match.Announced += QueueAnnouncement;
        announceText.text = "";
    }

    private void OnDestroy()
    {
        if (match != null)
            match.Announced -= QueueAnnouncement;
    }

    private void Update()
    {
        UpdateAnnouncements();

        if (match == null || match.Object == null || !match.Object.IsValid) return;
        if (match.Runner == null || !match.Runner.IsRunning) return;

        playerText.text = $"You: P{match.Runner.LocalPlayer.PlayerId}";

        if (match.First != PlayerRef.None)
        {
            if (match.Mode == MatchMode.Stock)
            {
                firstText.text = $"P{match.First.PlayerId}: {match.FirstStocks} stocks";
                secondText.text = $"P{match.Second.PlayerId}: {match.SecondStocks} stocks";
            }
            else
            {
                firstText.text = $"P{match.First.PlayerId}: {match.FirstKills - match.FirstFalls} pts";
                secondText.text = $"P{match.Second.PlayerId}: {match.SecondKills - match.SecondFalls} pts";
            }
        }

        if (match.Phase == MatchPhase.Playing)
        {
            float remainingTime = match.MatchTimer.RemainingTime(match.Runner) ?? 0f;
                        timerText.text = match.Mode == MatchMode.Time
                ? $"Time: {Mathf.CeilToInt(Mathf.Max(0f, remainingTime))}"
                : "Stock Match";

            // A match is running, so clear old messages and keep the button hidden.
            statusText.text = "";
            readyButton.gameObject.SetActive(false);
            readyText.text = "";

            modeButton.gameObject.SetActive(false);
            return;
        }
        //No Match, no timer
        timerText.text = $"{match.Mode} - " + (match.Phase == MatchPhase.Waiting ? "Waiting..." : "Match Over");

        if (match.Phase == MatchPhase.Waiting)
            statusText.text = "Waiting for 2 players.";
        else if (match.EndReason == MatchEndReason.PlayerLeft)
            statusText.text = "Match cancelled. A player left.";
        else if (match.Winner == PlayerRef.None)
            statusText.text = "Draw! Time Expired!";
        else
            statusText.text = $"Winner: {match.Winner} - {match.EndReason}";

        //both players get ready button when 2 players are available
        bool twoPlayers = PlayerReady.All.Count >= 2;
        readyButton.gameObject.SetActive(twoPlayers && PlayerReady.Local != null);

        if (PlayerReady.Local != null)
            readyButtonText.text = PlayerReady.Local.IsReady ? cancelLabel : readyLabel;

            readyText.text = twoPlayers ? ReadyLine() : "";

        //Only host can change rules, only host can see the mode button.
        modeButton.gameObject.SetActive(match.HasStateAuthority);
        modeButtonText.text = modeLabel + match.Mode;
    }

    private void QueueAnnouncement (string message)
    {
        announcements.Enqueue(message);
    }

    private void UpdateAnnouncements()
    {
        //currnet message still has time left
        if (Time.time < nextAnnounceTime) return;

        if (announcements.Count > 0)
        {
            string message = announcements.Dequeue();
            announceText.text = message;
            PlayVoice(message);

            nextAnnounceTime = Time.time + announceSeconds;
        }
        else
        {
            announceText.text = "";
        }
    }

    public void ToggleReady()
    {
        //ask host to flip this players ready. Host owns it.
        if (PlayerReady.Local != null)
            PlayerReady.Local.RPC_ToggleReady();
    }
    
    private void PlayVoice(string message)
    {
        //picks clip that matches message
        AudioClip clip = message switch
        {
            "Get ready!" => getReadyClip,
            "GO!" => goClip,
            "GAME!" => gameClip,
            "Time!" => timeClip,
            "Draw!" => drawClip,
            "P1 wins!" => p1WinsClip,
            "P2 wins!" => p2WinsClip,
            "10 seconds left!" => tenSecondsClip,
            _ => null
        };

        if (clip != null) voice.PlayOneShot(clip);
    }

    private string ReadyLine()
    {
        string line = "";
        foreach (PlayerReady player in PlayerReady.All)
        {
            string state = player.IsReady ? "Ready" : "Not Ready";
            line += $"P{player.Object.InputAuthority.PlayerId}: {state}   ";
        }

        //Both Ready. Count down
        if (match.CountdownTimer.IsRunning)
        {
            float remaining = match.CountdownTimer.RemainingTime(match.Runner) ?? 0f;
            line += $"\nStarting in {Mathf.CeilToInt(remaining)}";
        }

        return line;
    }

    public void ToggleMode()
    {
        match.ToggleMode();
    }
}
