using Fusion;
using Fusion.Addons.Physics;

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(NetworkRigidbody), typeof(PlayerWeapon))]
public class PlayerHealth : NetworkBehaviour
{
    //public const int MaxHealth = 100;
    private const float RespawnSeconds = 3f;

    [SerializeField, Min(0f)] private float invulnerableSeconds = 3f;
    [SerializeField, Min(0f)] private float baseKnockbackForce = 4f;
    [SerializeField, Min(0f)] private float knockBackPerPercent = 0.08f;
    [SerializeField, Min(0f)] private float baseHitstun = 0.25f;
    [SerializeField, Min(0f)] private float hitstunPerPercent = 0.004f;
    [SerializeField, Min(0f)] private float creditSeconds = 5f;

    [Networked] public TickTimer InvulnerableTimer { get; set; }

    //For Basic Healthbar system
    //[Networked] public int Health { get; set; } 

    //For Health % like smash bros where damage increases knockback and hitstun
    [Networked] public int Percent { get; set; }
    [Networked] public NetworkBool KnockedOut { get; set; }
    [Networked] public TickTimer HitstunTimer { get; set; }
    [Networked] public PlayerRef LastAttacker { get; set; }
    [Networked] public TickTimer CreditTimer { get; set; }

    [Networked] public TickTimer RespawnTimer { get; set; }
    [Networked] private Vector3 SpawnPosition { get; set; }
    [Networked] public MatchState Match { get; set; }

    //public bool IsDead => Health <= 0; //For Basic Healthbar system
    public bool IsDead => KnockedOut; //For Health % like smash bros where damage
    public bool CanAct => !IsDead && Match != null && Match.CanPlay();
    public bool IsInvulnerable => !InvulnerableTimer.ExpiredOrNotRunning(Runner);
    public bool InHitstun => !HitstunTimer.ExpiredOrNotRunning(Runner);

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
        //Health = MaxHealth;

        //percent based health system
        Percent = 0;
        KnockedOut = false;
        HitstunTimer = TickTimer.None;
        LastAttacker = PlayerRef.None;
        CreditTimer = TickTimer.None;

        RespawnTimer = TickTimer.None;
        InvulnerableTimer = TickTimer.None;
    }
/*  
    public bool ApplyDamage(int amount, PlayerRef attacker) //for basic healthbar system
    {
        if (!HasStateAuthority || !CanAct || amount <= 0) return false;

        //Host to refuse damage while *this* player is invulnerable
        if(IsInvulnerable) return false;

        Health -= Mathf.Min(amount, Health);

        if (IsDead)
        {
            RespawnTimer = TickTimer.CreateFromSeconds(Runner, RespawnSeconds);

            Vector2 velocity = body2D.linearVelocity;
            velocity.x = 0;
            body2D.linearVelocity = velocity;

            //dying while reloading cancels reloading
            weapon.CancelReload();

            Match.ReportDeath(attacker, Object.InputAuthority);
        }

        Debug.Log($"Player {Object.InputAuthority} - {Health} HP");
        return true;
    }
*/
    public bool ApplyDamage(int amount, PlayerRef attacker, Vector2 hitDirection) //for % based system
    {
        if (!HasStateAuthority || !CanAct || amount <= 0) return false;

        //Host to refuse damage while *this* player is invulnerable
        if(IsInvulnerable) return false;

        Percent = Mathf.Min(999, Percent + amount);//caps at 999% like in smash bros

        //push tartget away from shot, higher % the further the knockback
        float force = baseKnockbackForce + Percent * knockBackPerPercent;
        Vector2 launch = (hitDirection.normalized + Vector2.up * 0.5f).normalized;
        body2D.linearVelocity = launch * force;

        //stops playermovement from steering so knockback can't be cancelled
        HitstunTimer = TickTimer.CreateFromSeconds(Runner, baseHitstun + Percent * hitstunPerPercent);

        //remeber who hit last, if this fighhter is ko'd before timer runs out, credit is given.
        LastAttacker = attacker;
        CreditTimer = TickTimer.CreateFromSeconds(Runner, creditSeconds);
        
        Debug.Log($"Player {Object.InputAuthority} - {Percent}%");
        return true;
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        // Only the host keeps score, and only while a match is running.
        if (!HasStateAuthority || IsDead || Match == null || !Match.CanPlay()) return;

        // Only the other fighter counts. Touching the stage doesn't.
        PlayerHealth other = collision.gameObject.GetComponentInParent<PlayerHealth>();
        if (other == null || other == this) return;

        // Touching works like a hit with no damage: the other fighter gets credit for 5 seconds.
        LastAttacker = other.Object.InputAuthority;
        CreditTimer = TickTimer.CreateFromSeconds(Runner, creditSeconds);
    }

    public override void FixedUpdateNetwork()
    {
        //if (!HasStateAuthority || !IsDead) return; //for basic healthbar system

        if (!HasStateAuthority) return;
        if (Match == null || !Match.CanPlay()) return;
        if (!IsDead)
        {
            if (!Match.BlastZone.Contains(body2D.position)) 
                KnockOut();
            
            return;
        }

        if (!RespawnTimer.Expired(Runner)) return;

        ResetForMatch(); //spawn in starting positions

        networkBody.Teleport(Match.RespawnPoint, Quaternion.identity);

        //starts protection when respawn after death
        InvulnerableTimer = TickTimer.CreateFromSeconds(Runner, invulnerableSeconds);
    }

    public void ResetForMatch()
    {
        if (!HasStateAuthority) return;

        networkBody.Teleport(SpawnPosition, Quaternion.identity);
        
        body2D.linearVelocity = Vector2.zero;
        body2D.angularVelocity = 0f;

        //Health = MaxHealth;

        //percent based health system
        Percent = 0;
        KnockedOut = false;
        HitstunTimer = TickTimer.None;
        LastAttacker = PlayerRef.None;
        CreditTimer = TickTimer.None;

        RespawnTimer = TickTimer.None;
        InvulnerableTimer = TickTimer.None;

        weapon.ResetForMatch();

        Debug.Log($"Respawned player {Object.InputAuthority}", this);
    }

    private void KnockOut()
    {
        //only credit last attacker within the window
        PlayerRef attacker = CreditTimer.ExpiredOrNotRunning(Runner) ? PlayerRef.None : LastAttacker;

        KnockedOut = true;
        RespawnTimer = TickTimer.CreateFromSeconds(Runner, RespawnSeconds);

        //dying while reloading cancels reloading
        weapon.CancelReload();

        Match.ReportDeath(attacker, Object.InputAuthority);
    }

    public void EndInvulnerability()
    {
        if (!HasStateAuthority) return;

        InvulnerableTimer = TickTimer.None;
    }
}