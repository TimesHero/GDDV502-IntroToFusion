using Fusion;
using UnityEngine;

public enum PlayerAction
{
    Jump = 0,
    Shoot = 1,
    Reload = 2
}

public struct PlayerNetworkInput : INetworkInput
{
    public float MoveX;
    public NetworkButtons Buttons;
    public Vector2 AimWorldPosition;
    public NetworkBool AimValid;

}
