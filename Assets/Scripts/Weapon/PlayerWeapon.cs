using System.Collections.Generic;

using Fusion;

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerHealth))]
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private ShotTracerView tracerView;
    [SerializeField] private LayerMask shotMask;
    [SerializeField, Range(0.1f, 50f)] private float range = 15f;
    [SerializeField, Range(0.05f, 2f)] private float shotInterval = 0.25f;
    [SerializeField] private int shotDamage = 25;

    [Networked] public float AimDegrees { get; set; }
    [Networked] private TickTimer FireCooldown { get; set; }

    private PlayerHealth health;
    private Rigidbody2D body2D;
    private readonly List<RaycastHit2D> hits = new();

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        body2D = GetComponent<Rigidbody2D>();
    }

    public override void FixedUpdateNetwork()
    {
        if (!health.CanAct) return;

        if (!GetInput(out PlayerNetworkInput input)) return;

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
        if (!FireCooldown.ExpiredOrNotRunning(Runner)) return;

        FireCooldown = TickTimer.CreateFromSeconds(
            Runner, shotInterval);

        FireShot(direction);
    }

    public override void Render()
    {
        weaponPivot.localRotation = Quaternion.Euler(0, 0, AimDegrees);
    }

    public void ResetForMatch()
    {
        if(!HasStateAuthority) return;

        FireCooldown = TickTimer.None;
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

        if (target != null) target.ApplyDamage(shotDamage, Object.InputAuthority);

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