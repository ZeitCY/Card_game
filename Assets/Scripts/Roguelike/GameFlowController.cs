using UnityEngine;
using UnityEngine.SceneManagement;

//跨场景的流程控制器：负责"对话 ⇄ 战斗"的场景切换与信息携带。
//
//它在 Awake 里把自己标记成 DontDestroyOnLoad，所以切换场景时不会被销毁。
//
//流程：
//   对话读到 % 行
//     → DialoguePlayer 组好 BattleRequest（敌人列表）
//     → StartBattle(...) 记录"打完回到哪句、结算什么效果"，然后加载 BattleScene
//   战斗胜利
//     → TurnController 写回主角血量，加载回 DialogueScene
//   回到对话
//     → DialoguePlayer 发现 battlePending 还在，结算效果并跳到 battleReturnId
public class GameFlowController : MonoBehaviour
{
    public static GameFlowController instance;

    public BattleRequest request;

    [Header("战斗与对话的衔接（运行时数据，不用手填）")]
    [Tooltip("是否处在一场由对话触发的战斗中")]
    public bool battlePending;

    [Tooltip("战斗胜利后回到的对话 ID")]
    public string battleReturnId;

    [Tooltip("战斗胜利后要结算的效果原文")]
    public string battleEffectRaw;

    [Tooltip("战斗胜利后效果的目标人物 ID")]
    public string battleEffectTarget;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    //取实例；场景里没有就临时建一个（这样直接在编辑器里单独运行某个场景也不会炸）
    public static GameFlowController EnsureInstance()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject go = new GameObject("[GameFlowController]");
        return go.AddComponent<GameFlowController>();
    }

    //进入战斗：记录回来以后要做的事，然后切场景
    public void StartBattle(BattleRequest _request, string returnId, string effectRaw, string effectTarget)
    {
        request = _request;
        battlePending = true;
        battleReturnId = returnId;
        battleEffectRaw = effectRaw;
        battleEffectTarget = effectTarget;

        SceneManager.LoadScene("BattleScene");
    }

    //战斗结束回到对话（由战斗场景调用）
    public void BackToDialogue()
    {
        SceneManager.LoadScene("DialogueScene");
    }

    //对话场景读走这些信息后清空，避免下次进对话又结算一遍
    public void ClearPendingBattle()
    {
        battlePending = false;
        request = null;
        battleReturnId = null;
        battleEffectRaw = null;
        battleEffectTarget = null;
    }

    //旧的接口保留，避免影响其它调用方
    public void EnterBattle(BattleRequest _request)
    {
        request = _request;
        SceneManager.LoadScene("BattleScene");
    }

    public void ReturnToDialogue(BattleResult result)
    {
        SceneManager.LoadScene("DialogueScene");
    }

    public BattleRequest GetRequest()
    {
        return request;
    }
}
