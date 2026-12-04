using System.Collections.Generic;

// 최근 입력의 기록. 눌린 키 조합이 바뀔 때마다 한 칸이 쌓인다.
public class CommandBuffer
{
    private const int KeepFrames = 120;

    public readonly struct Entry
    {
        public readonly InputState Keys;
        public readonly int Frame; // 이 조합이 시작된 프레임

        public Entry(InputState keys, int frame)
        {
            Keys = keys;
            Frame = frame;
        }
    }

    private readonly List<Entry> entries = new List<Entry>(64);

    public int Count => entries.Count;
    public Entry this[int index] => entries[index];

    public void Record(InputState keys, int frame)
    {
        if (entries.Count > 0)
        {
            Entry last = entries[entries.Count - 1];
            if (last.Keys == keys) return;

            // 같은 프레임에 키가 더 눌린 것은 동시 입력으로 합친다. 중립은 합치지 않는다.
            if (last.Frame == frame && last.Keys != InputState.None && (keys & last.Keys) == last.Keys)
            {
                entries[entries.Count - 1] = new Entry(keys, frame);
                return;
            }
        }

        entries.Add(new Entry(keys, frame));
        while (entries.Count > 1 && frame - entries[1].Frame > KeepFrames) entries.RemoveAt(0);
    }

    // 기술이 나간 뒤 같은 입력이 다시 쓰이지 않게 비운다. 누르고 있는 방향은 남긴다.
    public void Consume(InputState held, int frame)
    {
        entries.Clear();
        entries.Add(new Entry(held & InputStates.Directions, frame));
    }

    public void Clear()
    {
        entries.Clear();
    }
}
