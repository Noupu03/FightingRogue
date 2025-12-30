using System;

[Flags]
public enum InputState
{
    None = 0,
    Up = 1 << 0,
    Down = 1 << 1,
    Left = 1 << 2,
    Right = 1 << 3,
    weekAttack = 1 << 4,
    Jump = 1 << 5,
    Shield = 1 << 6,
    StrongAttack = 1 << 7,
    Ultimate = 1 << 8
}