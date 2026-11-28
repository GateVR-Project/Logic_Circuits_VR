using System;
using System.Collections.Generic;

namespace GateVR.Application
{
    /// <summary>
    /// Registra la sesión en memoria y pide al repositorio que la guarde.
    /// Un fallo de disco no borra los eventos ni detiene la práctica.
    /// </summary>
    public sealed class SessionTrackingService
    {
        private readonly ISessionRepository _repository;
        private readonly IClock _clock;
        private readonly HashSet<string> _completedTasks = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _invalidatedTasks = new HashSet<string>(StringComparer.Ordinal);
        private long _attemptStartedMs;
        private PracticeAttemptRecord _attempt;

        public SessionTrackingService(ISessionRepository repository, IClock clock, string participantCode)
        {
            if (repository == null)
                throw new ArgumentNullException(nameof(repository));
            if (clock == null)
                throw new ArgumentNullException(nameof(clock));

            _repository = repository;
            _clock = clock;
            ParticipantCode = string.IsNullOrWhiteSpace(participantCode) ? "DEMO" : participantCode.Trim();
        }

        public string ParticipantCode { get; private set; }

        public SessionRecord Current { get; private set; }

        public PracticeAttemptRecord CurrentAttempt
        {
            get { return _attempt; }
        }

        public bool LastSaveSucceeded { get; private set; }

        public string LastSaveError { get; private set; }

        public string LastSavePath { get; private set; }

        public void StartSession()
        {
            if (Current != null && !Current.Closed)
                return;

            Current = new SessionRecord
            {
                SchemaVersion = 1,
                SessionId = Guid.NewGuid().ToString("N"),
                ParticipantCode = ParticipantCode,
                StartedUtc = _clock.UtcNow
            };
            Add(SessionEventType.SessionStarted, string.Empty, "Participante " + ParticipantCode);
        }

        public void EndSession()
        {
            if (Current == null || Current.Closed)
                return;

            CloseAttempt(false);
            Current.Closed = true;
            Current.EndedUtc = _clock.UtcNow;
            Add(SessionEventType.SessionEnded, PracticeId(), "Sesión cerrada.");
        }

        public void SelectModule(string moduleName)
        {
            EnsureSession();
            Add(SessionEventType.ModuleSelected, PracticeId(), moduleName ?? string.Empty);
        }

        public void CloseOpenAttempt()
        {
            CloseAttempt(false);
            _attempt = null;
        }

        public void BeginPractice(string practiceId, string moduleName, int totalTasks)
        {
            EnsureSession();
            CloseAttempt(false);
            _completedTasks.Clear();
            _invalidatedTasks.Clear();
            _attemptStartedMs = _clock.MonotonicMilliseconds;
            _attempt = new PracticeAttemptRecord
            {
                PracticeId = practiceId ?? string.Empty,
                ModuleName = moduleName ?? string.Empty,
                StartedUtc = _clock.UtcNow,
                TotalTasks = totalTasks < 0 ? 0 : totalTasks
            };
            Current.Attempts.Add(_attempt);
            Add(SessionEventType.PracticeStarted, _attempt.PracticeId, _attempt.ModuleName);
        }

        public void Record(SessionEventType type, string detail)
        {
            if (_attempt == null || Current == null)
                return;

            Add(type, _attempt.PracticeId, detail ?? string.Empty);
        }

        public void ChangeGate(string gateName)
        {
            if (_attempt == null)
                return;

            Add(SessionEventType.GateChanged, _attempt.PracticeId, gateName ?? string.Empty);
        }

        public void ConnectionMade(string detail)
        {
            if (_attempt == null)
                return;

            Add(SessionEventType.ConnectionMade, _attempt.PracticeId, detail ?? string.Empty);
        }

        public void ConnectionRejected(string detail)
        {
            if (_attempt == null)
                return;

            _attempt.RejectedConnections++;
            Add(SessionEventType.ConnectionRejected, _attempt.PracticeId, detail ?? string.Empty);
        }

        public void ConnectionCancelled()
        {
            if (_attempt == null)
                return;

            Add(SessionEventType.ConnectionCancelled, _attempt.PracticeId, "Selección cancelada.");
        }

        public void WireRemoved(string detail)
        {
            if (_attempt == null)
                return;

            Add(SessionEventType.WireRemoved, _attempt.PracticeId, detail ?? string.Empty);
        }

        public void ManualSwitch(string port)
        {
            if (_attempt == null)
                return;

            Add(SessionEventType.SwitchUsed, _attempt.PracticeId, port ?? string.Empty);
        }

        public void TaskCompleted(string taskId)
        {
            if (_attempt == null || string.IsNullOrEmpty(taskId))
                return;

            _invalidatedTasks.Remove(taskId);
            if (!_completedTasks.Add(taskId))
                return;

            _attempt.CompletedTasks = _completedTasks.Count;
            Add(SessionEventType.TaskCompleted, _attempt.PracticeId, taskId);
        }

        public void TaskInvalidated(string taskId)
        {
            if (_attempt == null || string.IsNullOrEmpty(taskId))
                return;

            if (!_completedTasks.Remove(taskId))
                return;

            _attempt.CompletedTasks = _completedTasks.Count;
            if (!_invalidatedTasks.Add(taskId))
                return;

            Add(SessionEventType.TaskInvalidated, _attempt.PracticeId, taskId);
        }

        public void AllowTaskAgain(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
                return;

            _invalidatedTasks.Remove(taskId);
        }

        public void Check(bool success, string message)
        {
            if (_attempt == null)
                return;

            _attempt.CheckAttempts++;
            Add(SessionEventType.CheckAttempted, _attempt.PracticeId, message ?? string.Empty);
            if (success)
            {
                Add(SessionEventType.CheckSucceeded, _attempt.PracticeId, message ?? string.Empty);
                return;
            }

            _attempt.FailedChecks++;
            Add(SessionEventType.CheckFailed, _attempt.PracticeId, message ?? string.Empty);
        }

        public void ResetPractice()
        {
            if (_attempt == null)
                return;

            if (_attempt.Closed)
            {
                string practiceId = _attempt.PracticeId;
                string moduleName = _attempt.ModuleName;
                int totalTasks = _attempt.TotalTasks;
                BeginPractice(practiceId, moduleName, totalTasks);
                _attempt.Resets = 1;
                Add(SessionEventType.PracticeReset, practiceId, "Nuevo intento después de uno cerrado.");
                return;
            }

            _attempt.Resets++;
            _completedTasks.Clear();
            _invalidatedTasks.Clear();
            _attempt.CompletedTasks = 0;
            Add(SessionEventType.PracticeReset, _attempt.PracticeId, "Reinicio " + _attempt.Resets);
        }

        public void CompletePractice()
        {
            if (_attempt == null || _attempt.Passed)
                return;

            _attempt.Passed = true;
            CloseAttempt(true);
            Add(SessionEventType.PracticeCompleted, _attempt.PracticeId, "Aprobado");
        }

        public double CurrentDurationSeconds()
        {
            if (_attempt == null)
                return 0d;

            if (_attempt.Closed)
                return _attempt.DurationSeconds;

            long elapsed = _clock.MonotonicMilliseconds - _attemptStartedMs;
            if (elapsed < 0)
                elapsed = 0;
            return elapsed / 1000d;
        }

        public string SummaryText()
        {
            if (_attempt == null)
                return string.Empty;

            string save = LastSaveSucceeded
                ? "Guardado local correcto."
                : "No se pudo guardar la sesión. " + (LastSaveError ?? string.Empty);

            return "Práctica completada: " + _attempt.PracticeId
                + "\nTiempo: " + CurrentDurationSeconds().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s"
                + "\nComprobaciones: " + _attempt.CheckAttempts
                + "    Errores: " + _attempt.FailedChecks
                + "\nTareas: " + _attempt.CompletedTasks + "/" + _attempt.TotalTasks
                + "\nResultado: aprobado"
                + "\n" + save;
        }

        private void CloseAttempt(bool passed)
        {
            if (_attempt == null || _attempt.Closed)
                return;

            long elapsed = _clock.MonotonicMilliseconds - _attemptStartedMs;
            if (elapsed < 0)
                elapsed = 0;
            _attempt.Passed = passed || _attempt.Passed;
            _attempt.DurationSeconds = elapsed / 1000d;
            _attempt.Closed = true;
            _attempt.EndedUtc = _clock.UtcNow;
            _attempt.CompletedTasks = _completedTasks.Count;
        }

        private void EnsureSession()
        {
            if (Current == null || Current.Closed)
                StartSession();
        }

        private string PracticeId()
        {
            return _attempt == null ? string.Empty : _attempt.PracticeId;
        }

        private void Add(SessionEventType type, string practiceId, string detail)
        {
            if (Current == null)
                return;

            Current.Events.Add(new SessionEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                Utc = _clock.UtcNow,
                Type = type,
                SessionId = Current.SessionId,
                PracticeId = practiceId ?? string.Empty,
                Detail = detail ?? string.Empty
            });
            Persist();
        }

        private void Persist()
        {
            try
            {
                SaveResult result = _repository.Save(Current);
                LastSaveSucceeded = result != null && result.Succeeded;
                LastSaveError = LastSaveSucceeded ? string.Empty : (result == null ? "El repositorio no respondió." : result.Error);
                LastSavePath = result == null ? string.Empty : result.Path;
            }
            catch (Exception exception)
            {
                LastSaveSucceeded = false;
                LastSaveError = exception.Message;
                LastSavePath = string.Empty;
            }
        }
    }
}
