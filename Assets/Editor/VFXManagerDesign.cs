using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using UnityEngine;

[CustomPropertyDrawer(typeof(StringVFXPair))]
public class StringGameObjectDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        // 1. 전체 행 컨테이너 생성
        var container = new VisualElement();
        container.style.flexDirection = FlexDirection.Row;
        container.style.paddingTop = 2;
        container.style.paddingBottom = 2;

        // 2. 키 필드 (String)
        var keyField = new PropertyField(property.FindPropertyRelative("key"));
        keyField.style.flexGrow = 1;      // 너비 비율 1
        keyField.style.flexBasis = 0;
        keyField.style.marginRight = 5;

        // 3. 값 필드 (GameObject)
        var valueField = new PropertyField(property.FindPropertyRelative("value"));
        valueField.style.flexGrow = 1;    // 너비 비율 1
        valueField.style.flexBasis = 0;

        // 4. 레이블 제거 (UI Toolkit의 PropertyField에서 내부 Label을 찾아 숨김)
        // 팁: GeometryChangedEvent 대신 생성 시점에 label 속성을 빈 문자열로 줄 수도 있습니다.
        keyField.RegisterCallback<GeometryChangedEvent>(evt =>
        {
            var label = keyField.Q<Label>();
            if (label != null) label.style.display = DisplayStyle.None;
        });

        valueField.RegisterCallback<GeometryChangedEvent>(evt =>
        {
            var label = valueField.Q<Label>();
            if (label != null) label.style.display = DisplayStyle.None;
        });

        // 5. 컨테이너에 추가
        container.Add(keyField);
        container.Add(valueField);

        return container;
    }
}