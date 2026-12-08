using System;
using UnityEngine;

namespace ArcaneTowers
{
    public sealed class Health : MonoBehaviour
    {
        public Team Team { get; private set; }
        public float Maximum { get; private set; }
        public float Current { get; private set; }
        public bool IsBuilding { get; private set; }
        public bool Flying { get; set; }
        public Lane Lane { get; private set; }
        public bool IsAlive => Current > 0f;
        public float Normalized => Maximum <= 0f ? 0f : Mathf.Clamp01(Current / Maximum);
        public event Action<Health> Died;
        public event Action<Health> Changed;

        public void Configure(Team team, float maximum, bool building, Lane lane = Lane.Left)
        {
            Team = team;
            Maximum = maximum;
            Current = maximum;
            IsBuilding = building;
            Lane = lane;
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(this);
            if (Current <= 0f) Died?.Invoke(this);
        }

        public void Restore(float amount)
        {
            if (!IsAlive || amount <= 0f || Current >= Maximum) return;
            Current = Mathf.Min(Maximum, Current + amount);
            Changed?.Invoke(this);
        }
    }
}
