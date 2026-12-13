using Fusion;
using UnityEngine;


[RequireComponent(
    typeof(Rigidbody2D),
    typeof(BoxCollider2D),
    typeof(PlayerHealth))]
public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private LayerMask groundMask;

    [Networked] private NetworkButtons PreviousButtons { get; set; }
    [Networked] public int JumpCount { get; set; }

    private Rigidbody2D body2D;
    private BoxCollider2D hitbox;
    private PlayerHealth health;

    private void Awake()
    {
        body2D = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<BoxCollider2D>();
        health = GetComponent<PlayerHealth>();
    }

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out PlayerNetworkInput networkInput)) return;

        bool jumpPressed = networkInput.Buttons.WasPressed(
            PreviousButtons,
            PlayerAction.Jump);

        PreviousButtons = networkInput.Buttons;

        // Dead, waiting for the match, or match over: stop sideways movement and skip input.
        if (!health.CanAct)
        {
            Vector2 stopped = body2D.linearVelocity;
            stopped.x = 0f;
            body2D.linearVelocity = stopped;
            return;
        }

        //physics carries the fighter until hitstun ends
        if (health.InHitstun) return;

        Vector2 linearVelocity = body2D.linearVelocity;

        linearVelocity.x = Mathf.Clamp(networkInput.MoveX, -1f, 1f) * moveSpeed;

        if (jumpPressed && linearVelocity.y <= 0.1f && IsGrounded())
        {
            linearVelocity.y = jumpForce;

            if (HasStateAuthority) JumpCount++;
        }

        body2D.linearVelocity = linearVelocity;
    }

    public bool IsGrounded()
    {
        //assumes no rotation and universale scale of 1
        Vector2 centre = body2D.position + hitbox.offset;
        Vector2 size = hitbox.size;

        Vector2 origin = centre + Vector2.down * (size.y * 0.5f - 0.08f);
        Vector2 boxSize = new (size.x * 0.8f, 0.08f);

        RaycastHit2D hit = Runner.GetPhysicsScene2D().BoxCast(
            origin, boxSize, 0, Vector2.down, 0.1f, groundMask
        );

        return hit.collider != null && hit.normal.y >= 0.65f;
    }
}