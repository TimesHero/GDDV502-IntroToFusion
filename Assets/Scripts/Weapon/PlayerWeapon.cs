using System.Collections.Generic;

using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerHealth))]
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private SpriteRenderer weaponSprite;
    [SerializeField] private ShotTracerView tracerView;
    [SerializeField] private LayerMask shotMask;
    [SerializeField, Range(0.1f, 50f)] private float range = 15f;
    [SerializeField, Range(0.05f, 2f)] private float shotInterval = 0.25f;
    [SerializeField] private int shotDamage = 25;
    [SerializeField, Min(1)] private int magazineSize = 6;
    [SerializeField, Min(0.1f)] private float reloadSeconds = 2f;


    [Networked] public float AimDegrees { get; set; }
    [Networked] private TickTimer FireCooldown { get; set; }
    [Networked] public int Ammo { get; set; }
    [Networked] public TickTimer ReloadTimer { get; set; }

    private PlayerHealth health;
    private Rigidbody2D body2D;
    private readonly List<RaycastHit2D> hits = new();
    public int MagazineSize => magazineSize;
    public bool IsReloading  => ReloadTimer.IsRunning;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        body2D = GetComponent<Rigidbody2D>();
    }

    public override void Spawned()
    {
        if (!HasStateAuthority) return;

        Ammo = magazineSize;
        ReloadTimer = TickTimer.None;    
    }

    public override void FixedUpdateNetwork()
    {
        //finish reload with timer ending, otherwise reload may stall if mouse leaves window
        if (HasStateAuthority)
            FinishReloadIfReady();

        if (!health.CanAct) return;

        if (!GetInput(out PlayerNetworkInput input)) return;

        //Pressing R is request only, TryStartReload decides
        if (HasStateAuthority && input.Buttons.IsSet(PlayerAction.Reload))
            TryStartReload();

        if (!input.AimValid) return;

        Vector2 target = input.AimWorldPosition;
        if (!IsFinite(target.x) || !IsFinite(target.y)) return;

        target.x = Mathf.Clamp(target.x, -500f, 500f);
        target.y = Mathf.Clamp(target.y, -500f, 500f);

        Vector2 offset = target - body2D.position;
        if (offset.sqrMagnitude < 0.001f) return;

        Vector2 direction = offset.normalized;
        AimDegrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (!HasStateAuthority) return;
        if (!input.Buttons.IsSet(PlayerAction.Shoot)) return;

        //can't shoot while reloading or empty mag
        if (IsReloading || Ammo <= 0) return;

        if (!FireCooldown.ExpiredOrNotRunning(Runner)) return;

        FireCooldown = TickTimer.CreateFromSeconds(
            Runner, shotInterval);

        //Host accepted shot, use one round
        Ammo = Mathf.Max(0, Ammo - 1);

        //firing ends invulnerability
        health.EndInvulnerability();

        FireShot(direction);
    }

    public override void Render()
    {
        weaponPivot.localRotation = Quaternion.Euler(0, 0, AimDegrees);
        //flip gun like sprite flips when aiming
        if(weaponSprite != null)
            weaponSprite.flipY = Mathf.Abs(AimDegrees) > 90f;
    }

    public void ResetForMatch()
    {
        if(!HasStateAuthority) return;

        FireCooldown = TickTimer.None;

        Ammo = magazineSize;
        ReloadTimer = TickTimer.None;
    }

    public void CancelReload()
    {
        if (!HasStateAuthority) return;

        ReloadTimer = TickTimer.None;
    }

    private void TryStartReload()
    {
        //Dead players can't reload
        if (health.IsDead) return;

        //Already reloading, so ignore extra press/request
        if (IsReloading) return;

        //Magazine is full
        if (Ammo >= magazineSize) return;

        ReloadTimer = TickTimer.CreateFromSeconds(Runner, reloadSeconds);
    }

    private void FinishReloadIfReady()
    {
        if (!IsReloading || !ReloadTimer.Expired(Runner)) return;

        Ammo = magazineSize; ReloadTimer = TickTimer.None;
    }

    private void FireShot(Vector2 direction)
    {
        Vector2 origin = body2D.position;

        ContactFilter2D filter = new();
        filter.SetLayerMask(shotMask);
        filter.useTriggers = false;

        hits.Clear();
        int count = Runner.GetPhysicsScene2D().Raycast(
            origin, direction, range, filter, hits);

        Vector2 end = origin + direction * range;

        float nearestHit = float.PositiveInfinity;
        Collider2D nearestCollider = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = hits[i];
            if (hit.collider == null) continue;

            NetworkObject owner = hit.collider.GetComponentInParent<NetworkObject>();

            if (owner == Object) continue;

            PlayerHealth opposingHealth = 
                hit.collider.GetComponentInParent<PlayerHealth>();

            if (opposingHealth != null && opposingHealth.IsDead) continue; 

            if (hit.distance > nearestHit) continue;

            nearestHit = hit.distance;
            nearestCollider = hit.collider;

            end = hit.point;
        }

        int hitKind = 0; // 0 = miss, 1 = terrain, 2 = enemy
        PlayerHealth target = null;

        if (nearestCollider != null)
        {
            target = nearestCollider.GetComponentInParent<PlayerHealth>();
            hitKind = target == null ? 1 : 2;
        }

                if (target != null) target.ApplyDamage(shotDamage, Object.InputAuthority, direction);

        RPC_ShowShot(origin, end, hitKind);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowShot(Vector2 origin, Vector2 end, int hitKind)
    {
        tracerView.Show(origin, end, hitKind);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}