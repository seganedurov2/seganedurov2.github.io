using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Emporium.Race
{
    /// <summary>
    /// M3 (Release 1.0.4): race loop state machine for the Race scene.
    /// Coordinates HorseRunner instances: countdown → racing → finished,
    /// then reports the ordered finish (winner, times) via event/log.
    ///
    /// NOTE: integration with Emporium.Core (betting, payouts via RaceEngine.ResolveRace)
    /// will be wired in a follow-up pass — Core lives outside the Unity asmdef graph
    /// and needs a precompiled DLL reference first.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public enum RaceState { Idle, Countdown, Racing, Finished }

        [Header("Race Config")]
        public int countdownSeconds = 3;
        public int totalLaps = 3;

        [Header("Runtime")]
        public RaceState state = RaceState.Idle;
        public float countdownRemaining;
        public float raceTime;

        private readonly List<HorseRunner> _runners = new List<HorseRunner>();
        private readonly List<HorseRunner> _finishOrder = new List<HorseRunner>();

        /// <summary>Fired once when the race ends, in finish order (first = winner).</summary>
        public event Action<IReadOnlyList<HorseRunner>> OnRaceFinished;

        public IReadOnlyList<HorseRunner> FinishOrder => _finishOrder;

        private void Awake()
        {
            CollectRunners();
        }

        private void CollectRunners()
        {
            _runners.Clear();
            _runners.AddRange(FindObjectsOfType<HorseRunner>());
        }

        [ContextMenu("Start Race")]
        public void StartRace()
        {
            if (state == RaceState.Countdown || state == RaceState.Racing) return;

            CollectRunners();
            _finishOrder.Clear();
            raceTime = 0f;
            countdownRemaining = countdownSeconds;
            state = RaceState.Countdown;
            Debug.Log($"[RaceManager] Countdown started ({_runners.Count} horses)");
        }

        private void Update()
        {
            switch (state)
            {
                case RaceState.Idle:
                    break;

                case RaceState.Countdown:
                    countdownRemaining -= Time.deltaTime;
                    if (countdownRemaining <= 0f)
                        BeginRacing();
                    break;

                case RaceState.Racing:
                    raceTime += Time.deltaTime;
                    CheckFinishes();
                    break;

                case RaceState.Finished:
                    break;
            }
        }

        private void BeginRacing()
        {
            state = RaceState.Racing;
            foreach (var runner in _runners)
            {
                runner.gait = HorseRunner.Gait.Gallop;
                runner.StartRace();
            }
            Debug.Log("[RaceManager] GO!");
        }

        private void CheckFinishes()
        {
            foreach (var runner in _runners)
            {
                if (!runner.finished || _finishOrder.Contains(runner)) continue;
                runner.StopRace();
                _finishOrder.Add(runner);
            }

            if (_finishOrder.Count >= _runners.Count && _runners.Count > 0)
                FinishRace();
        }

        private void FinishRace()
        {
            state = RaceState.Finished;
            Debug.Log($"[RaceManager] Race finished in {raceTime:F1}s. Order:");
            for (int i = 0; i < _finishOrder.Count; i++)
                Debug.Log($"[RaceManager]   {i + 1}. {_finishOrder[i].name} (progress {_finishOrder[i].Progress:P0})");

            OnRaceFinished?.Invoke(_finishOrder);
        }

        public void ResetRace()
        {
            state = RaceState.Idle;
            _finishOrder.Clear();
            foreach (var runner in _runners)
            {
                runner.distance = runner.totalDistance = 0f;
                runner.finished = false;
                runner.gait = HorseRunner.Gait.Idle;
                runner.StopRace();
            }
        }
    }
}
