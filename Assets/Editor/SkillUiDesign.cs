using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

// 기술의 커맨드 목록에서 한 단계가 한 줄로 보이게 한다.
[CustomPropertyDrawer(typeof(InputKey))]
public class InputKeyDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        return new PropertyField(property.FindPropertyRelative("keyData"), "");
    }
}
