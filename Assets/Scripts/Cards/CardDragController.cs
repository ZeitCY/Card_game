using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Windows;
using static UnityEngine.GraphicsBuffer;

public class CardDragController : MonoBehaviour
{

    [Header("拖拽设置")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float bounceDistance;
    [SerializeField] private float bounceFrequency;
    public float dragThreshold = 10f;        // 开始拖拽的像素阈值

    [Header("手牌布局参数")]
    [SerializeField] private float cardWidth = 180f;           // 卡牌宽度
    [SerializeField] private float overlapAmount = 30f;        // 重叠量（越小越密集）
    [SerializeField] private float verticalOffset = 20f;       // 垂直偏移（形成弧度）
    [SerializeField] private float maxRotation = 15f;          // 最大旋转角度
    [SerializeField] private float edgeScale = 0.9f;           // 边缘缩放
    [SerializeField] private float hoverRaise = 60f;           // 悬停时上抬高度
    [SerializeField] private float spacingMultiplier = 1.0f;   // 间距倍数

    [Header("动画参数")]
    [SerializeField] private float animationDuration = 0.25f;
    [SerializeField] private Ease animationEase = Ease.OutQuad;

    private List<GameObject> handCards = new List<GameObject>();
    private GameObject hoveredCard; // 悬停的卡牌（用于展开效果）
    private int hoveredIndex = -1;
    private float currentSpacing;

    [Header("视觉反馈")]
    public GameObject dragGhostPrefab;       // 拖拽时的卡牌副本
    public float scaleOnDrag = 1.2f;         // 拖拽时放大比例
    public Color validTargetColor = Color.green;   // 有效目标高亮颜色
    public Color invalidTargetColor = Color.red;   // 无效目标高亮颜色

    [Header("UI引用")]
    public Canvas mainCanvas;                // 主Canvas
    public GraphicRaycaster graphicRaycaster; // UI射线检测器

    // 状态
    private bool isDragging = false;
    private CardData currentCard;
    private GameObject currentCardUI;
    private GameObject dragGhostInstance;
    private Enemy currentHoveredEnemy;
    private int originalSortingOrder;
    private Tweener followTweener;


    //判断是否在拖拽
    public bool IsDragging => isDragging;


    private void Start()
    {
        currentSpacing = cardWidth - overlapAmount;
    }

    void Update()
    {
        if (!isDragging) return;

        // 更新拖拽卡牌位置
        if (dragGhostInstance != null)
        {
          
            Vector2 localMousePos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mainCanvas.GetComponent<RectTransform>(),
                UnityEngine.Input.mousePosition,
                mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera,
                out localMousePos
            );


            dragGhostInstance.GetComponent<RectTransform>().anchoredPosition = localMousePos;
           
        }

        // 检测鼠标下方的UI敌人
        DetectHoveredEnemyUI();

        // 检测鼠标释放
        if (UnityEngine.Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            EndDrag();
        }
    }

    //注册卡牌对象
    public void RegisterCard(GameObject card)
    {
        if (!handCards.Contains(card))
        {
            handCards.Add(card);
            RefreshHandLayout();
        }
    }

    public void UnregisterCard(GameObject card)
    {
        if (handCards.Contains(card))
        {
            handCards.Remove(card);
            DOTween.Kill(card);
            RefreshHandLayout();
        }
    }


    //更新手牌扇形布局
    public void UpdateHandLayout()
    {
        // 清理无效引用
        handCards.RemoveAll(c => c == null);

        List<GameObject> visibleCards = new List<GameObject>();

        foreach (var card in handCards)
        {
            if (card != null && card.activeSelf)
            {
                visibleCards.Add(card);
            }
        }

        int cardCount = visibleCards.Count;
        if (cardCount == 0) return;

        // 根据当前 X 位置排序，保证布局连续性
        visibleCards.Sort((a, b) =>
        {
            float aX = a.GetComponent<RectTransform>()?.anchoredPosition.x ?? 0;
            float bX = b.GetComponent<RectTransform>()?.anchoredPosition.x ?? 0;
            return aX.CompareTo(bX);
        });

        // 单张牌处理
        if (cardCount == 1)
        {
            GameObject card = visibleCards[0];
            if (card == null) return;

            RectTransform rect = card.GetComponent<RectTransform>();
            if (rect == null) return;

            DOTween.Kill(card);

            rect.DOAnchorPos(Vector3.zero, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);
            rect.DOLocalRotate(Vector3.zero, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);
            rect.DOScale(Vector3.one, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);
            rect.SetSiblingIndex(0);
            return;
        }

        // 计算总宽度和起始位置
        float totalWidth = (cardCount - 1) * currentSpacing * spacingMultiplier;
        float startX = -totalWidth / 2;

        // 获取悬停卡牌索引（在可见列表中）
        hoveredIndex = -1;
        if (hoveredCard != null && visibleCards.Contains(hoveredCard))
        {
            hoveredIndex = visibleCards.IndexOf(hoveredCard);
        }

        for (int i = 0; i < cardCount; i++)
        {
            GameObject card = visibleCards[i];
            if (card == null) continue;

            RectTransform rect = card.GetComponent<RectTransform>();
            if (rect == null) continue;

            float t = (float)i / (cardCount - 1);
            t = Mathf.Clamp01(t);

            // 计算位置
            float xPos = startX + i * currentSpacing * spacingMultiplier;

            // 悬停效果
            float yOffset = 0f;
            float xOffset = 0f;
            float rotation = 0f;

            if (hoveredIndex >= 0)
            {
                float distance = Mathf.Abs(i - hoveredIndex);

                if (i == hoveredIndex)
                {
                    yOffset = hoverRaise;
                }
                else if (distance <= 2)
                {
                    float pushAmount = Mathf.Lerp(15f, 0f, distance / 2f);
                    int direction = i < hoveredIndex ? -1 : 1;
                    xOffset = direction * pushAmount;
                    yOffset = Mathf.Lerp(hoverRaise * 0.3f, 0f, distance / 2f);
                }
            }

            // 去掉负号，让弧度为向下凸（∩形状）
            float arcOffset = Mathf.Sin(t * Mathf.PI) * verticalOffset;
            if (float.IsNaN(arcOffset) || float.IsInfinity(arcOffset))
            {
                arcOffset = 0f;
            }

            // 旋转效果
            rotation = Mathf.Lerp(maxRotation, -maxRotation, t);
            if (float.IsNaN(rotation) || float.IsInfinity(rotation))
            {
                rotation = 0f;
            }

            if (i == hoveredIndex)
            {
                rotation *= 0.3f;
            }

            // 缩放效果
            float baseScale = Mathf.Lerp(edgeScale, 1f, 1 - Mathf.Abs(t - 0.5f) * 2);
            if (float.IsNaN(baseScale) || float.IsInfinity(baseScale))
            {
                baseScale = 1f;
            }

            if (i == hoveredIndex)
            {
                baseScale = 1.15f;
            }

            // 应用动画
            Vector3 targetPos = new Vector3(xPos + xOffset, arcOffset + yOffset, 0);

            if (float.IsNaN(targetPos.x) || float.IsInfinity(targetPos.x) ||
                float.IsNaN(targetPos.y) || float.IsInfinity(targetPos.y))
            {
                targetPos = Vector3.zero;
            }

            DOTween.Kill(card);

            rect.DOAnchorPos(targetPos, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);

            Vector3 targetRot = new Vector3(0, 0, rotation);
            if (float.IsNaN(targetRot.z) || float.IsInfinity(targetRot.z))
            {
                targetRot = Vector3.zero;
            }

            rect.DOLocalRotate(targetRot, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);

            rect.DOScale(Vector3.one * baseScale, animationDuration)
                .SetEase(animationEase)
                .SetAutoKill(true)
                .SetLink(rect.gameObject);

            // 层级
            if (i == hoveredIndex)
            {
                rect.SetSiblingIndex(visibleCards.Count);
            }
            else
            {
                rect.SetSiblingIndex(i);
            }
        }
    }


    //悬停卡牌，当卡牌对象检测到指针悬浮时调用
    public void OnCardHoverEnter(GameObject card)
    {
        hoveredCard = card;
        UpdateHandLayout();
    }

    public void OnCardHoverExit(GameObject card)
    {
        if (hoveredCard == card)
        {
            hoveredCard = null;
            UpdateHandLayout();
        }
    }

    //刷新手牌布局
    public void RefreshHandLayout()
    {
        UpdateHandLayout();
    }

    //开始拖拽卡牌
    public void StartDrag(CardData card, GameObject cardUI, PointerEventData eventData)
    {
        if (card == null || cardUI == null) return;

        currentCard = card;
        currentCardUI = cardUI;
        isDragging = true;

        // 创建拖拽幽灵
        GenerateDragGhost();

        // 隐藏原始卡牌
        cardUI.SetActive(false);

        //更新扇形布局
        RefreshHandLayout();

    }

    //创建拖拽幽灵
    void GenerateDragGhost()
    {
        if (dragGhostPrefab != null)
        {
            //实体化幽灵
            dragGhostInstance = Instantiate(dragGhostPrefab, mainCanvas.transform);
            RectTransform ghostRect = dragGhostInstance.GetComponent<RectTransform>();
            // 复制卡牌数据
            CardDisplay display = dragGhostInstance.GetComponent<CardDisplay>();
            if (display != null && currentCard != null)
            {
                display.Initialize(currentCard,this, true);
            }

            Vector2 localMousePos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mainCanvas.GetComponent<RectTransform>(),
                UnityEngine.Input.mousePosition,
                mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera,
                out localMousePos
            );
            ghostRect.anchoredPosition = localMousePos;
            ghostRect.localScale = Vector3.one * scaleOnDrag;

            Canvas canvas = dragGhostInstance.GetComponent<Canvas>();
            if (canvas == null)
                canvas = dragGhostInstance.AddComponent<Canvas>();

            // 设置为最上层
            canvas.overrideSorting = true;
            originalSortingOrder = canvas.sortingOrder;
            canvas.sortingOrder = 999;
        }
    }

    //检测鼠标下方的UI敌人
    void DetectHoveredEnemyUI()
    {

        // 使用UI射线检测
        //创建一个用来检测的射线，把射线位置对齐到鼠标位置
        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = UnityEngine.Input.mousePosition;
        //创建一个空列表来收集所有检测到的对象
        List<RaycastResult> results = new List<RaycastResult>();

        // 使用指定的GraphicRaycaster检测指针下的敌人
        if (graphicRaycaster != null)
        {
            graphicRaycaster.Raycast(pointerData, results);
        }

        // 查找第一个敌人
        foreach (RaycastResult result in results)
        {
            Enemy enemy = result.gameObject.GetComponent<Enemy>();
            if (enemy != null && enemy.IsAlive)
            {
                currentHoveredEnemy = enemy;
                break;
            }
            else
            {
                currentHoveredEnemy = null;
            }
        }
    }

    //结束拖拽
    void EndDrag()
    {
        if (BattleManager.instance.playerEnergy < currentCard.manaCost || !BattleManager.instance.battleArea.PointerInside)
        {
            ReturnCardToHand();
        }
        else if (currentCard.targetSettings.targetType == TargetType.None)
        {
            BattleManager.instance.playerEnergy -= currentCard.manaCost;
            BattleManager.instance.ExecuteCard(currentCard);
            if (currentCardUI != null)
            {
                //从手牌列表移除（防止 UpdateHandLayout 再操作它）
                UnregisterCard(currentCardUI);

                // 销毁
                BattleManager.instance.RemoveCard(currentCardUI);
            }

            RefreshHandLayout();
        }
        else if (currentHoveredEnemy != null && currentHoveredEnemy.IsAlive)
        {
            //对该敌人执行卡牌效果
            BattleManager.instance.playerEnergy -= currentCard.manaCost;
            BattleManager.instance.ExecuteCardOnEnemy(currentHoveredEnemy, currentCard);
            // 销毁原卡牌UI
            if (currentCardUI != null)
            {
                //从手牌列表移除（防止 UpdateHandLayout 再操作它）
                UnregisterCard(currentCardUI);

                // 销毁
                BattleManager.instance.RemoveCard(currentCardUI);
            }

            // 刷新UI

            RefreshHandLayout();
        }
        else
        {
            // 取消：卡牌回到手牌
            ReturnCardToHand();
        }

        // 清理
        Cleanup();
    }

    //取消拖拽，卡牌回到手牌
    void ReturnCardToHand()
    {
        if (currentCardUI != null)
        {
            currentCardUI.SetActive(true);

            // 恢复原始缩放
            currentCardUI.transform.localScale = Vector3.one;



            // 恢复层级
            Canvas canvas = currentCardUI.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.sortingOrder = originalSortingOrder;
            }

            RefreshHandLayout();

            // 可以添加回到手牌的动画
        }
    }

    //清理拖拽状态
    void Cleanup()
    {
        isDragging = false;

        // 清除悬停状态
        if (currentHoveredEnemy != null)
        {
            currentHoveredEnemy = null;
        }

        if (followTweener != null)
        {
            if (followTweener != null && followTweener.IsActive())
            {
                followTweener.Kill();
            }
            followTweener = null;
        }

        // 销毁拖拽幽灵
        if (dragGhostInstance != null && dragGhostInstance != currentCardUI)
        {

            Destroy(dragGhostInstance);
            dragGhostInstance = null;
        }

        currentCard = null;
        currentCardUI = null;

        // 重置光标
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    //取消当前拖拽
    public void CancelDrag()
    {
        if (isDragging)
        {
            ReturnCardToHand();
            Cleanup();
        }
    }

    void OnApplicationQuit()
    {
        //应用退出时清理所有动画
        DOTween.KillAll();
        DOTween.Clear();
    }
}
