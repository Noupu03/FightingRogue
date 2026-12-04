using System;

// 한 순간에 눌려 있는 키 조합. 값은 기술 데이터에 저장되어 있으므로 바꾸지 않는다.
// 이름은 InputData.inputactions 의 액션 이름과 같아야 한다.
[Flags]
public enum InputState
{
    None = 0,
    Up = 1 << 0,            // 1
    Down = 1 << 1,          // 2
    Left = 1 << 2,          // 4
    Right = 1 << 3,         // 8
    weekAttack = 1 << 4,    // 16
    Jump = 1 << 5,          // 32
    Shield = 1 << 6,        // 64
    StrongAttack = 1 << 7,  // 128
    Ultimate = 1 << 8,      // 256
    Burst = 1 << 9          // 512
}

public static class InputStates
{
    public const InputState Directions = InputState.Up | InputState.Down | InputState.Left | InputState.Right;

    // 누르는 순간 기술 판정을 시작하는 버튼
    public const InputState Buttons =
        InputState.weekAttack | InputState.StrongAttack | InputState.Shield | InputState.Ultimate;

    // 좌우를 뒤집는다.
    public static InputState Mirror(InputState keys)
    {
        InputState result = keys & ~(InputState.Left | InputState.Right);
        if ((keys & InputState.Left) != 0) result |= InputState.Right;
        if ((keys & InputState.Right) != 0) result |= InputState.Left;
        return result;
    }

    public static int KeyCount(InputState keys)
    {
        int count = 0;
        for (int bits = (int)keys; bits != 0; bits &= bits - 1) count++;
        return count;
    }
}
