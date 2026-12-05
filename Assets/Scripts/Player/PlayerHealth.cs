using Fusion;
using Fusion.Addons.Physics;

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(NetworkRigidbody), typeof(PlayerWeapon))]
public class PlayerHealth : NetworkBehaviour
{
    public const int MaxHealth = 100;
    private const float RespawnSeconds = 3f;

    [Networked] public int Health { get; set; }
    [Networked] public TickTimer RespawnTimer { get; set; }
    [Networked] private Vector3 SpawnPosition { get; set; }
    [Networked] public MatchState Match { get; set; }

    public bool IsDead => Health <= 0;
    public bool CanAct => !IsDead && Match != null && Match.CanPlay();

    private Rigidbody2D body2D;
    private NetworkRigidbody networkBody;
    private PlayerWeapon weapon;

    private void Awake()
    {
        body2D = GetComponent<Rigidbody2D>();
        networkBody = GetComponent<NetworkRigidbody>();
        weapon = GetComponent<PlayerWeapon>();
    }

    public override void Spawned()
    {
        if (!HasStateAuthority) return;

        SpawnPosition = transform.position;
        Health = MaxHealth;
        RespawnTimer = TickTimer.None;
    }

    public bool ApplyDamage(int amount, PlayerRef attacker)
    {
        if (!HasStateAuthority || !CanAct || amount <= 0) return false;

        Health -= Mathf.Min(amount, Health);

        if (IsDead)
        {
            RespawnTimer = TickTimer.CreateFromSeconds(Runner, RespawnSeconds);

            Vector2 velocity = body2D.linearVelocity;
            velocity.x = 0;
            body2D.linearVelocity = velocity;

            Match.ReportDeath(attacker, Object.InputAuthority);
        }

        Debug.Log($"Player {Object.InputAuthority} - {Health} HP");
        return true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || !IsDead) return;
        if (Match == null || !Match.CanPlay()) return;
        if (!RespawnTimer.Expired(Runner)) return;

        ResetForMatch();
    }

    public void ResetForMatch()
    {
        if (!HasStateAuthority) return;

        networkBody.Teleport(SpawnPosition, Quaternion.identity);
        
        body2D.linearVelocity = Vector2.zero;
        body2D.angularVelocity = 0f;

        Health = MaxHealth;
        RespawnTimer = TickTimer.None;

        weapon.ResetForMatch();

        Debug.Log($"Respawned player {Object.InputAuthority}", this);
    }
}