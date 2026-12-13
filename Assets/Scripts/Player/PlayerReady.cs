using System.Collections.Generic;

using Fusion;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerReady : NetworkBehaviour
{
    //lists every player on screens so UI can list who is ready
    public static readonly List <PlayerReady> All = new(); 

    //For this screen's player only
    public static PlayerReady Local { get; private set; }

    [Networked] public NetworkBool IsReady { get; set; }

    private PlayerHealth health;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    public override void Spawned()
    {
        All.Add(this);

        //HasInputAuthority true only on this player's screen
        if(HasInputAuthority) Local = this;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        All.Remove(this);

        if (HasInputAuthority) Local = null;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_ToggleReady()
    {
        //cant ready up in middle of match
        if (health.Match != null && health.Match.Phase == MatchPhase.Playing) return;

        IsReady = !IsReady;
    }

}