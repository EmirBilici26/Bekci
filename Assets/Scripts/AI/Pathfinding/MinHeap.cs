using System.Collections.Generic;

namespace Bekci.AI
{
    /// <summary>
    /// İkili yığın (binary min-heap) tabanlı öncelik kuyruğu. A* ve GOAP açık listesi için.
    /// Eşit öncelikte önce eklenen önce çıkar (sıra sayacı ile), böylece sonuçlar belirlenimci olur.
    /// Push O(log n), Pop O(log n).
    /// </summary>
    public class MinHeap<T>
    {
        struct Entry
        {
            public T item;
            public float priority;
            public long order;
        }

        readonly List<Entry> heap = new List<Entry>();
        long counter;

        public int Count => heap.Count;

        public void Clear()
        {
            heap.Clear();
            counter = 0;
        }

        public void Push(T item, float priority)
        {
            heap.Add(new Entry { item = item, priority = priority, order = counter++ });
            SiftUp(heap.Count - 1);
        }

        public T Pop() => Pop(out _);

        public T Pop(out float priority)
        {
            Entry top = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            if (heap.Count > 0) SiftDown(0);
            priority = top.priority;
            return top.item;
        }

        bool Less(int a, int b)
        {
            Entry x = heap[a], y = heap[b];
            if (x.priority != y.priority) return x.priority < y.priority;
            return x.order < y.order;
        }

        void Swap(int a, int b)
        {
            Entry t = heap[a];
            heap[a] = heap[b];
            heap[b] = t;
        }

        void SiftUp(int i)
        {
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!Less(i, parent)) break;
                Swap(i, parent);
                i = parent;
            }
        }

        void SiftDown(int i)
        {
            int n = heap.Count;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, smallest = i;
                if (l < n && Less(l, smallest)) smallest = l;
                if (r < n && Less(r, smallest)) smallest = r;
                if (smallest == i) break;
                Swap(i, smallest);
                i = smallest;
            }
        }
    }
}
