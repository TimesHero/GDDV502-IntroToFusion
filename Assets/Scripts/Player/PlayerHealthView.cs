using Fusion;

using TMPro;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerHealthView : NetworkBehaviour
{
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private SpriteRenderer weaponSprite;

    private PlayerHealth health;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    public override void Render()
    {
        bool dead = health.IsDead;
        
        if (healthText != null)
        {
            float remainingTime = health.RespawnTimer.RemainingTime(Runner) ?? 0f;

            healthText.text = dead ? 
                $"Respawning in {Mathf.CeilToInt(Mathf.Max(0, remainingTime))}" :
                $"{health.Health}/{PlayerHealth.MaxHealth}";

            SetAlpha(bodySprite, dead ? 0.3f : 1f);
            SetAlpha(weaponSprite, dead ? 0.3f : 1f);
        }
    }

    private static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        if (renderer == null) return;

        Color color = renderer.color;
        color.a = alpha;
        renderer.color = color;
    }


}
