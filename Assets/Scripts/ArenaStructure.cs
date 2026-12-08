using UnityEngine;

namespace ArcaneTowers
{
    // Saved on each tower in Battle.unity. Its Transform is the gameplay position.
    public sealed class ArenaStructure : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private Lane lane;
        [SerializeField] private bool fortress;

        public Team Team => team;
        public Lane Lane => lane;
        public bool IsFortress => fortress;

        public void Configure(Team owner, Lane structureLane, bool mainFortress)
        {
            team = owner;
            lane = structureLane;
            fortress = mainFortress;
        }
    }
}
