using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    // Lives on the saved Game UI Canvas. The scene owns layout; this class owns live values.
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image[] cardBackgrounds = new Image[4];
        [SerializeField] private Image[] cardPortraits = new Image[4];
        [SerializeField] private Text[] cardNames = new Text[4];
        [SerializeField] private Text[] cardCosts = new Text[4];
        [SerializeField] private Button[] cardButtons = new Button[4];
        [SerializeField] private Text timerText;
        [SerializeField] private Text energyText;
        [SerializeField] private Text enemyEnergyText;
        [SerializeField] private Text nextText;
        [SerializeField] private Text messageText;
        [SerializeField] private Text finalMinuteText;
        [SerializeField] private Image energyFill;
        [SerializeField] private Button soundButton;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultStats;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private GameObject towerModePanel;
        [SerializeField] private Text towerModeTitle;
        [SerializeField] private Text towerModeStatus;
        [SerializeField] private Button[] towerModeButtons = new Button[3];

        private GameManager game;
        private Tower selectedTower;
        private float messageTimer;

        public int SelectedCardIndex { get; private set; } = -1;
        public UnitData SelectedCard => game != null && SelectedCardIndex >= 0 ? game.PlayerCards.CardAt(SelectedCardIndex) : null;
        public Tower SelectedTower => selectedTower;

        public void Configure(GameManager manager)
        {
            game = manager;
            if (canvas == null || resultPanel == null)
                throw new InvalidOperationException("Game UI is not assigned. Create the editable UI in Battle.unity.");

            for (int i = 0; i < cardButtons.Length; i++)
            {
                int captured = i;
                cardButtons[i].onClick.AddListener(() => SelectCard(captured));
            }
            for (int i = 0; i < towerModeButtons.Length; i++)
            {
                int captured = i;
                if (towerModeButtons[i] != null) towerModeButtons[i].onClick.AddListener(() => SetTowerMode(captured));
            }
            soundButton.onClick.AddListener(ToggleSound);
            restartButton.onClick.AddListener(Restart);
            if (menuButton != null) menuButton.onClick.AddListener(MainMenu);
            resultPanel.SetActive(false);
            if (towerModePanel != null) towerModePanel.SetActive(false);
            messageText.text = "";
            SelectedCardIndex = -1;
        }

        public void SelectCard(int index)
        {
            if (game == null || !game.MatchRunning) return;
            SelectedCardIndex = index < 0 ? -1 : SelectedCardIndex == index ? -1 : index;
            if (SelectedCardIndex >= 0) ShowTower(null);
        }

        public void ShowTower(Tower tower)
        {
            selectedTower = tower;
            if (tower != null) SelectedCardIndex = -1;
            if (towerModePanel != null) towerModePanel.SetActive(tower != null);
        }

        public void SetTowerMode(int mode)
        {
            if (game == null || selectedTower == null || mode < 0 || mode >= 3) return;
            TowerMode requested = (TowerMode)mode;
            if (game.TrySetTowerMode(selectedTower, requested))
                Notify("Режим вежі змінено: " + ModeName(requested));
            else if (selectedTower.ModeChangeRemaining > 0f)
                Notify($"Перемикання через {Mathf.CeilToInt(selectedTower.ModeChangeRemaining)} с");
            else Notify("Потрібна 1 енергія або інший режим");
        }

        // Public methods can also be assigned to new buttons through Button → On Click in Inspector.
        public void ToggleSound() => AudioManager.ToggleMute();
        public void Restart() { if (game != null) game.Restart(); }
        public void MainMenu()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }

        public void Notify(string message)
        {
            messageText.text = message;
            messageTimer = 1.8f;
        }

        private void Update()
        {
            if (game == null || game.PlayerCards == null) return;
            int seconds = Mathf.CeilToInt(game.TimeRemaining);
            timerText.text = $"{seconds / 60}:{seconds % 60:00}";
            timerText.color = game.IsFinalMinute ? new Color(1f, 0.55f, 0.25f) : Color.white;
            finalMinuteText.text = game.IsFinalMinute && game.MatchRunning ? "ПОДВІЙНА ЕНЕРГІЯ" : "";
            energyText.text = $"{Mathf.FloorToInt(game.PlayerEnergy.Current)} / 10";
            enemyEnergyText.text = $"Енергія ШІ: {Mathf.FloorToInt(game.EnemyEnergy.Current)}";
            energyFill.fillAmount = game.PlayerEnergy.Current / Rules.MaxEnergy;
            nextText.text = game.PlayerCards.NextCard != null ? "Далі:\n" + game.PlayerCards.NextCard.displayName : "";

            for (int i = 0; i < 4; i++)
            {
                UnitData card = game.PlayerCards.CardAt(i);
                if (card == null) continue;
                cardNames[i].text = card.displayName;
                cardNames[i].fontSize = card.displayName.Length > 9 ? 16 : 20;
                cardCosts[i].text = "◆ " + card.cost;
                cardPortraits[i].sprite = RuntimeArt.Load("portrait_" + card.id);
                cardBackgrounds[i].color = SelectedCardIndex == i ? new Color(1f, 0.85f, 0.35f) : game.PlayerEnergy.CanAfford(card.cost) ? Color.white : new Color(0.45f, 0.45f, 0.55f);
                cardButtons[i].interactable = game.MatchRunning;
            }
            UpdateTowerPanel();
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                messageText.enabled = true;
            }
            else messageText.enabled = false;
        }

        private void UpdateTowerPanel()
        {
            if (selectedTower == null || selectedTower.Health == null || !selectedTower.Health.IsAlive)
            {
                if (selectedTower != null) ShowTower(null);
                return;
            }
            if (towerModeTitle == null || towerModeStatus == null) return;
            bool fortress = selectedTower.Health.Maximum >= 3000f;
            towerModeTitle.text = (fortress ? "ФОРТЕЦЯ" : "ВЕЖА") + ": " + ModeName(selectedTower.Mode);
            string effect = selectedTower.Mode == TowerMode.Healing ? $"Лікування юнітів: {selectedTower.BaseDamage * 0.75f:0}" :
                selectedTower.Mode == TowerMode.Shockwave ? $"Зона: {selectedTower.CurrentDamage:0} шкоди" : $"Постріл: {selectedTower.CurrentDamage:0} шкоди";
            towerModeStatus.text = $"Дальність: {selectedTower.CurrentRange:0.00}  •  {effect}\n" +
                (selectedTower.CanChangeMode ? "Перемикання готове • 1 енергія" : $"Новий режим через {Mathf.CeilToInt(selectedTower.ModeChangeRemaining)} с");
            for (int i = 0; i < towerModeButtons.Length; i++)
                if (towerModeButtons[i] != null)
                    towerModeButtons[i].interactable = game.MatchRunning && selectedTower.CanChangeMode && game.PlayerEnergy.CanAfford(Rules.TowerModeCost) && selectedTower.Mode != (TowerMode)i;
        }

        private static string ModeName(TowerMode mode) => mode == TowerMode.Shockwave ? "ХВИЛЯ" : mode == TowerMode.Healing ? "ЛІКУВАННЯ" : "СТАНДАРТ";

        public void ShowResult(MatchResult result)
        {
            ShowTower(null);
            if (resultPanel.activeSelf) return;
            resultPanel.SetActive(true);
            resultTitle.text = result == MatchResult.Victory ? "ПЕРЕМОГА" : result == MatchResult.Defeat ? "ПОРАЗКА" : "НІЧИЯ";
            resultTitle.color = result == MatchResult.Victory ? new Color(0.35f, 1f, 0.75f) : result == MatchResult.Defeat ? new Color(1f, 0.35f, 0.45f) : Color.white;
            resultStats.text = $"Знищено башт: {game.DestroyedTowers(Team.Enemy)}     •     Втрачено башт: {game.DestroyedTowers(Team.Player)}\n" +
                               $"HP ваших споруд: {Mathf.CeilToInt(game.RemainingStructureHealth(Team.Player))}     •     HP суперника: {Mathf.CeilToInt(game.RemainingStructureHealth(Team.Enemy))}";
        }
    }
}
