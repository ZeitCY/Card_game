using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;
using static UnityEditor.Timeline.TimelinePlaybackControls;
public class BattleContext
{
    public BattleManager battle;
    public Enemy enemy;
}
public enum TargetType
{
    None,           // 不需要目标（抽牌、回血等）
    SingleEnemy,    // 选择一个敌人
    AllEnemies,     // 所有敌人（不需要点选）
}

//目标选择数据（卡牌配置用）
[System.Serializable]
public class TargetSettings
{
    public TargetType targetType = TargetType.None;
}

[CreateAssetMenu(fileName = "New Card", menuName = "Card Game/New Card")]
public class CardData : ScriptableObject
{
    public string cardName;
    public int manaCost;
    public Sprite artwork;

    [Header("=== 伤害效果 ===")]
    public bool enableDamage = false;
    public int damageAmount;

    [Header("=== 防御效果 ===")]
    public bool enableDefend = false;
    public int blockAmount;

    [Header("=== 治疗效果 ===")]
    public bool enableHeal = false;
    public int healAmount;

    [Header("=== 抽牌效果 ===")]
    public bool enableDraw = false;
    public int drawCount;

    [Header("=== 能量/费用效果 ===")]
    public bool enableEnergy = false;
    public int energyGain;

    [Header("目标设置")]
    public TargetSettings targetSettings;  // 目标配置
    public void Execute(BattleContext context)
    {
        if (context == null || context.battle == null)
        {
            Debug.LogWarning("BattleContext is null!");
            return;
        }

        ExecuteAllEffects(context);
    }


    void ExecuteAllEffects(BattleContext context)
    {
        // 按顺序执行启用的效果
        if (enableDamage) ExecuteDamage(context);
        if (enableDefend) ExecuteDefend(context);
        if (enableHeal) ExecuteHeal(context);
        if (enableDraw) ExecuteDraw(context);
        if (enableEnergy) ExecuteAddEnergy(context);
    }

    // ========== 各效果的具体执行 ==========
    void ExecuteDamage(BattleContext context)
    {
        context.battle.DealDamageToEnemy(damageAmount, context.enemy);
    }

    void ExecuteDefend(BattleContext context)
    {
        context.battle.Block(blockAmount);
    }

    void ExecuteHeal(BattleContext context)
    {
        context.battle.HealPlayer(healAmount);
    }

    void ExecuteDraw(BattleContext context)
    {
        context.battle.DrawCard(drawCount);
    }
    void ExecuteAddEnergy(BattleContext context)
    {
        context.battle.AddEnergy(energyGain);
    }
}
