using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//战斗回合控制器。
//在原有回合逻辑上，增加了与对话系统的衔接：
//   1. 开局把"主角"当前的血量注入到 BattleManager（而不是用场景里手填的值）；
//   2. 每帧检查胜负：玩家没血 → 失败；敌人全灭 → 胜利；
//   3. 胜利后把剩余血量写回主角，并切回对话场景；
//      失败则显示战败界面，停留在战斗场景（不回对话、不结算奖励）。
public class TurnController : MonoBehaviour
{
    public enum TurnState { PlayerTurn, EnemyTurn, GameEnd }
    public TurnState currentTurn = TurnState.PlayerTurn;

    public Button endTurnButton;  // UI按钮
    public BattleManager battleManager;
    public EnemyManager enemyManager;
    private BattleRequest request;
    public List<EnemyData> TestEnemyList = new List<EnemyData>();

    [Header("与对话系统的衔接")]
    [Tooltip("谁是玩家。战斗开始读取它的血量，结束后把剩余血量写回。")]
    public string playerCharacterId = "主角";

    [Tooltip("战败时显示的界面（失败就停在这里，不回对话）")]
    public GameObject defeatPanel;

    [Tooltip("进出战斗时黑屏渐变的时长（秒），和对话场景那边保持一致最自然")]
    [SerializeField] private float fadeDuration = 0.35f;

    // 敌人是否已经生成完毕（避免开场的空列表被误判成"敌人全灭"）
    private bool battleStarted;

    // 是否已经分出胜负（保证只结算一次）
    private bool battleFinished;

    void Start()
    {
        GameFlowController flow = GameFlowController.instance;
        request = flow != null ? flow.GetRequest() : null;

        if (endTurnButton != null)
        {
            endTurnButton.onClick.AddListener(EndPlayerTurn);
        }

        SetBattleData(request);

        enemyManager.GenerateAllEnemies(request == null ? TestEnemyList : request.enemyDataList);

        // 从对话系统带过来的主角血量：注入战斗
        InjectPlayerHealth();

        // 用常驻卡组初始化这场战斗的牌堆
        LoadPlayerDeck();

        battleStarted = enemyManager.enemies.Count > 0;

        StartPlayerTurn();

        // 从黑幕淡入（进来时遮罩是黑的，这里把它拉开）
        ScreenFader.EnsureInstance().FadeIn(fadeDuration);
    }

    void Update()
    {
        if (!battleStarted || battleFinished || battleManager == null)
        {
            return;
        }

        // 玩家没血 → 失败
        if (battleManager.playerHealth <= 0)
        {
            GameOver(false);
            return;
        }

        // 敌人全灭 → 胜利
        if (!HasAliveEnemy())
        {
            GameOver(true);
        }
    }

    void SetBattleData(BattleRequest request)
    {

    }

    void StartPlayerTurn()
    {
        if (battleFinished)
        {
            return;
        }

        currentTurn = TurnState.PlayerTurn;
        battleManager.RemoveBlock();
        // 抽5张牌
        battleManager.DrawCard(5);
        //恢复能量
        battleManager.playerEnergy = battleManager.playerMaxEnergy;
        //显示敌人意图
        enemyManager.RefreshEnemiesIntention();
        battleManager.UpdateUI();
        endTurnButton.interactable = true;
    }

    void EndPlayerTurn()
    {
        if (currentTurn != TurnState.PlayerTurn)
            return;

        currentTurn = TurnState.EnemyTurn;
        //弃牌
        battleManager.DiscardAllHandCards();

        endTurnButton.interactable = false;
        StartCoroutine(EnemyTurnRoutine());
    }

    IEnumerator EnemyTurnRoutine()
    {
        enemyManager.ExecuteEnemiesAction();

        battleManager.UpdateUI();

        yield return new WaitForSeconds(1f);

        StartPlayerTurn();  // 新回合
    }

    //还有没有活着的敌人
    bool HasAliveEnemy()
    {
        if (enemyManager == null || enemyManager.enemies == null)
        {
            return false;
        }

        for (int i = 0; i < enemyManager.enemies.Count; i++)
        {
            Enemy enemy = enemyManager.enemies[i];

            if (enemy != null && enemy.IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    //分出胜负
    void GameOver(bool playerWin)
    {
        if (battleFinished)
        {
            return;
        }

        battleFinished = true;
        currentTurn = TurnState.GameEnd;

        if (endTurnButton != null)
        {
            endTurnButton.interactable = false;
        }

        // 不管输赢，都把战斗里的剩余血量写回主角
        WriteBackPlayerHealth();

        if (playerWin)
        {
            Debug.Log("[Battle] 战斗胜利，返回对话。");

            GameFlowController flow = GameFlowController.EnsureInstance();

            // 先变黑再切回对话；回到对话后 DialoguePlayer 会把黑幕淡出
            ScreenFader.EnsureInstance().FadeOutThen(delegate { flow.BackToDialogue(); }, fadeDuration);
        }
        else
        {
            Debug.Log("[Battle] 战斗失败，停留在战斗场景。");

            if (defeatPanel != null)
            {
                defeatPanel.SetActive(true);
            }
        }
    }

    //用常驻卡组初始化这场战斗的牌堆
    void LoadPlayerDeck()
    {
        PlayerCollection collection = PlayerCollection.Instance;

        if (collection == null || collection.DeckCount == 0)
        {
            Debug.LogWarning("[Battle] 没有常驻卡组，继续使用战斗场景里配的 deck。");
            return;
        }

        battleManager.deck.Clear();
        battleManager.deck.AddRange(collection.GetDeckCopy());
        battleManager.ShuffleDeck();

        Debug.Log("[Battle] 从常驻卡组载入 " + battleManager.deck.Count + " 张牌。");
    }

    //把"主角"当前血量注进战斗
    void InjectPlayerHealth()    {
        CharacterManager characters = CharacterManager.Instance;

        if (characters == null || string.IsNullOrEmpty(playerCharacterId))
        {
            return;
        }

        CharacterState player = characters.Get(playerCharacterId);

        if (player == null)
        {
            Debug.LogWarning("[Battle] 找不到玩家人物「" + playerCharacterId + "」，本场战斗使用场景里填的血量。");
            return;
        }

        battleManager.playerMaxHealth = player.MaxHealth;
        battleManager.playerHealth = player.CurrentHealth;
        battleManager.playerBlock = 0;
        battleManager.UpdateUI();

        Debug.Log("[Battle] 从人物「" + player.DisplayName + "」注入血量：" +
                  player.CurrentHealth + "/" + player.MaxHealth);
    }

    //把战斗结束时的血量写回"主角"
    void WriteBackPlayerHealth()
    {
        CharacterManager characters = CharacterManager.Instance;

        if (characters == null || string.IsNullOrEmpty(playerCharacterId) || battleManager == null)
        {
            return;
        }

        characters.SetHealth(playerCharacterId, Mathf.Max(0, battleManager.playerHealth));
    }
}
