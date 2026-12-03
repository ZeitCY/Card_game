using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardDisplay : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    [Header("卡牌数据")]
    public CardData data;
    public TextMeshProUGUI nameText, costText, descText;
    public Image artwork;
    //拖拽时用的变量
    [Header("拖拽")]
    public CanvasGroup canvasGroup;

    public CardDragController dragManager;

    public void OnBeginDrag(PointerEventData eventData)
    {

        if (data == null) return;

        // 通知拖拽管理器开始拖拽
        if (dragManager != null)
        {
            dragManager.StartDrag( data, gameObject, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {

    }


    public void OnEndDrag(PointerEventData eventData)
    {

    }

    public void Initialize(CardData cardData, CardDragController manager, bool isGost)
    {
        data = cardData;
        dragManager = manager;

        // 更新UI
        if (artwork != null) artwork.sprite = data.artwork;
        if (nameText != null) nameText.text = data.cardName;
        if (costText != null) costText.text = data.manaCost.ToString();

        // 注册
        if (dragManager != null && !isGost)
        {
            dragManager.RegisterCard(gameObject);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (dragManager != null)
        {
            dragManager.OnCardHoverEnter(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (dragManager != null)
        {
            dragManager.OnCardHoverExit(gameObject);
        }
    }
}
