using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Emporium.Race
{
    /// <summary>
    /// M3 (Release 1.0.4): race results panel shown when the race finishes.
    /// Displays winner, times and payouts; provides Restart / Return to Menu buttons.
    /// </summary>
    public class RaceResultsPanel : MonoBehaviour
    {
        [Header("References")]
        public RaceManager raceManager;

        [Header("UI")]
        public GameObject panelRoot;
        public Text titleText;
        public Text resultsText;
        public Button restartBtn;
        public Button menuBtn;

        private bool _shown;

        private void Awake()
        {
            if (raceManager == null)
                raceManager = FindObjectOfType<RaceManager>();
            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (restartBtn != null)
                restartBtn.onClick.AddListener(OnRestart);
            if (menuBtn != null)
                menuBtn.onClick.AddListener(OnMenu);
        }

        private void OnEnable()
        {
            if (raceManager != null)
                raceManager.OnRaceFinished += OnRaceFinished;
        }

        private void OnDisable()
        {
            if (raceManager != null)
                raceManager.OnRaceFinished -= OnRaceFinished;
        }

        private void OnRaceFinished(IReadOnlyList<HorseRunner> finishOrder)
        {
            if (_shown) return;
            _shown = true;

            var winner = finishOrder.FirstOrDefault();
            var lines = finishOrder
                .Select((r, i) => $"{i + 1}. {r.name} — {r.Progress:P0} progress")
                .ToArray();

            if (titleText != null)
                titleText.text = winner != null ? $"Winner: {winner.name}" : "Race Finished";
            if (resultsText != null)
                resultsText.text = string.Join("\n", lines);

            if (panelRoot != null)
                panelRoot.SetActive(true);

            Debug.Log($"[RaceResultsPanel] Race finished. Winner: {winner?.name}");
        }

        private void OnRestart()
        {
            _shown = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
            raceManager?.ResetRace();
            Debug.Log("[RaceResultsPanel] Race restarted");
        }

        private void OnMenu()
        {
            SceneManager.LoadScene("MenuScene");
        }
    }
}
