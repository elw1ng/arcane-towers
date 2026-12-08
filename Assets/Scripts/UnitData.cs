using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(fileName = "NewCard", menuName = "Arcane Towers/Card Data")]
    public sealed class UnitData : ScriptableObject
    {
        [Header("Identity")]
        public string id;
        public string displayName;
        [TextArea(2, 4)] public string description;
        [Min(0)] public int cost = 3;
        public SpellKind spell = SpellKind.None;
        public bool IsSpell => spell != SpellKind.None;

        [Header("Combat")]
        public float maxHealth = 500f;
        public float damage = 100f;
        public float moveSpeed = 1.2f;
        public float attackRange = 0.8f;
        public float detectionRange = 3.2f;
        public float attackCooldown = 1f;
        public float projectileSpeed = 7f;
        public TargetKind targets = TargetKind.GroundAndAir | TargetKind.Buildings;
        public bool flying;

        [Header("Building")]
        [Tooltip("Нерухома споруда, яка не атакує й не переміщується.")]
        public bool building;
        [Tooltip("Скільки HP будівля втрачає щосекунди. HP є її таймером існування.")]
        [Min(0f)] public float healthDecayPerSecond;
        [Tooltip("Юніт, якого створює будівля. Для казарм можна вибрати будь-який UnitData.")]
        public UnitData spawnUnit;
        [Tooltip("Інтервал створення підкріплення в секундах.")]
        [Min(0.1f)] public float spawnInterval = 6f;

        [Header("Squad")]
        [Tooltip("ID юніта, якого створює карта загону.")]
        public string squadUnitId;
        [Min(1)] public int spawnCount = 1;
        public bool IsSquad => !IsSpell && !building && !string.IsNullOrEmpty(squadUnitId) && spawnCount > 1;

        [Header("Spell")]
        public float effectRadius = 2f;
        public float spellPower = 450f;
    }
}
