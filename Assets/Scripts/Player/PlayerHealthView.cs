using Fusion;

using TMPro;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerHealthView : NetworkBehaviour
{
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private SpriteRenderer weaponSprite;
    [SerializeField] private Color invulnerableColour = new Color(0.4f, 0.8f, 1f);
    [SerializeField] private float flashSpeed = 6f;

    private PlayerHealth health;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    public override void Render()
    {
        bool dead = health.IsDead;
        bool shielded = !dead && health.IsInvulnerable;
        
        if (healthText != null)
        {
            float remainingTime = health.RespawnTimer.RemainingTime(Runner) ?? 0f;

            healthText.text = dead ? 
                $"Respawning in {Mathf.CeilToInt(Mathf.Max(0, remainingTime))}" :
                $"{health.Percent}%"; //for % based system 
                //$"{health.Health}/{PlayerHealth.MaxHealth}"; //for basic healthbar system
                
            //white at 0% - turns more red as % increases
            healthText.color = Color.Lerp(Color.white, Color.red, health.Percent / 150f); //for % based system
            
        }

        Color tint = Color.white;
        if(shielded)
        {
            float pulse = Mathf.PingPong(Time.time * flashSpeed, 1f);
            tint = Color.Lerp(Color.white, invulnerableColour, pulse);
        }

        float alpha = dead ? 0.3f : 1f;
        SetColour(bodySprite, tint, alpha);
        SetColour(weaponSprite, tint, alpha);
    }

    private static void SetColour(SpriteRenderer renderer, Color tint, float alpha)
    {
        if (renderer == null) return;

        tint.a = alpha;
        renderer.color = tint;
    }


}
