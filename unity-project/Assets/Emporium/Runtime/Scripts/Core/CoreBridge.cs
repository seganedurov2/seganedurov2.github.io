#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;
using Emporium.Core.Data;
using Emporium.Core.Engines;

namespace Emporium.Core.Runtime
{
    /// <summary>
    /// M1 (Release 1.0.5): мост между Emporium.Core (чистая логика) и Unity runtime.
    ///
    /// Поместите этот компонент на любой GameObject в сцене (например, на "GameManager" в RaceScene).
    /// Вызовите <see cref="RunWeek"/> для продвижения кампании на одну неделю:
    /// CampaignWeek.AdvanceWeek(state, deps) с Unity-реализациями IRandom, IClock, IIdSource.
    ///
    /// После работы компонент сохраняет последнее состояние в <see cref="CurrentState"/>
    /// и лог в <see cref="LastLogs"/> для доступа из UI или других систем.
    /// </summary>
    [AddComponentMenu("Emporium/Core Bridge")]
    public class CoreBridge : MonoBehaviour
    {
        [Header("Campaign")]
        [Tooltip("Текущее состояние кампании. Инициализируется CampaignScript.Create() при Awake, если null.")]
        public CampaignState currentState;

        [Header("Dependencies")]
        [Tooltip("Источник случайности (по умолчанию UnityRandom).")]
        public IRandom random;
        [Tooltip("Источник времени (по умолчанию UnityClock).")]
        public IClock clock;
        [Tooltip("Источник идентификаторов (по умолчанию UnityIdSource).")]
        public IIdSource idSource;

        [Header("Runtime Results (read-only)")]
        [SerializeField] private List<string> _lastLogs = new List<string>();
        [SerializeField] private int _lastWeek;
        [SerializeField] private int _lastFunds;
        [SerializeField] private int _lastReputation;

        /// <summary>Логи последнего прогона недели (только для чтения).</summary>
        public IReadOnlyList<string> LastLogs => _lastLogs;

        /// <summary>Номер недели после последнего прогона.</summary>
        public int LastWeek => _lastWeek;

        /// <summary>Казна после последнего прогона.</summary>
        public int LastFunds => _lastFunds;

        /// <summary>Репутация после последнего прогона.</summary>
        public int LastReputation => _lastReputation;

        /// <summary>Событие, срабатывающее после завершения advanceCampaignWeek.</summary>
        public event Action<CampaignWeek.WeeklyAdvance> OnWeekAdvanced;

        private CampaignScriptState _script;

        private void Awake()
        {
            // Инициализация зависимостей, если не заданы в инспекторе.
            random ??= new UnityRandom();
            clock ??= new UnityClock();
            idSource ??= new UnityIdSource();

            // Инициализация скрипта кампании.
            if (currentState == null)
                currentState = new CampaignState { campaignScript = CampaignScript.Create(1) };
            _script = currentState.campaignScript ?? CampaignScript.Create(1);

            Debug.Log($"[CoreBridge] Initialized. Week={currentState.week}, Funds={currentState.funds}");
        }

        /// <summary>
        /// Продвигает кампанию на одну неделю через CampaignWeek.AdvanceWeek.
        /// Требуется активная ссылка на CampaignState (currentState не null).
        /// </summary>
        [ContextMenu("Run Week")]
        public void RunWeek()
        {
            if (currentState == null)
            {
                Debug.LogError("[CoreBridge] currentState is null — cannot run week.");
                return;
            }

            var deps = new WeeklyDepsImpl
            {
                ShowNotify = msg => Debug.Log($"[NOTIFY] {msg}"),
                PushHospitalNotice = msg => Debug.Log($"[HOSPITAL] {msg}"),
                OffDutyExhaustionRecovery = 10,
                QueuedRaids = 0,
                MaxQueuedRaids = 3,
                HospitalLevel = 1,
                HospitalStaff = null,
                HospitalPsychologistsOnDuty = new List<Employee>(),
                GameRecords = new GameRecords(),
                Leaderboard = new List<LeaderboardEntry>(),
                Random = random
            };

            try
            {
                var advance = CampaignWeek.AdvanceCampaignWeek(currentState, deps, 1);
                currentState = advance.nextState;
                _script = CampaignScript.Advance(_script, currentState.week);

                _lastLogs = advance.logs ?? new List<string>();
                _lastWeek = currentState.week;
                _lastFunds = currentState.funds;
                _lastReputation = currentState.reputation;

                Debug.Log($"[CoreBridge] Week advanced to {_lastWeek}. Funds={_lastFunds}, Rep={_lastReputation}. Logs: {_lastLogs.Count}");
                OnWeekAdvanced?.Invoke(advance);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CoreBridge] RunWeek failed: {ex}");
            }
        }

        /// <summary>Реализация WeeklyDeps с Unity-зависимостями и заглушками для неподключённых систем.</summary>
        private sealed class WeeklyDepsImpl : CampaignWeek.WeeklyDeps
        {
            public Action<string> ShowNotify { get; set; } = _ => { };
            public Action<string> PushHospitalNotice { get; set; } = _ => { };
            public int OffDutyExhaustionRecovery { get; set; }
            public int QueuedRaids { get; set; }
            public int MaxQueuedRaids { get; set; }
            public int HospitalLevel { get; set; }
            public HospitalStaffEffects HospitalStaff { get; set; }
            public List<Employee> HospitalPsychologistsOnDuty { get; set; } = new List<Employee>();
            public GameRecords GameRecords { get; set; } = new GameRecords();
            public List<LeaderboardEntry> Leaderboard { get; set; } = new List<LeaderboardEntry>();
            public IRandom? Random { get; set; }
        }
    }
}
