using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
    [Header("基础属性")]
    [SerializeField] private int currentHealth;
    private EnemyData enemyData;
    private List<EnemyAction> currentActionList = new List<EnemyAction>();

    [Header("UI组件")]
    public Image enemyImage;
    [SerializeField] private Image healthImage;
    [SerializeField] private TextMeshProUGUI healthText;

    [Header("血条设置")]
    [SerializeField] private float smoothSpeed = 0.3f;     // 过渡速度

    [Header("意图设置")]
    [SerializeField] GameObject IntentionPrefab;
    [SerializeField] Transform IntentionParent;

    public bool IsAlive => currentHealth > 0;
    public bool IsHovered { get; private set; }
    public bool IsHighlighted { get; private set; }
    public EnemyManager enemyManager;
    

    // 事件
    public System.Action<Enemy> OnHoverEnter;
    public System.Action<Enemy> OnHoverExit;

    void Start()
    {

    }

    private void Update()
    {

    }

    //在销毁时执行
    void OnDestroy()
    {
        if (enemyManager != null)
        {
            enemyManager.UnregisterEnemy(this);
        }

        // 停掉血条 Tween，避免切换场景时 DOTween 访问已销毁的 Image
        if (healthImage != null)
        {
            healthImage.DOKill();
        }
    }

    public void Initialize(EnemyData _enemyData , EnemyManager _enemyManager)
    {
        enemyManager = _enemyManager;
        enemyData = _enemyData;
        enemyImage.sprite = enemyData.sprite;
        currentHealth = enemyData.health;

        currentHealth = enemyData.health;

        UpdateHealthUI();
        enemyManager.RegisterEnemy(this);
    }
    public void TakeDamage(int damage)
    {
        if (!IsAlive) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);
        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        enemyManager.UnregisterEnemy(this);
        // 播放死亡动画
        Destroy(gameObject, 0.5f);
    }

    void UpdateHealthUI()
    {
        float targetFill = (float)currentHealth / enemyData.health;
        healthImage.DOFillAmount(targetFill, smoothSpeed);
        if (healthText != null)
        {
            healthText.text = $"{currentHealth}/{enemyData.health}";
        }
    }
    public void RefreshEnemyIntention(ObjectPool<IntentionState> intentionPool)
    {
        currentActionList.Clear();
        for (int i = 0; i < enemyData.actionCount; i++)
        {
            EnemyAction enemyAction;
            
            currentActionList.Add(enemyAction = enemyData.actions[Random.Range(0, enemyData.actionCount)]);
            IntentionState intentionState = intentionPool.Get(IntentionParent);
            intentionState.Initialize(enemyAction.sprite, enemyAction.baseValue);
        }
    }
    
    public void ExecuteEnemyAction()
    {
        foreach(var action in currentActionList)
        {
            switch(action.actionType)
            {
                case ActionType.attack:
                    for (int i = 0; i < enemyData.actionCount; i++)
                        BattleManager.instance.DealDamageToPlayer(action.baseValue);
                    break;
                case ActionType.defense:
                    break;
                case ActionType.cure:
                    break;
            }
        }
    }
    
    public void ClearCurrEnemyActionList()
    {
    }

    // ========== 鼠标悬停检测 ==========
    //public void OnPointerEnter(PointerEventData eventData)
    //{
    //    // 只在拖拽卡牌时响应
    //    if (CardDragManager.Instance != null && CardDragManager.Instance.IsDragging)
    //    {
    //        OnHoverEnter(this);
    //    }
    //}
}
