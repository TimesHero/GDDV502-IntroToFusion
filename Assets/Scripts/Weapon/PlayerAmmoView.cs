using Fusion;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(PlayerWeapon))]
public class PlayerAmmoView : NetworkBehaviour
{
    [SerializeField] private string ammoTextName = "Ammo Text";

    private PlayerWeapon weapon;
    private TMP_Text ammoText;

    private void Awake()
    {
        weapon = GetComponent<PlayerWeapon>();
    }

    public override void Spawned()
    {
        //Only player's controlled avatar displays ammo
        if(!HasInputAuthority) return;

        GameObject textObject =GameObject.Find(ammoTextName);
        if (textObject != null)
            ammoText = textObject.GetComponent<TMP_Text>();
    }

    public override void Render()
    {
        if (ammoText == null) return;

        if (weapon.IsReloading)
        {
            float remaining = weapon.ReloadTimer.RemainingTime(Runner) ?? 0f;
            ammoText.text = $"RELOADING {remaining:0.0}s({weapon.Ammo}/{weapon.MagazineSize})";
        }
        else
        {
            ammoText.text = $"Ammo: {weapon.Ammo}/{weapon.MagazineSize}";
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (ammoText != null)
            ammoText.text = "";
    }
    
}
