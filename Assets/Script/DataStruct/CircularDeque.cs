using System;

public class CircularDeque<T>
{
    private T[] array;
    private int front;
    private int rear;
    private int range = 128;

    public bool is_empty() { return front == rear; }
    bool is_full() { return front == (rear+1)%range;}

    private void Clear() { front = rear = 0; }
    public CircularDeque()
    {
        array = new T[range];
        front = rear =0;
    }


    public void AddData(T item)
    {
        if (is_full()) throw new InvalidOperationException("Deque is full");
 
        rear = (rear + 1) % range;
        array[rear] = item;

    }

    public T DeleteFront()
    {
        if (is_empty()) throw new InvalidOperationException("Deque is empty");
        

        front = (front + 1) % range;
        return array[front];
    }
    public T DeleteRear()
    {
        if (is_empty()) throw new InvalidOperationException("Deque is empty");

        int prev = rear;
        rear = (rear - 1 + range) % range;
        return array[prev];
    }

    public T TryGetRear() => is_empty() ? default(T) : array[rear];
    public T TryGetFront() => is_empty() ? default(T) : array[front];


    public System.Collections.Generic.List<T> ToList()
    {
        System.Collections.Generic.List<T> list = new System.Collections.Generic.List<T>();
        while (!is_empty())
        {
  
            list.Add(DeleteRear());
        }
        return list;
    }
}
