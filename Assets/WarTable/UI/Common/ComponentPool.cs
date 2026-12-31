using System.Collections.Generic;
using UnityEngine;

namespace WarTable.UI
{
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly Stack<T> _free = new Stack<T>();
        private readonly T _prefab;
        private readonly Transform _parent;

        public ComponentPool(T prefab, Transform parent, int prewarm = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (var i = 0; i < prewarm; i++) Release(Object.Instantiate(prefab, parent));
        }

        public bool IsEmpty => _free.Count == 0;

        public T Get()
        {
            var item = _free.Count > 0 ? _free.Pop() : Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            _free.Push(item);
        }
    }
}
