using System;
using System.Collections.Generic;

namespace GateVR.Application
{
    public enum SessionEventType
    {
        SessionStarted,
        SessionEnded,
        PracticeStarted,
        ModuleSelected,
        GateChanged,
        GateGrabbed,
        GateSnapped,
        GateReleased,
        Teleported,
        ConnectionMade,
        ConnectionRejected,
        ConnectionCancelled,
        WireRemoved,
        SwitchUsed,
        TaskCompleted,
        TaskInvalidated,
        CheckAttempted,
        CheckSucceeded,
        CheckFailed,
        PracticeReset,
        PracticeCompleted
    }

    public sealed class SessionEvent
    {
        public string Id;
        public DateTime Utc;
        public SessionEventType Type;
        public string SessionId;
        public string PracticeId;
        public string Detail;
    }

    public sealed class PracticeAttemptRecord
    {
        public string PracticeId;
        public string ModuleName;
        public DateTime StartedUtc;
        public DateTime EndedUtc;
        public bool Closed;
        public double DurationSeconds;
        public int CheckAttempts;
        public int FailedChecks;
        public int RejectedConnections;
        public int Resets;
        public int CompletedTasks;
        public int TotalTasks;
        public bool Passed;
    }

    public sealed class SessionRecord
    {
        public int SchemaVersion = 1;
        public string SessionId;
        public string ParticipantCode;
        public DateTime StartedUtc;
        public DateTime EndedUtc;
        public bool Closed;
        public readonly List<SessionEvent> Events = new List<SessionEvent>();
        public readonly List<PracticeAttemptRecord> Attempts = new List<PracticeAttemptRecord>();
    }

    public sealed class SaveResult
    {
        public bool Succeeded;
        public string Path;
        public string Error;

        public static SaveResult Ok(string path)
        {
            return new SaveResult { Succeeded = true, Path = path ?? string.Empty, Error = string.Empty };
        }

        public static SaveResult Fail(string error)
        {
            return new SaveResult { Succeeded = false, Path = string.Empty, Error = error ?? "No se pudo guardar la sesión." };
        }
    }

    public interface ISessionRepository
    {
        SaveResult Save(SessionRecord session);

        bool TryLoad(string sessionId, out SessionRecord session, out string error);

        IReadOnlyList<string> ListSessionIds();
    }

    public interface IClock
    {
        DateTime UtcNow { get; }

        long MonotonicMilliseconds { get; }
    }

    public sealed class SystemClock : IClock
    {
        private readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();

        public DateTime UtcNow
        {
            get { return DateTime.UtcNow; }
        }

        public long MonotonicMilliseconds
        {
            get { return _watch.ElapsedMilliseconds; }
        }
    }
}
