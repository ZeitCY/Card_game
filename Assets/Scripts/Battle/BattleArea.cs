using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BattleArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public bool PointerInside = false;
    public void OnPointerEnter(PointerEventData eventData)
    {
        PointerInside = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        PointerInside = false;
    }
}
