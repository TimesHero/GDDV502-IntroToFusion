using Fusion;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerSounds : NetworkBehaviour
{
    [System.Serializable]
    private class CharacterSounds
    {
        public AudioClip shoot;
        public AudioClip reload;
        public AudioClip jump;
        public AudioClip hurt;
        public AudioClip knockedOut;
    }
    [SerializeField] private CharacterSounds[] slotSounds;
    private AudioSource source;
    private PlayerWeapon weapon;
    private PlayerHealth health;
    private CharacterSounds sounds;

    private int lastAmmo;
    private int lastPercent;
    private bool lastReloading;
    private bool lastKnockedOut;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        weapon = GetComponent<PlayerWeapon>();
        health = GetComponent<PlayerHealth>();
    }

    public override void Spawned()
    {
        int slot = Mathf.Abs(Object.InputAuthority.PlayerId - 1) % slotSounds.Length;
        sounds = slotSounds[slot];

        Remember(); //starts at current value so it doesn't make noise by joining
    }

    public override void Render()
    {
        if (weapon.Ammo < lastAmmo) Play(sounds.shoot);

        if (weapon.IsReloading && !lastReloading) Play(sounds.reload);

        if (health.Percent > lastPercent) Play(sounds.hurt);

        if (health.KnockedOut && !lastKnockedOut) Play(sounds.knockedOut);

        Remember();
    }

    private void Remember()
    {
        lastAmmo = weapon.Ammo;
        lastPercent = health.Percent;
        lastReloading = weapon.IsReloading;
        lastKnockedOut = health.KnockedOut;
    }

    private void Play(AudioClip clip)
    {
        //empty clip stays quiet instead of error
        if (clip != null) source.PlayOneShot(clip);
    }


}
