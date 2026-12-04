using Fusion;
using UnityEngine;

public enum MatchPhase { Waiting, Playing, Finished };
public enum MatchEndReason { None, ScoreLimit, TimeLimit, PlayerLeft };
public class MatchState : NetworkBehaviour
{
    [SerializeField] private int scoreToWin = 3;
    [SerializeField] private float durationInSeconds = 120f;
    
    [Networked] public MatchPhase Phase { get; set; }
    [Networked] public MatchEndReason EndReason { get; set; }
    [Networked] public TickTimer MatchTimer { get; set; }

    [Networked] public PlayerRef First { get; set; }
    [Networked] public PlayerRef Second { get; set; }
    [Networked] public PlayerRef Winner { get; set; }

    [Networked] public int FirstKills { get; set; }
    [Networked] public int SecondKills { get; set; }
    [Networked] public int FirstDeaths { get; set; }
    [Networked] public int SecondDeaths { get; set; }

    private bool startRequested;
    public override void Spawned()
    {
        if (!HasStateAuthority) return;

        Phase = MatchPhase.Waiting;
        EndReason = MatchEndReason.None;

        First = Second = Winner = PlayerRef.None;

        MatchTimer = TickTimer.None;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        //Link PlayerHealths to this MatchState
        foreach(PlayerRef player in Runner.ActivePlayers)
        {
            if(FindPlayerAvatar(player, out PlayerHealth health))
            {
                if(health.Match != this)
                    health.Match = this;
            }
        }

        bool start = startRequested;
        startRequested = false;

        if (Phase != MatchPhase.Playing)
        {
            if (start && FindPlayerPair(out PlayerHealth first, out PlayerHealth second))
                BeginMatch(first, second);

            return;
        }

        if (!FindPlayerAvatar(First, out _) || !FindPlayerAvatar(Second, out _))
        {
            FinishMatch(PlayerRef.None, MatchEndReason.PlayerLeft);
            return;
        }

        if (MatchTimer.Expired(Runner))
        {
            PlayerRef winner =
                FirstKills == SecondKills ? PlayerRef.None :
                FirstKills > SecondKills ? First : Second;

            FinishMatch(winner, MatchEndReason.TimeLimit);
        }
    }

    public void RequestStart()
    {
        if (Object != null && Object.IsValid && HasStateAuthority)
            startRequested = true;
    }

    public bool CanPlay()
    {
        return
            Object != null && Object.IsValid
            && Phase == MatchPhase.Playing && !MatchTimer.Expired(Runner)
            && FindPlayerAvatar(First, out _) && FindPlayerAvatar(Second, out _);
    }

    public bool FindPlayerAvatar(PlayerRef player, out PlayerHealth health)
    {
        health = null;

        if (player ==PlayerRef.None) return false;

        bool connected = false;
        foreach(PlayerRef active in Runner.ActivePlayers)
        {
            if (active == player)
            {
                connected = true;
                break;
            }
        }

        if (!connected) return false;

        if (!Runner.TryGetPlayerObject(player, out NetworkObject avatar))
            return false;

        if (!avatar.IsValid) return false;

        health = avatar.GetComponent<PlayerHealth>();

        return health != null;
    }

    public bool FindPlayerPair(out PlayerHealth first, out PlayerHealth second)
    {
        first = second = null;
        int count = 0;

        foreach(PlayerRef active in Runner.ActivePlayers)
        {
            if(!FindPlayerAvatar(active, out PlayerHealth health)) return false;

            if (count == 0) first = health;
            else if(count == 1) second = health;

            count += 1;
        }

        return count >= 2;
    }

    private void BeginMatch(PlayerHealth first, PlayerHealth second)
    {
        First = first.Object.InputAuthority;
        Second = second.Object.InputAuthority;

        FirstKills = FirstDeaths =SecondKills = SecondDeaths = 0;

        EndReason = MatchEndReason.None;
        MatchTimer = TickTimer.CreateFromSeconds(
            Runner, 
            Mathf.Max(30f, durationInSeconds));

            first.ResetForMatch();
            second.ResetForMatch();

            Phase = MatchPhase.Playing;
    }

    private void FinishMatch(PlayerRef winner, MatchEndReason reason)
    {
        if (Phase != MatchPhase.Playing) return;

        Winner = winner;
        EndReason = reason;

        MatchTimer = TickTimer.None;
        Phase = MatchPhase.Finished;
    }

    public void ReportDeath(PlayerRef attacker, PlayerRef victim)
    {
        if(!HasStateAuthority || !CanPlay()) return;

        if (attacker == First)
        {
            FirstKills += 1;
            SecondDeaths += 1;
        }
        else
        {
            SecondKills += 1;
            FirstDeaths += 1;
        }

        int scoreToCheck = attacker == First ? FirstKills : SecondKills;
        if (scoreToCheck >= Mathf.Max(1,scoreToWin))
            FinishMatch(attacker, MatchEndReason.ScoreLimit);
    }
}
