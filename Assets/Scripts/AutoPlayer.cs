using System;
using System.IO;
using UnityEngine;

namespace ArcaneTowers
{
    // Enabled only by explicit command-line flags; normal players never see this component.
    public sealed class AutoPlayer : MonoBehaviour
    {
        private GameManager game;
        private float timer = 0.8f;
        private float elapsed;
        private bool captureMode;
        private bool smokeMode;
        private bool captured;
        private static bool restarted;
        private string outputDirectory;

        public void Configure(GameManager manager)
        {
            game = manager;
            string[] args = Environment.GetCommandLineArgs();
            captureMode = Array.IndexOf(args, "-capture") >= 0;
            smokeMode = Array.IndexOf(args, "-smoke") >= 0;
            outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../test-output"));
            Directory.CreateDirectory(outputDirectory);
            if (smokeMode) Time.timeScale = 6f;
        }

        private void Update()
        {
            if (game == null) return;
            elapsed += Time.deltaTime;
            if (!game.MatchRunning)
            {
                if (smokeMode && !restarted)
                {
                    restarted = true;
                    File.WriteAllText(Path.Combine(outputDirectory, "smoke-result.txt"), $"Completed: {game.Result}; player towers destroyed: {game.DestroyedTowers(Team.Enemy)}; enemy towers destroyed: {game.DestroyedTowers(Team.Player)}\r\n");
                    game.Restart();
                }
                return;
            }
            if (smokeMode && restarted && elapsed > 5f)
            {
                File.AppendAllText(Path.Combine(outputDirectory, "smoke-result.txt"), "Restart: OK; new match is running.\r\n");
                Application.Quit(0);
                return;
            }
            if (captureMode && elapsed > 4f && !captured)
            {
                captured = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(outputDirectory, "battle.png"));
            }
            if (captureMode && elapsed > 7f)
            {
                Application.Quit(0);
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = UnityEngine.Random.Range(0.65f, 1.15f);
            for (int attempt = 0; attempt < 4; attempt++)
            {
                int slot = UnityEngine.Random.Range(0, 4);
                UnitData card = game.PlayerCards.CardAt(slot);
                if (card == null || !game.PlayerEnergy.CanAfford(card.cost)) continue;
                Lane lane = UnityEngine.Random.value < 0.5f ? Lane.Left : Lane.Right;
                Vector2 point = card.building
                    ? new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), -4.3f)
                    : new Vector2(UnityEngine.Random.Range(-3.6f, 3.6f), UnityEngine.Random.Range(-6.0f, -0.9f));
                if (card.IsSpell)
                {
                    if (card.spell != SpellKind.Healing)
                    {
                        foreach (Health structure in game.Structures)
                            if (structure.Team == Team.Enemy && structure.IsAlive && structure.Maximum < 3000f && structure.Lane == lane)
                                point = structure.transform.position;
                    }
                    else point = new Vector2(Rules.LaneX(lane), -1.5f);
                }
                if (game.TryPlayCard(Team.Player, slot, point, lane)) break;
            }
        }
    }
}
