using System;

[Flags]
public enum InputState
{
    None = 0,
    Up = 1 << 0,//1
    Down = 1 << 1,//2
    Left = 1 << 2,//4
    Right = 1 << 3,//8
    weekAttack = 1 << 4,//16
    Jump = 1 << 5,//32
    Shield = 1 << 6,//64
    StrongAttack = 1 << 7,//128
    Ultimate = 1 << 8,//256
    Burst =1 <<9//512
}