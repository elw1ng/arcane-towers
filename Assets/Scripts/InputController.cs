using UnityEngine;
using UnityEngine.EventSystems;

namespace ArcaneTowers
{
    public sealed class InputController : MonoBehaviour
    {
        private GameManager game;
        private UIManager ui;

        public void Configure(GameManager manager, UIManager managerUI)
        {
            game = manager;
            ui = managerUI;
        }

        private void Update()
        {
            if (game == null || !game.MatchRunning) return;
            for (int i = 0; i < 4; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) ui.SelectCard(i);
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                ui.SelectCard(-1);
                ui.ShowTower(null);
            }
            if (!Input.GetMouseButtonDown(0)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 point = new Vector2(world.x, world.y);
            if (ui.SelectedCardIndex < 0)
            {
                ui.ShowTower(FindPlayerTower(point));
                return;
            }

            UnitData card = ui.SelectedCard;
            if (!game.IsPlacementLegal(Team.Player, card, point))
            {
                ui.Notify(card.IsSpell ? "Заклинання: оберіть точку на арені" : "Війська можна викликати лише на своїй половині");
                return;
            }
            Lane lane = point.x < 0f ? Lane.Left : Lane.Right;
            if (!game.TryPlayCard(Team.Player, ui.SelectedCardIndex, point, lane))
                ui.Notify("Недостатньо енергії");
            else ui.SelectCard(-1);
        }

        private Tower FindPlayerTower(Vector2 point)
        {
            Tower closest = null;
            float bestDistance = float.MaxValue;
            foreach (Health structure in game.Structures)
            {
                if (structure.Team != Team.Player || !structure.IsAlive) continue;
                float distance = Vector2.Distance(point, structure.transform.position);
                float clickRadius = structure.Maximum >= 3000f ? 1.2f : 0.85f;
                if (distance <= clickRadius && distance < bestDistance)
                {
                    closest = structure.GetComponent<Tower>();
                    bestDistance = distance;
                }
            }
            return closest;
        }
    }
}
