using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerFrameUI : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Image hpbar;
    [SerializeField] private Image staminabar;
    [SerializeField] private Sprite[] hearts;
    [SerializeField] private Image heartIcon;
    
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text staminaText;

    private Health health;

    void Start()
    {
        health = player.GetComponent<Health>();
        //nameText.text = player.stats.Character_Name;
    }
    void ChangeHeartImage(float amount)
    {
        if(amount > 0.5f)
        {
            heartIcon.sprite = hearts[0];
        }
        else if(amount > 0.25f)
        {
            heartIcon.sprite = hearts[1];
        }
        else if(amount > 0)
        {
            heartIcon.sprite = hearts[2];
        }
        else
        {
             heartIcon.sprite = hearts[3];
        }
    }

    void Update()
    {
        hpbar.fillAmount = health.Current / health.Max;
        staminabar.fillAmount = player.stats.currentStamina / player.stats.maxStamina;

        ChangeHeartImage(hpbar.fillAmount);

        hpText.text = $"{health.Current} / {health.Max}";
        //staminaText.text = $"{Mathf.CeilToInt(player.stats.currentStamina)} / {Mathf.CeilToInt(player.stats.maxStamina)}";
        //hpSlider.value = health.Current / health.Max;
        //staminaSlider.value = player.stats.currentStamina / player.stats.maxStamina;
    }
}