using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;
using DG.Tweening;

public class PlayerStatus : MonoBehaviour
{
    [Header("组件引用")]
    [SerializeField] private Image healthImage;
    [SerializeField] private TextMeshProUGUI healthText;      //血条数值显示
    [SerializeField] private TextMeshProUGUI blockText;       //格挡值显示
    [SerializeField] private TextMeshProUGUI energyText;      //能量显示

    public BattleManager battleManager;

    void Start()
    {
        // 订阅事件
        if (battleManager != null)
        {
            battleManager.OnHealthChanged += UpdateHealthBar;
            battleManager.OnBlockChanged += UpdateBlock;
            battleManager.OnEnergyChanged += UpdateEnergy;

            // 初始化显示
            UpdateHealthBar(battleManager.playerMaxHealth, battleManager.playerHealth);
            UpdateBlock(battleManager.playerBlock);
            UpdateEnergy(battleManager.playerMaxEnergy, battleManager.playerEnergy);
        }
    }

    void Update()
    {

    }

    // 更新血条显示
    private void UpdateHealthBar(int maxHealth, int currentHealth)
    {
        float targetFill = (float)currentHealth / maxHealth;
        healthImage.DOFillAmount(targetFill, 0.3f);
        // 更新文字
        if (healthText != null)
        {
            healthText.text = $"{currentHealth}/{maxHealth}";
        }
    }
    private void UpdateBlock(int block)
    {
        // 更新文字
        if (blockText != null)
        {
            blockText.text = $"{block}";
        }
    }
    private void UpdateEnergy(int maxEnergy,int currEnergy)
    {
        if (energyText != null)
        {
            energyText.text = $"{currEnergy}/{maxEnergy}";
        }
    }

    //销毁时清理：退订 BattleManager 的事件，并停掉血条 Tween
    //（否则切换场景时 DOTween 会访问已经销毁的 Image，控制台刷警告）
    void OnDestroy()
    {
        if (battleManager != null)
        {
            battleManager.OnHealthChanged -= UpdateHealthBar;
            battleManager.OnBlockChanged -= UpdateBlock;
            battleManager.OnEnergyChanged -= UpdateEnergy;
        }

        if (healthImage != null)
        {
            healthImage.DOKill();
        }
    }
}
