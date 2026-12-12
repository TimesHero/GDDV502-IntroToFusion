using Fusion;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchView : MonoBehaviour
{
    [SerializeField] private MatchState match;
    [SerializeField] private Button startMatchButton;
    [SerializeField] private Button modeButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text firstText;
    [SerializeField] private TMP_Text secondText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text announceText;
    [SerializeField] private float announceSeconds = 2f;

    private TMP_Text modeButtonText;
    private readonly Queue<string> announcements = new();
    private float nextAnnounceTime;

    private void Awake()
    {
        // Hook the button up in code so it can't come unwired in the scene.
        startMatchButton.onClick.AddListener(StartMatch);

        // Nobody can start a match until two players are connected.
        startMatchButton.gameObject.SetActive(false);

        modeButton.onClick.AddListener(ToggleMode);
        modeButtonText = modeButton.GetComponentInChildren<TMP_Text>();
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
            startMatchButton.gameObject.SetActive(false);
            modeButton.gameObject.SetActive(false);
            return;
        }
        //No Match, no timer
        timerText.text = $"{match.Mode} - " + (match.Phase == MatchPhase.Waiting ? "Waiting..." : "Match Over");

        if (match.Phase == MatchPhase.Waiting)
            statusText.text = "Waiting for 2 players and the Host.";
        else if (match.EndReason == MatchEndReason.PlayerLeft)
            statusText.text = "Match cancelled. A player left.";
        else if (match.Winner == PlayerRef.None)
            statusText.text = "Draw! Time Expired!";
        else
            statusText.text = $"Winner: {match.Winner} - {match.EndReason}";

        // Only the host can start a match, so only the host sees the button.
        bool canStart = match.HasStateAuthority && match.FindPlayerPair(out _, out _);
        startMatchButton.gameObject.SetActive(canStart);

        //Only host can change rules, only host can see the mode button.
        modeButton.gameObject.SetActive(match.HasStateAuthority);
        modeButtonText.text = $"Mode: {match.Mode}";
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
            announceText.text = announcements.Dequeue();
            nextAnnounceTime = Time.time + announceSeconds;
        }
        else
        {
            announceText.text = "";
        }
    }

    public void StartMatch()
    {
        match.RequestStart();
        startMatchButton.gameObject.SetActive(false);
    }

    public void ToggleMode()
    {
        match.ToggleMode();
    }
}
