using Fusion;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(PlayerHealth), typeof(PlayerWeapon))]
public class PlayerAnimation : NetworkBehaviour
{
    [SerializeField] private NetworkMecanimAnimator networkAnimator;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private RuntimeAnimatorController[] slotControllers;

    private Rigidbody2D body2D;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerWeapon weapon;
    private float lastY;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int HurtHash = Animator.StringToHash("Hurt");

    private void Awake()
    {
        body2D = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        weapon = GetComponent<PlayerWeapon>();
    }

    public override void Spawned()
    {
        //Player1(Host) is first controler, Player2(Client) is 2nd
        int slot = Mathf.Abs(Object.InputAuthority.PlayerId - 1) %slotControllers.Length;
        networkAnimator.Animator.runtimeAnimatorController = slotControllers[slot];

        lastY = body2D.position.y;
    }

    public override void FixedUpdateNetwork()
    {
        //Only host and controlling player have input
        //NetworkMecanimAnimator copies host's animator to everyone else.
        if(!GetInput(out PlayerNetworkInput input)) return;

        Animator animator = networkAnimator.Animator;

        //float speed = health.CanAct ? Mathf.Abs(input.MoveX) : 0f; //for healthbar system
        float speed = health.CanAct ? Mathf.Abs(input.MoveX) : 0f;
        animator.SetFloat(SpeedHash, speed);

        //jumping or falling decided by body movement +/- since last tick
        float VerticalSpeed = (body2D.position.y - lastY) / Runner.DeltaTime;
        lastY = body2D.position.y;
        animator.SetFloat(VerticalSpeedHash, VerticalSpeed);

        animator.SetBool(GroundedHash, movement.IsGrounded());
        animator.SetBool(HurtHash, health.InHitstun);
    }

    public override void Render()
    {
        //with AimDegrees being networked, both screens should flip the sprite appropriately
        float aim = weapon.AimDegrees;
        bodySprite.flipX = aim > 90f || aim < -90f;
    }
}
