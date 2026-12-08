using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public EnergySystem PlayerEnergy { get; private set; }
        public EnergySystem EnemyEnergy { get; private set; }
        public CardSystem PlayerCards { get; private set; }
        public CardSystem EnemyCards { get; private set; }
        public AIController AI { get; private set; }
        public UIManager UI { get; private set; }
        public List<Unit> Units { get; } = new List<Unit>();
        public List<Health> Structures { get; } = new List<Health>();
        public float TimeRemaining { get; private set; } = Rules.MatchDuration;
        public bool MatchRunning { get; private set; }
        public MatchResult Result { get; private set; }
        public bool IsFinalMinute => TimeRemaining <= Rules.FinalMinute;

        private UnitData[] deck;
        [Header("Opponent")]
        [Tooltip("Увімкнено: нова випадкова колода з 8 карт на кожен матч. Вимкнено: стандартна колода.")]
        [SerializeField] private bool randomEnemyDeck = true;
        [SerializeField] private SpriteRenderer leftPlacement;
        [SerializeField] private SpriteRenderer rightPlacement;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            AudioManager.Create();
            deck = DeckStore.LoadPlayerDeck();
            UnitData[] enemyDeck = DeckStore.LoadEnemyDeck(randomEnemyDeck);
            Debug.Log("Enemy deck: " + string.Join(", ", System.Linq.Enumerable.Select(enemyDeck, card => card.id)));

            PlayerEnergy = gameObject.AddComponent<EnergySystem>();
            EnemyEnergy = gameObject.AddComponent<EnergySystem>();
            PlayerEnergy.ResetEnergy();
            EnemyEnergy.ResetEnergy();
            PlayerCards = gameObject.AddComponent<CardSystem>();
            EnemyCards = gameObject.AddComponent<CardSystem>();
            PlayerCards.Configure(deck);
            EnemyCards.Configure(enemyDeck, true);

            InitializeStructures();
            AI = gameObject.AddComponent<AIController>();
            AI.Configure(this);
            UI = FindFirstObjectByType<UIManager>();
            if (UI == null)
            {
                Debug.LogError("Game UI Canvas is missing from the saved Battle scene.");
                return;
            }
            UI.Configure(this);
            gameObject.AddComponent<InputController>().Configure(this, UI);
            MatchRunning = true;
            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.IndexOf(arguments, "-autoplay") >= 0)
                gameObject.AddComponent<AutoPlayer>().Configure(this);
        }

        private void InitializeStructures()
        {
            ArenaStructure[] placements = FindObjectsByType<ArenaStructure>(FindObjectsSortMode.None);
            if (placements.Length == 0)
            {
                Debug.LogError("No ArenaStructure objects in the saved Battle scene.");
                return;
            }

            foreach (ArenaStructure placement in placements)
            {
                // Keep the editor-authored GameObject, Transform, SpriteRenderer and scale.
                Health structure = placement.GetComponent<Health>();
                if (structure == null) structure = placement.gameObject.AddComponent<Health>();
                structure.Configure(placement.Team, placement.IsFortress ? 4000f : 2200f, true, placement.Lane);

                Tower tower = placement.GetComponent<Tower>();
                if (tower == null) tower = placement.gameObject.AddComponent<Tower>();
                tower.Configure(structure, placement.IsFortress);

                StructureVisual visual = placement.GetComponent<StructureVisual>();
                if (visual == null) visual = placement.gameObject.AddComponent<StructureVisual>();
                visual.Configure(structure, placement.IsFortress);
                structure.Died += OnEntityDied;
                Structures.Add(structure);
            }
        }

        private void Update()
        {
            if (!MatchRunning) return;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            PlayerEnergy.Tick(Time.deltaTime, IsFinalMinute);
            EnemyEnergy.Tick(Time.deltaTime, IsFinalMinute);
            AI.Tick(Time.deltaTime);
            AudioManager.SetFinalMinute(IsFinalMinute);
            Units.RemoveAll(unit => unit == null);

            bool showZones = UI != null && UI.SelectedCard != null && !UI.SelectedCard.IsSpell;
            leftPlacement.enabled = rightPlacement.enabled = showZones;
            if (TimeRemaining <= 0f) EndByTime();
        }

        public bool TryPlayCard(Team team, int slot, Vector2 requestedPoint, Lane lane)
        {
            if (!MatchRunning) return false;
            CardSystem cards = team == Team.Player ? PlayerCards : EnemyCards;
            EnergySystem energy = team == Team.Player ? PlayerEnergy : EnemyEnergy;
            UnitData card = cards.CardAt(slot);
            if (card == null || !energy.CanAfford(card.cost)) return false;

            Vector2 point = requestedPoint;
            if (!IsPlacementLegal(team, card, point)) return false;
            // Preserve the clicked X coordinate: deployment is free between lanes and behind the fortress.
            if (!energy.TrySpend(card.cost)) return false;
            if (!cards.Consume(slot, card))
            {
                energy.TrySpend(-card.cost);
                return false;
            }

            if (card.IsSpell) SpellCaster.Cast(team, card, point);
            else SpawnCard(card, team, point, lane);
            Vfx.Ring(point, team == Team.Player ? new Color(0.2f, 0.85f, 1f) : new Color(1f, 0.25f, 0.45f), card.IsSpell ? 0.8f : 1.2f);
            AudioManager.Play(card.IsSpell ? "spell" : "summon", 0.55f);
            return true;
        }

        public bool IsPlacementLegal(Team team, UnitData card, Vector2 point)
        {
            if (Mathf.Abs(point.x) > 4.25f || Mathf.Abs(point.y) > 6.15f) return false;
            if (card.IsSpell) return true;
            return team == Team.Player ? point.y >= -6.35f && point.y <= -0.75f : point.y >= 0.75f && point.y <= 6.35f;
        }

        public bool TrySetTowerMode(Tower tower, TowerMode mode)
        {
            if (!MatchRunning || tower == null || tower.Health == null || !tower.Health.IsAlive || tower.Mode == mode || !tower.CanChangeMode) return false;
            EnergySystem energy = tower.Health.Team == Team.Player ? PlayerEnergy : EnemyEnergy;
            if (energy == null || !energy.TrySpend(Rules.TowerModeCost)) return false;
            tower.ApplyMode(mode);
            return true;
        }

        private void SpawnCard(UnitData card, Team team, Vector2 point, Lane lane)
        {
            if (!card.IsSquad)
            {
                SpawnUnit(card, team, point, lane);
                return;
            }

            UnitData memberData = Resources.Load<UnitData>("Cards/" + card.squadUnitId);
            if (memberData == null)
            {
                Debug.LogError("Missing squad member: " + card.squadUnitId);
                return;
            }
            int columns = Mathf.Min(3, card.spawnCount);
            for (int i = 0; i < card.spawnCount; i++)
            {
                int row = i / columns;
                int rowCount = Mathf.Min(columns, card.spawnCount - row * columns);
                int column = i % columns;
                float x = point.x + (column - (rowCount - 1) * 0.5f) * 0.55f;
                float y = point.y + row * (team == Team.Player ? -0.55f : 0.55f);
                x = Mathf.Clamp(x, -4.1f, 4.1f);
                y = team == Team.Player ? Mathf.Clamp(y, -6.25f, -0.85f) : Mathf.Clamp(y, 0.85f, 6.25f);
                SpawnUnit(memberData, team, new Vector2(x, y), lane);
            }
        }

        public Unit SpawnUnit(UnitData data, Team team, Vector2 point, Lane lane)
        {
            GameObject go = new GameObject(team + " " + data.displayName);
            go.transform.position = point;
            go.AddComponent<Health>();
            Unit unit = go.AddComponent<Unit>();
            unit.Configure(data, team, lane);
            unit.Health.Died += OnEntityDied;
            Units.Add(unit);
            Vfx.Burst(point, team == Team.Player ? Color.cyan : new Color(1f, 0.25f, 0.45f), 10, 1.2f);
            return unit;
        }

        public Health FindTarget(Unit seeker)
        {
            Health closest = null;
            float bestDistance = seeker.Data.detectionRange;
            foreach (Unit other in Units)
            {
                if (other == null || other.Team == seeker.Team || !other.Health.IsAlive || !CanTarget(seeker.Data.targets, other.Health)) continue;
                Consider(seeker.transform.position, other.Health, ref closest, ref bestDistance);
            }
            foreach (Health structure in Structures)
            {
                if (structure.Team == seeker.Team || !structure.IsAlive || !CanTarget(seeker.Data.targets, structure)) continue;
                Consider(seeker.transform.position, structure, ref closest, ref bestDistance);
            }
            return closest != null ? closest : GetObjective(seeker);
        }

        private static void Consider(Vector3 origin, Health candidate, ref Health closest, ref float bestDistance)
        {
            float distance = Vector2.Distance(origin, candidate.transform.position);
            if (distance > bestDistance) return;
            bestDistance = distance;
            closest = candidate;
        }

        public static bool CanTarget(TargetKind mask, Health target)
        {
            TargetKind kind = target.IsBuilding ? TargetKind.Buildings : target.Flying ? TargetKind.Air : TargetKind.Ground;
            return (mask & kind) != 0;
        }

        public Health GetObjective(Unit unit)
        {
            Team opponent = Rules.Opponent(unit.Team);
            Health laneTower = null;
            Health fortress = null;
            foreach (Health structure in Structures)
            {
                if (structure.Team != opponent) continue;
                if (structure.Maximum >= 4000f) fortress = structure;
                else if (structure.Lane == unit.Lane) laneTower = structure;
            }
            return laneTower != null && laneTower.IsAlive ? laneTower : fortress;
        }

        public void DealAreaDamage(Team sourceTeam, Vector2 point, float radius, float damage)
        {
            List<Health> targets = new List<Health>();
            foreach (Unit unit in Units)
                if (unit != null && unit.Team != sourceTeam && unit.Health.IsAlive && Vector2.Distance(unit.transform.position, point) <= radius)
                    targets.Add(unit.Health);
            foreach (Health structure in Structures)
                if (structure.Team != sourceTeam && structure.IsAlive && Vector2.Distance(structure.transform.position, point) <= radius)
                    targets.Add(structure);
            foreach (Health target in targets) target.TakeDamage(damage);
        }

        public float HealArea(Team sourceTeam, Vector2 point, float radius, float amount, Health excluded, bool includeStructures = true)
        {
            float restored = 0f;
            List<Health> targets = new List<Health>();
            foreach (Unit unit in Units)
                if (unit != null && unit.Data != null && !unit.Data.building && unit.Team == sourceTeam && unit.Health.IsAlive && Vector2.Distance(unit.transform.position, point) <= radius)
                    targets.Add(unit.Health);
            if (includeStructures)
                foreach (Health structure in Structures)
                    if (structure != excluded && structure.Team == sourceTeam && structure.IsAlive && Vector2.Distance(structure.transform.position, point) <= radius)
                        targets.Add(structure);
            foreach (Health target in targets)
            {
                float before = target.Current;
                target.Restore(amount);
                restored += target.Current - before;
            }
            return restored;
        }

        private void OnEntityDied(Health health)
        {
            // Deployed buildings are not victory objectives.
            Unit unit = health.GetComponent<Unit>();
            if (unit != null)
            {
                if (unit.TryGetComponent<UnitMovement>(out UnitMovement movement)) movement.enabled = false;
                if (unit.TryGetComponent<UnitCombat>(out UnitCombat combat)) combat.enabled = false;
                if (unit.TryGetComponent<Barracks>(out Barracks barracks)) barracks.enabled = false;
                if (unit.TryGetComponent<DecayingBuilding>(out DecayingBuilding decay)) decay.enabled = false;
                if (unit.TryGetComponent<UnitVisual>(out UnitVisual visual)) visual.Die();
                Vfx.Burst(health.transform.position, new Color(0.65f, 0.35f, 1f), 12, 1.5f);
                Destroy(unit.gameObject, 0.6f);
                return;
            }

            if (health.Maximum >= 4000f && MatchRunning)
            {
                Result = health.Team == Team.Enemy ? MatchResult.Victory : MatchResult.Defeat;
                FinishMatch();
            }
        }

        private void EndByTime()
        {
            int playerScore = DestroyedTowers(Team.Enemy);
            int enemyScore = DestroyedTowers(Team.Player);
            float playerHealth = RemainingStructureHealth(Team.Player);
            float enemyHealth = RemainingStructureHealth(Team.Enemy);
            Result = playerScore != enemyScore ? (playerScore > enemyScore ? MatchResult.Victory : MatchResult.Defeat) :
                Mathf.Abs(playerHealth - enemyHealth) > 0.01f ? (playerHealth > enemyHealth ? MatchResult.Victory : MatchResult.Defeat) : MatchResult.Draw;
            FinishMatch();
        }

        public int DestroyedTowers(Team owner)
        {
            int count = 0;
            foreach (Health structure in Structures)
                if (structure.Team == owner && structure.Maximum < 4000f && !structure.IsAlive) count++;
            return count;
        }

        public float RemainingStructureHealth(Team owner)
        {
            float sum = 0f;
            foreach (Health structure in Structures)
                if (structure.Team == owner) sum += structure.Current;
            return sum;
        }

        private void FinishMatch()
        {
            MatchRunning = false;
            leftPlacement.enabled = rightPlacement.enabled = false;
            AudioManager.Play(Result == MatchResult.Victory ? "victory" : Result == MatchResult.Defeat ? "defeat" : "draw", 0.85f);
            UI.ShowResult(Result);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
