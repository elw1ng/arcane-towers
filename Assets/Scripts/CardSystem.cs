using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public sealed class CardSystem : MonoBehaviour
    {
        private readonly List<UnitData> queue = new List<UnitData>(6);
        private readonly UnitData[] hand = new UnitData[4];
        public IReadOnlyList<UnitData> Hand => hand;
        public UnitData NextCard => queue.Count > 0 ? queue[0] : null;

        public void Configure(UnitData[] deck, bool reverseOrder = false)
        {
            queue.Clear();
            if (reverseOrder)
            {
                for (int i = deck.Length - 1; i >= 0; i--) queue.Add(deck[i]);
            }
            else queue.AddRange(deck);

            for (int i = 0; i < hand.Length; i++) hand[i] = TakeNext();
        }

        public UnitData CardAt(int index) => index >= 0 && index < hand.Length ? hand[index] : null;

        public bool Consume(int index, UnitData expected)
        {
            if (index < 0 || index >= hand.Length || hand[index] == null || hand[index] != expected) return false;
            queue.Add(hand[index]);
            hand[index] = TakeNext();
            return true;
        }

        private UnitData TakeNext()
        {
            if (queue.Count == 0) return null;
            UnitData next = queue[0];
            queue.RemoveAt(0);
            return next;
        }
    }
}
