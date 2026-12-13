using Fusion;
using UnityEngine;

public enum MatchPhase { 
    Waiting, Playing, Finished };
public enum MatchEndReason{ 
    None, ScoreLimit, TimeLimit, PlayerLeft, StockOut };
public enum MatchMode{ 
    Stock, Time };

public class MatchState : NetworkBehaviour
{
    [SerializeField, Min(1)] private int stockCount = 3;
    [SerializeField] private float durationInSeconds = 120f;
    [SerializeField] private BoxCollider2D blastZone;
    [SerializeField] private Transform respawnPoint;
    
    private bool tenSecondWarning;

    [SerializeField, Min(1f)] private float countdownSeconds = 5f; 
    
    [Networked] public MatchPhase Phase { get; set; }
    [Networked] public MatchEndReason EndReason { get; set; }
    [Networked] public TickTimer MatchTimer { get; set; }
    [Networked] public TickTimer CountdownTimer { get; set; }

    [Networked] public PlayerRef First { get; set; }
    [Networked] public PlayerRef Second { get; set; }
    [Networked] public PlayerRef Winner { get; set; }

    [Networked] public int FirstKills { get; set; }
    [Networked] public int SecondKills { get; set; }
    [Networked] public int FirstDeaths { get; set; }
    [Networked] public int SecondDeaths { get; set; }
    [Networked] public int FirstFalls { get; set; }
    [Networked] public int SecondFalls { get; set; }
    [Networked] public MatchMode Mode { get; set; }
    [Networked] public int FirstStocks { get; set; }
    [Networked] public int SecondStocks { get; set; }

    public Rect BlastZone
    {
        get
        {
            Bounds bounds = blastZone.bounds;
            return new Rect(bounds.min, bounds.size);
        }
    }

    public Vector2 RespawnPoint => respawnPoint.position;

    //MatchView listens, shows announcements on screen.
    public event System.Action<string> Announced;

    //private bool startRequested;
    public override void Spawned()
    {
        if (!HasStateAuthority) return;

        Phase = MatchPhase.Waiting;
        EndReason = MatchEndReason.None;
        Mode = MatchMode.Stock;

        First = Second = Winner = PlayerRef.None;

        MatchTimer = TickTimer.None;
        CountdownTimer = TickTimer.None;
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

        /*bool start = startRequested;
        startRequested = false;

        if (Phase != MatchPhase.Playing)
        {
            if (start && FindPlayerPair(out PlayerHealth first, out PlayerHealth second))
                BeginMatch(first, second);

            return;
        }*/

        //between matches, countdown to next match
        if (Phase != MatchPhase.Playing)
        {
            UpdateCountdown();
            return;
        }

        if (!FindPlayerAvatar(First, out _) || !FindPlayerAvatar(Second, out _))
        {
            FinishMatch(PlayerRef.None, MatchEndReason.PlayerLeft);
            return;
        }

        //warns when 10 match seconds remain
        float remaining =  MatchTimer.RemainingTime(Runner) ?? 0f;
        if (Mode == MatchMode.Time && !tenSecondWarning && remaining <= 10f)
        {
            tenSecondWarning = true;
            RPC_Announce("10 seconds left!");
        }

        if (MatchTimer.Expired(Runner))
        {
            int firstScore = FirstKills - FirstFalls;
            int secondScore = SecondKills - SecondFalls;

            PlayerRef winner =
                firstScore == secondScore ? PlayerRef.None :
                firstScore > secondScore ? First : Second;

            FinishMatch(winner, MatchEndReason.TimeLimit);
        }
    }

    /*public void RequestStart()
    {
        if (Object != null && Object.IsValid && HasStateAuthority)
            startRequested = true;
    }*/

    public void ToggleMode()
    {
        //only host can change the rules but never in the middle of a match
        if (!HasStateAuthority || Phase == MatchPhase.Playing) return;

        Mode = Mode == MatchMode.Stock ? MatchMode.Time : MatchMode.Stock;

        //if rules change, players need to ready up again
        ClearReady();
    }

    private void UpdateCountdown()
    {
        bool bothReady = FindPlayerPair(out PlayerHealth first, out PlayerHealth second)
            && first.GetComponent<PlayerReady>().IsReady
            && second.GetComponent<PlayerReady>().IsReady;

        //cancel when canceled or someone leaves
        if(!bothReady)
        {
            CountdownTimer = TickTimer.None;
            return;
        }

        //both ready, start countdown

        if (!CountdownTimer.IsRunning)
        {
            CountdownTimer = TickTimer.CreateFromSeconds(Runner, countdownSeconds);
            RPC_Announce("Get ready!");
            return;
        }

        if (!CountdownTimer.Expired(Runner)) return;

        //Time Up. Clear Ready for next match.
        CountdownTimer = TickTimer.None;
        ClearReady();
        BeginMatch(first, second);
    }

    private void ClearReady()
    {
        foreach (PlayerReady player in PlayerReady.All)
            player.IsReady = false;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_Announce(string message)
    {
        Announced?.Invoke(message);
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

        FirstKills = FirstDeaths = SecondKills = SecondDeaths = 0;
        FirstFalls = SecondFalls = 0;
        FirstStocks = SecondStocks = stockCount;
        tenSecondWarning = false;

        EndReason = MatchEndReason.None;
        MatchTimer = Mode == MatchMode.Time
            ? TickTimer.CreateFromSeconds(Runner, Mathf.Max(30f, durationInSeconds))
            : TickTimer.None;

        first.ResetForMatch();
        second.ResetForMatch();

        Phase = MatchPhase.Playing;

        RPC_Announce("GO!");
    }

    private void FinishMatch(PlayerRef winner, MatchEndReason reason)
    {
        if (Phase != MatchPhase.Playing) return;

        Winner = winner;
        EndReason = reason;

        MatchTimer = TickTimer.None;
        Phase = MatchPhase.Finished;

        if (reason == MatchEndReason.PlayerLeft)
        {
            RPC_Announce("Match Cancelled!");
            return;
        }

        //Time Matches end on "TIME", stock on "GAME"
        RPC_Announce(reason == MatchEndReason.TimeLimit ? "Time!" : "GAME!");
        RPC_Announce(winner == PlayerRef.None ? "Draw!" : $"P{winner.PlayerId} wins!");
    }

    public void ReportDeath(PlayerRef attacker, PlayerRef victim)
    {
        if(!HasStateAuthority || !CanPlay()) return;

        bool firstWasVictim = victim == First;
        bool selfDestruct = attacker == PlayerRef.None || attacker == victim;

        // Every KO is death for victim
        if (firstWasVictim) FirstDeaths += 1;
        else SecondDeaths += 1;

        //just like smash, a self destruct is a fall and this should ensure the oponent doesn't get credit
        if (selfDestruct)
        {
            if (firstWasVictim) FirstFalls += 1;
            else SecondFalls += 1;
        }
        else
        {
            if (firstWasVictim) SecondKills += 1;
            else FirstKills += 1;
        }

        /*if (attacker == First)
        {
            FirstKills += 1;
            SecondDeaths += 1;
        }
        else
        {
            SecondKills += 1;
            FirstDeaths += 1;
        }*/ //score system for basic healthbar system

        string victimName = $"P{victim.PlayerId}";
        RPC_Announce(selfDestruct
            ? $"{victimName} self-destructed!"
            : $"P{attacker.PlayerId} KO'd {victimName}!");
        
        //stock: every KO costs victim. regardless of hit or fall.
        if (Mode == MatchMode.Stock)
        {
            if (firstWasVictim)
            {
                FirstStocks = Mathf.Max(0, FirstStocks - 1);
            }
            else
            {
                SecondStocks = Mathf.Max(0, SecondStocks - 1);
            }

            int stocksLeft = firstWasVictim ? FirstStocks : SecondStocks;
            if (stocksLeft == 0)
            {
                RPC_Announce($"{victimName} is out!");
                FinishMatch(firstWasVictim ? Second : First, MatchEndReason.StockOut);
            }
        }
    }
}
