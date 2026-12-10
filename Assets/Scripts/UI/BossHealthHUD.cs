using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossHealthHUD : MonoBehaviour
{
    [SerializeField] private WaveController waveController;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text bossName;
    [SerializeField] private RectTransform fill;

    private Health health;

    private void OnEnable()
    {
        if (waveController == null)
        {
            Hide();
            return;
        }

        waveController.ActiveBossChanged += HandleActiveBossChanged;
        HandleActiveBossChanged(waveController.ActiveBoss);
    }

    private void HandleActiveBossChanged(GolemBossController boss)
    {
        Hide();
        if (boss == null || boss.BossHealth == null || boss.BossHealth.IsDead)
        {
            return;
        }

        health = boss.BossHealth;
        bossName.SetText(boss.DisplayName.ToUpperInvariant());
        UpdateBar(health.CurrentHealth, health.MaxHealth);
        health.HealthChanged += UpdateBar;
        health.Died += Hide;
        panel.SetActive(true);
    }

    private void Hide()
    {
        if (health != null)
        {
            health.HealthChanged -= UpdateBar;
            health.Died -= Hide;
            health = null;
        }

        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (waveController != null)
        {
            waveController.ActiveBossChanged -= HandleActiveBossChanged;
        }

        Hide();
    }

    private void UpdateBar(float currentHealth, float maxHealth)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth)), 1f);
    }
}
