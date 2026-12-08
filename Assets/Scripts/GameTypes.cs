using System;
using UnityEngine;

namespace ArcaneTowers
{
    public enum Team { Player, Enemy }
    public enum Lane { Left, Right }
    public enum SpellKind { None, Fireball, Healing, Spark, Shockwave, Meteor }
    public enum MatchResult { Victory, Defeat, Draw }
    public enum TowerMode { Standard, Shockwave, Healing }

    [Flags]
    public enum TargetKind
    {
        None = 0,
        Ground = 1 << 0,
        Air = 1 << 1,
        Buildings = 1 << 2,
        GroundAndAir = Ground | Air,
        All = Ground | Air | Buildings
    }

    public static class Rules
    {
        public const float MatchDuration = 240f;
        public const float FinalMinute = 60f;
        public const float MaxEnergy = 10f;
        public const float StartingEnergy = 5f;
        public const float NormalEnergyInterval = 2f;
        public const float FinalEnergyInterval = 1f;
        public const float RiverHalfHeight = 0.48f;
        public const float BridgeHalfWidth = 0.78f;
        public const int TowerModeCost = 1;
        public const float TowerModeCooldown = 10f;

        public static Team Opponent(Team team) => team == Team.Player ? Team.Enemy : Team.Player;
        public static float LaneX(Lane lane) => lane == Lane.Left ? -2.35f : 2.35f;
        public static bool IsRiver(Vector2 point) => Mathf.Abs(point.y) < RiverHalfHeight;
        public static bool OnBridge(Vector2 point, Lane lane) => IsRiver(point) && Mathf.Abs(point.x - LaneX(lane)) <= BridgeHalfWidth;
    }
}
