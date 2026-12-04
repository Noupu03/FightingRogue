using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 상점 상품 버튼이 선택됐음을 알린다. 인자는 키보드(방향 이동)로 선택했는지.
public class ShopOfferButton : MonoBehaviour, ISelectHandler
{
    public Action<bool> selected;

    public void OnSelect(BaseEventData eventData)
    {
        selected?.Invoke(eventData is AxisEventData);
    }
}
