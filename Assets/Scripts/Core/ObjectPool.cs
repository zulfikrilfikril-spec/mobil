using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Pool melingkar: objek dibuat sekali lalu dipakai ulang.</summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly List<T> items = new List<T>();
        private int next;

        public ObjectPool(int size, System.Func<int, T> factory)
        {
            for (int i = 0; i < size; i++) items.Add(factory(i));
        }

        public T Next()
        {
            T item = items[next];
            next = (next + 1) % items.Count;
            return item;
        }

        public IReadOnlyList<T> Items { get { return items; } }
    }
}
