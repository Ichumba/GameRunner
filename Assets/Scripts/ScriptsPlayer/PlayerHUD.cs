using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private PlayerFPS player;

    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private float fillSpeed = 2f;

    [SerializeField] private GameObject shieldRoot;
    [SerializeField] private Image shieldFill;
    [SerializeField] private TMP_Text shieldText;
    [SerializeField] private float shieldBarMax = 50f;

    [SerializeField] private GameObject speedRoot;

    [SerializeField] private Image speedFill;
    [SerializeField] private TMP_Text speedText;

    private MovePj move;
    private float shownHealth = -1f;

    private void Start()
    {
        if (player == null && PlayerFPS._me != null)
            player = PlayerFPS._me.GetComponent<PlayerFPS>();

        if (player != null)
            move = player.GetComponent<MovePj>();

        if (player == null)
            Debug.LogWarning($"{name}: player not found.", this);
    }

    private void Update()
    {
        if (player == null)
        {
            ShowEmpty();
            return;
        }

        UpdateHealth();
        UpdateShield();
        UpdateSpeedBoost();
    }

    private void UpdateHealth()
    {
        float max = Mathf.Max(player.MaxLifeValue, 1f);
        float life = Mathf.Clamp(player.LifeValue, 0f, max);
        float target = life / max;

        shownHealth = shownHealth < 0f
            ? target
            : Mathf.MoveTowards(shownHealth, target, fillSpeed * Time.unscaledDeltaTime);

        if (healthFill != null) healthFill.fillAmount = shownHealth;
        if (healthText != null) healthText.text = $"{Mathf.CeilToInt(life)} / {Mathf.CeilToInt(max)}";
    }

    private void UpdateShield()
    {
        float shield = player.ShieldValue;
        bool active = shield > 0f;

        SetActive(shieldRoot, active);
        if (!active) return;

        if (shieldFill != null) shieldFill.fillAmount = Mathf.Clamp01(shield / Mathf.Max(shieldBarMax, 1f));
        if (shieldText != null) shieldText.text = Mathf.CeilToInt(shield).ToString();
    }

    private void UpdateSpeedBoost()
    {
        bool active = move != null && move.HasSpeedBoost;

        SetActive(speedRoot, active);
        if (!active) return;

        if (speedFill != null) speedFill.fillAmount = move.SpeedBoostRatio;
        if (speedText != null) speedText.text = $"{move.SpeedBoostTimeLeft:F1}s";
    }

    private void ShowEmpty()
    {
        if (healthFill != null) healthFill.fillAmount = 0f;
        if (healthText != null) healthText.text = "0";
        SetActive(shieldRoot, false);
        SetActive(speedRoot, false);
    }

    private static void SetActive(GameObject go, bool value)
    {
        if (go != null && go.activeSelf != value)
            go.SetActive(value);
    }
}
