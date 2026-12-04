using System;

// 커맨드의 한 단계. 그 순간 눌려 있어야 하는 키 조합이며, None 은 모든 키를 뗀 상태(중립)다.
[Serializable]
public struct InputKey
{
    public InputState keyData;

    public InputKey(InputState keys)
    {
        keyData = keys;
    }
}
