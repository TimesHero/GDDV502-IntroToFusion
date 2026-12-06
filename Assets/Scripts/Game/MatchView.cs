using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchView : MonoBehaviour
{
    [SerializeField] private MatchState match;
    [SerializeField] private Button startMatchButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text firstText;
    [SerializeField] private TMP_Text secondText;
    [SerializeField] private TMP_Text timerText;

    private void Awake()
    {
        // Hook the button up in code so it can't come unwired in the scene.
        startMatchButton.onClick.AddListener(StartMatch);

        // Nobody can start a match until two players are connected.
        startMatchButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (match == null || match.Object == null || !match.Object.IsValid) return;
        if (match.Runner == null || !match.Runner.IsRunning) return;

        playerText.text = $"You: P{match.Runner.LocalPlayer.PlayerId}";

        if (match.First != PlayerRef.None)
        {
            firstText.text = $"P{match.First.PlayerId}: {match.FirstKills} K / {match.FirstDeaths} D";
            secondText.text = $"P{match.Second.PlayerId}: {match.SecondKills} K / {match.SecondDeaths} D";
        }

        if (match.Phase == MatchPhase.Playing)
        {
            float remainingTime = match.MatchTimer.RemainingTime(match.Runner) ?? 0f;
            timerText.text = $"Time: {Mathf.CeilToInt(Mathf.Max(0f, remainingTime))}";

            // A match is running, so clear old messages and keep the button hidden.
            statusText.text = "";
            startMatchButton.gameObject.SetActive(false);
            return;
        }
        //No Match, no timer
        timerText.text = match.Phase == MatchPhase.Waiting ? "Waiting..." : "Match Over";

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
    }

    public void StartMatch()
    {
        match.RequestStart();
        startMatchButton.gameObject.SetActive(false);
    }
}
