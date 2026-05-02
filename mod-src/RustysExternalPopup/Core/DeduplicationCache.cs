using System;
using System.Collections.Generic;

namespace RustysExternalPopup.Core
{
    public sealed class DeduplicationCache
    {
        private readonly int _capacity;
        private readonly Queue<string> _order = new Queue<string>();
        private readonly HashSet<string> _seen = new HashSet<string>();

        public DeduplicationCache(int capacity)
        {
            _capacity = Math.Max(1, capacity);
        }

        public bool ShouldAccept(PopupMessage message)
        {
            if (message == null || String.IsNullOrWhiteSpace(message.Id))
            {
                return true;
            }

            string id = message.Id.Trim();
            if (_seen.Contains(id))
            {
                return false;
            }

            _seen.Add(id);
            _order.Enqueue(id);

            while (_order.Count > _capacity)
            {
                _seen.Remove(_order.Dequeue());
            }

            return true;
        }
    }
}
