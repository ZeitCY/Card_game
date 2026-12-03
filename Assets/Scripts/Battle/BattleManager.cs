using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using Unity.VisualScripting;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public static BattleManager instance;
    public CardDragController cardDragController;
    public BattleArea battleArea;

    [Header("玩家信息")]
    public int playerMaxHealth;
    public int playerHealth;
    public int playerBlock;
    public int playerMaxEnergy;
    public int playerEnergy;

    [Header("牌堆管理")]
    public List<CardData> deck = new List<CardData>();       // 卡组
    public List<CardData> hand = new List<CardData>();       // 手牌
    public List<CardData> discardPile = new List<CardData>();// 弃牌堆

    public GameObject cardPrefab;
    public Transform handTransform;   // 手牌区域UI父对象
    public ObjectPool<CardDisplay> cardPool;
    public event Action<int, int> OnHealthChanged; //玩家血条改变事件
    public event Action<int> OnBlockChanged; //玩家格挡值改变事件
    public event Action<int, int> OnEnergyChanged;//玩家能量改变事件

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(this);
    }

    private void Start()
    {
        cardPool = new ObjectPool<CardDisplay>(cardPrefab.GetComponent<CardDisplay>());
    }

    public void DrawCard(int count)
    {
        // 如果卡组没牌，洗牌（从弃牌堆移回卡组）

        CardData drawn;
        for (int i = 0; i < count; i++)
        {
            if (deck.Count == 0)
                ReshuffleFromDiscard();

            if (deck.Count == 0)//洗牌后发现弃牌堆没牌可以洗入牌堆
                break;

            drawn = deck[0];
            deck.RemoveAt(0);
            hand.Add(drawn);
            SpawnCardUI(drawn);
        }
    }

    public void DiscardAllHandCards()
    {
        if (hand == null || hand.Count == 0)
        {
            return;
        }
        //遍历所有手牌数据加入弃牌堆
        for (int i = 0; i < hand.Count; i++)
        {
            discardPile.Add(hand[i]);
        }

        // 遍历所有手牌对象并销毁
        for (int i = handTransform.childCount - 1; i >= 0; i--)
        {
            Transform child = handTransform.GetChild(i);
            cardPool.Release(child.gameObject.GetComponent<CardDisplay>());
        }

        // 清空手牌列表
        hand.Clear();

        // 刷新UI
        UpdateUI();
    }

    public void RemoveCard(GameObject card)
    {
        cardPool.Release(card.GetComponent<CardDisplay>());
    }
    
    public void RemoveBlock()
    {
        playerBlock = 0;
        OnBlockChanged?.Invoke(playerBlock);
    }

    void SpawnCardUI(CardData card)
    {
        CardDisplay cardScript = cardPool.Get(handTransform);
        cardScript.data = card;
        cardDragController.RegisterCard(cardScript.gameObject);
        cardScript.Initialize(card, cardDragController, false);
    }

    //执行无需目标的卡牌效果
    public void ExecuteCard(CardData currentCard)
    {
        if (currentCard == null) return;

        // 创建战斗上下文
        BattleContext context = new BattleContext
        {
            battle = this
        };

        if (currentCard != null)
        {
            currentCard.Execute(context);
        }
        // 从手牌移除卡牌
        hand.Remove(currentCard);
        discardPile.Add(currentCard);

        // 销毁原卡牌UI


        // 刷新UI
        UpdateUI();
        
    }

    public void ExecuteCardOnEnemy(Enemy target, CardData currentCard)
    {
        if (currentCard == null || target == null) return;

        // 创建战斗上下文
        BattleContext context = new BattleContext
        {
            battle = this,
            enemy = target,
        };

        // 执行效果
        if (currentCard != null)
        {
            currentCard.Execute(context);
        }

        // 从手牌移除卡牌
        hand.Remove(currentCard);
        discardPile.Add(currentCard);
        instance.UpdateUI();

    }

    [ContextMenu("洗牌")]
    public void ShuffleDeck()
    {
        if (deck == null || deck.Count <= 1)
        {
            return;
        }

        // 从最后一个元素开始，逐个向前随机交换
        for (int i = deck.Count - 1; i > 0; i--)
        {
            // 随机选择一个位置（0 到 i 之间）
            int randomIndex =UnityEngine.Random.Range(0, i + 1);

            // 交换当前位置和随机位置
            CardData temp = deck[i];
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }

    public void UpdateUI()
    {

        OnHealthChanged(playerMaxHealth, playerHealth);

        OnBlockChanged(playerBlock);

        OnEnergyChanged(playerMaxEnergy, playerEnergy);
    }

    void ReshuffleFromDiscard()
    {
        int discardPileCount = discardPile.Count;
        CardData drawn;
        for (int i = 0; i < discardPileCount; i++)
        {
            drawn = discardPile[0];
            discardPile.RemoveAt(0);
            deck.Add(drawn);
        }
        ShuffleDeck();
    }

    public void DealDamageToEnemy(int  damage, Enemy enemy)
    {
        enemy.TakeDamage(damage);
    }

    public void DealDamageToPlayer(int damage)
    {
        int remainingDamage = Mathf.Max(0, damage - playerBlock);
        playerBlock = Mathf.Max(0, playerBlock - damage);
        playerHealth -= remainingDamage;
        UpdateUI();
    }
    public void Block(int block)
    {
        playerBlock += block;
    }
    public void HealPlayer(int health)
    {
        playerHealth += health;
        if (playerHealth > playerMaxHealth)
        {
            playerHealth = playerMaxHealth;
        }
    }
    public void AddEnergy(int energy)
    {
        playerEnergy += energy;
        if (playerEnergy > playerMaxEnergy)
        {
            playerEnergy = playerMaxEnergy;
        }
    }
}
