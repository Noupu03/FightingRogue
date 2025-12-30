using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using UnityEngine;

[CustomPropertyDrawer(typeof(InputKey))]
public class StatusEntryDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        // 1. 전체 행 컨테이너 생성
        var container = new VisualElement();

        // --- USS 스타일을 코드로 직접 설정 ---
        container.style.flexDirection = FlexDirection.Row; // 가로 배치
        container.style.paddingTop = 2;
        container.style.paddingBottom = 2;
        container.style.justifyContent = Justify.SpaceBetween;

        // 2. Enum 필드 생성 (왼쪽)
        var typeField = new PropertyField(property.FindPropertyRelative("keyData"));
        typeField.style.flexGrow = 1;      // 너비 비율 1
        typeField.style.flexBasis = 0;    // 정확한 비율 계산을 위해 기준점 0
        typeField.style.marginRight = 5;  // 두 필드 사이 간격

        // 3. Double 필드 생성 (오른쪽)
        var valueField = new PropertyField(property.FindPropertyRelative("timeData"));
        valueField.style.flexGrow = 1;      // 너비 비율 1 (똑같이 배분)
        valueField.style.flexBasis = 0;

        // 4. 필드 내부의 라벨(Type, Value 글자) 숨기기
        // UI Toolkit의 기본 필드는 라벨을 포함하므로, 가로 배치를 위해 라벨을 제거합니다.
        typeField.RegisterCallback<GeometryChangedEvent>(evt =>
        {
            var label = typeField.Q<Label>();
            if (label != null) label.style.display = DisplayStyle.None;
        });

        valueField.RegisterCallback<GeometryChangedEvent>(evt =>
        {
            var label = valueField.Q<Label>();
            if (label != null) label.style.display = DisplayStyle.None;
        });

        // 5. 컨테이너에 추가
        container.Add(typeField);
        container.Add(valueField);

        return container;
    }
}