using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArcaneTowers
{
    public static class DeckStore
    {
        public const int DeckSize = 8;
        private const string SaveKey = "ArcaneTowers.PlayerDeck";

        public static readonly string[] AllCardIds =
        {
            "recruit", "warrior", "archer", "golem", "drone", "barracks", "cannon",
            "recruit_squad", "archer_squad", "drone_squad",
            "spark", "fireball", "shockwave", "meteor", "healing"
        };

        public static readonly string[] DefaultDeckIds =
        {
            "recruit", "warrior", "archer", "golem", "drone", "barracks", "fireball", "healing"
        };

        public static UnitData[] LoadPlayerDeck() => LoadDeck(ReadSavedIds());
        public static UnitData[] LoadEnemyDeck(bool randomize = false) => LoadDeck(randomize ? RandomDeckIds() : DefaultDeckIds);

        public static string[] RandomDeckIds()
        {
            List<string> pool = new List<string>(AllCardIds);
            string[] result = new string[DeckSize];
            for (int i = 0; i < DeckSize; i++)
            {
                int index = Random.Range(0, pool.Count);
                result[i] = pool[index];
                pool.RemoveAt(index);
            }
            return result;
        }

        public static void SaveDeck(IEnumerable<string> ids)
        {
            string[] values = ids.ToArray();
            if (!IsValid(values)) throw new System.ArgumentException("Deck must contain 8 unique known cards.");
            PlayerPrefs.SetString(SaveKey, string.Join(",", values));
            PlayerPrefs.Save();
        }

        public static bool IsValid(IEnumerable<string> ids)
        {
            string[] values = ids.ToArray();
            return values.Length == DeckSize && values.Distinct().Count() == DeckSize && values.All(id => AllCardIds.Contains(id));
        }

        private static string[] ReadSavedIds()
        {
            string saved = PlayerPrefs.GetString(SaveKey, "");
            string[] ids = saved.Split(',');
            return IsValid(ids) ? ids : DefaultDeckIds;
        }

        private static UnitData[] LoadDeck(IEnumerable<string> ids)
        {
            return ids.Select(id => Resources.Load<UnitData>("Cards/" + id)).ToArray();
        }
    }
}
