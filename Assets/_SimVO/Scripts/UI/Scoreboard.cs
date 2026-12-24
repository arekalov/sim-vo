using SimVO.Audio;
using SimVO.Core;
using SimVO.Targets;
using TMPro;
using UnityEngine;

namespace SimVO.UI
{
    /// <summary>Wall display: score, record, accuracy, spread, timer, body position, cover and stage hints.</summary>
    public class Scoreboard : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text scoreText;
        public TMP_Text statsText;
        public AudioSource audioSource;

        GameSession session;
        TargetSpawner spawner;

        void Start()
        {
            session = GameSession.Instance;
            spawner = FindFirstObjectByType<TargetSpawner>();
            if (spawner != null) spawner.HintChanged += Refresh;
            if (session == null) return;
            session.StatsChanged += Refresh;
            session.StateChanged += OnStateChanged;
            session.SettingsChanged += Refresh;
            session.PauseChanged += Refresh;
            session.CountdownTick += OnTick;
            session.NewRecord += OnRecord;
            Refresh();
        }

        void OnDestroy()
        {
            if (spawner != null) spawner.HintChanged -= Refresh;
            if (session == null) return;
            session.StatsChanged -= Refresh;
            session.StateChanged -= OnStateChanged;
            session.SettingsChanged -= Refresh;
            session.PauseChanged -= Refresh;
            session.CountdownTick -= OnTick;
            session.NewRecord -= OnRecord;
        }

        void OnStateChanged()
        {
            if (session.State == SessionState.Finished && !session.IsNewRecord) Sfx.Play(audioSource, ProceduralSfx.FinalBeep);
            Refresh();
        }

        void OnTick(int secondsLeft) => Sfx.Play(audioSource, ProceduralSfx.Beep);
        void OnRecord() => Sfx.Play(audioSource, ProceduralSfx.Record);

        void Refresh()
        {
            if (session == null) return;
            var s = session.settings;
            var hint = spawner != null ? spawner.StageHint : "";
            if (title != null)
            {
                title.text = session.State switch
                {
                    SessionState.Running when session.Paused => "ПАУЗА",
                    SessionState.Running when !string.IsNullOrEmpty(hint) => hint,
                    SessionState.Running => $"{Labels.Mode(s.mode)} · {Labels.Game(s.gameType)} · {Labels.Target(s.targetKind)}",
                    SessionState.Finished => session.IsNewRecord ? "НОВЫЙ РЕКОРД!" : "ФИНИШ",
                    _ => "ТРЕНИРОВКА · очки пойдут после кнопки СТАРТ",
                };
            }
            if (scoreText != null) scoreText.text = $"{session.Score}";
            if (statsText != null)
            {
                var accuracy = Mathf.RoundToInt(session.Accuracy * 100f);
                var spreadCm = session.MeanSpread * 100f;
                var lastLine = s.mode switch
                {
                    ShootingMode.Cover => Row("В укрытии", $"{Mathf.RoundToInt(session.CoverRatio * 100f)}%", "Пропущено", session.MissedExposures.ToString()),
                    ShootingMode.Advanced => Row("Положение", Labels.Position(session.CurrentPosition), "Нужно", Labels.Position(session.RequiredPosition)),
                    _ when s.targetKind == TargetKind.Clay => Row("Положение", Labels.Position(session.CurrentPosition), "Упущено", session.MissedExposures.ToString()),
                    _ when s.targetKind == TargetKind.Ducks => Row("Уток сбито", session.Hits.ToString(), "Серия", session.Combo.ToString()),
                    _ => Row("Положение", Labels.Position(session.CurrentPosition), "Серия", session.Combo.ToString()),
                };
                statsText.text =
                    Row("Рекорд", session.BestScore.ToString(), "Время", session.DisplayTime) + "\n" +
                    Row("Выстрелов", session.Shots.ToString(), "Попаданий", session.Hits.ToString()) + "\n" +
                    Row("Точность", $"{accuracy}%", "Разброс", $"{spreadCm:0.0} см") + "\n" +
                    lastLine;
            }
        }

        static string Row(string leftLabel, string leftValue, string rightLabel, string rightValue) =>
            $"{leftLabel}<pos=23%><color=#FFFFFF><b>{leftValue}</b></color>" +
            $"<pos=52%>{rightLabel}<pos=76%><color=#FFFFFF><b>{rightValue}</b></color>";
    }
}
