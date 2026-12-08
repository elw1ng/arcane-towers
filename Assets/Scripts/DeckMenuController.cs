using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers
{
    // The Menu scene owns all UI objects; this class only stores selection and updates their state.
    public sealed class DeckMenuController : MonoBehaviour
    {
        [SerializeField] private Button[] cardButtons = new Button[15];
        [SerializeField] private Image[] cardBackgrounds = new Image[15];
        [SerializeField] private Text statusText;
        [SerializeField] private Button playButton;

        private readonly List<string> selected = new List<string>(DeckStore.DeckSize);

        private void Start()
        {
            Time.timeScale = 1f;
            selected.Clear();
            selected.AddRange(DeckStore.LoadPlayerDeck().Select(card => card.id));
            for (int i = 0; i < cardButtons.Length; i++)
            {
                int captured = i;
                cardButtons[i].onClick.AddListener(() => ToggleCard(captured));
            }
            Refresh();

            // Automated builds enter a match with the saved/default deck without clicking UI.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplay") >= 0) Play();
        }

        public void ToggleCard(int index)
        {
            if (index < 0 || index >= DeckStore.AllCardIds.Length) return;
            string id = DeckStore.AllCardIds[index];
            if (selected.Contains(id)) selected.Remove(id);
            else if (selected.Count < DeckStore.DeckSize) selected.Add(id);
            Refresh();
        }

        public void AutoFill()
        {
            selected.Clear();
            selected.AddRange(DeckStore.DefaultDeckIds);
            Refresh();
        }

        public void Play()
        {
            if (!DeckStore.IsValid(selected)) return;
            DeckStore.SaveDeck(selected);
            SceneManager.LoadScene("Battle");
        }

        private void Refresh()
        {
            for (int i = 0; i < cardBackgrounds.Length; i++)
            {
                string id = DeckStore.AllCardIds[i];
                bool isSelected = selected.Contains(id);
                cardBackgrounds[i].color = isSelected ? new Color(1f, 0.82f, 0.3f) : new Color(0.55f, 0.55f, 0.7f);
                UnitData card = Resources.Load<UnitData>("Cards/" + id);
                Text cost = cardBackgrounds[i].transform.Find("Cost")?.GetComponent<Text>();
                if (card != null && cost != null) cost.text = "◆ " + card.cost;
            }
            bool ready = DeckStore.IsValid(selected);
            statusText.text = ready ? $"Колода готова: {selected.Count} / {DeckStore.DeckSize}. Натисни «ДО БОЮ»." :
                $"Обрано: {selected.Count} / {DeckStore.DeckSize}. Клік по карті додає або прибирає її.";
            statusText.color = ready ? new Color(0.4f, 1f, 0.7f) : Color.white;
            playButton.interactable = ready;
        }
    }
}
