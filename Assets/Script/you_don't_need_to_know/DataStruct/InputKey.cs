using System;
[Serializable]
public struct InputKey
{
    public InputState keyData;
    public int timeData;
    public InputKey(InputState x, int y)
    {
        keyData = x;
        timeData = y;
    }
}