using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GateVR.Application;

namespace GateVR.Infrastructure
{
    public sealed class JsonSessionRepository : ISessionRepository
    {
        private readonly string _directory;

        public JsonSessionRepository(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                throw new ArgumentException("La carpeta de sesiones es obligatoria.", nameof(directory));

            _directory = directory;
        }

        public string DirectoryPath
        {
            get { return _directory; }
        }

        public SaveResult Save(SessionRecord session)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.SessionId))
                return SaveResult.Fail("La sesión no tiene identificador.");

            try
            {
                Directory.CreateDirectory(_directory);
                string path = Path.Combine(_directory, session.SessionId + ".json");
                string temp = path + ".tmp";
                File.WriteAllText(temp, SessionJson.Write(session), new UTF8Encoding(false));
                Replace(temp, path);
                return SaveResult.Ok(path);
            }
            catch (Exception exception)
            {
                return SaveResult.Fail(exception.Message);
            }
        }

        public bool TryLoad(string sessionId, out SessionRecord session, out string error)
        {
            session = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                error = "Falta el identificador de sesión.";
                return false;
            }

            string path = Path.Combine(_directory, sessionId + ".json");
            if (!File.Exists(path))
            {
                error = "No existe la sesión.";
                return false;
            }

            try
            {
                session = SessionJson.Read(File.ReadAllText(path, Encoding.UTF8));
                if (session == null || string.IsNullOrEmpty(session.SessionId))
                {
                    session = null;
                    error = "El archivo de sesión no es válido.";
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                session = null;
                error = exception.Message;
                return false;
            }
        }

        public IReadOnlyList<string> ListSessionIds()
        {
            var ids = new List<string>();
            if (!Directory.Exists(_directory))
                return ids;

            string[] files = Directory.GetFiles(_directory, "*.json");
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(files[i]);
                if (!string.IsNullOrEmpty(name))
                    ids.Add(name);
            }

            return ids;
        }

        private static void Replace(string temp, string destination)
        {
            try
            {
                if (File.Exists(destination))
                    File.Replace(temp, destination, null);
                else
                    File.Move(temp, destination);
            }
            catch (IOException)
            {
                File.Copy(temp, destination, true);
                File.Delete(temp);
            }
            catch (PlatformNotSupportedException)
            {
                File.Copy(temp, destination, true);
                File.Delete(temp);
            }
        }
    }

    public static class SessionJson
    {
        public static string Write(SessionRecord session)
        {
            var builder = new StringBuilder();
            builder.Append("{\"schemaVersion\":").Append(session.SchemaVersion.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"sessionId\":").Append(Quote(session.SessionId));
            builder.Append(",\"participantCode\":").Append(Quote(session.ParticipantCode));
            builder.Append(",\"startedUtc\":").Append(Quote(Format(session.StartedUtc)));
            builder.Append(",\"endedUtc\":").Append(Quote(session.Closed ? Format(session.EndedUtc) : string.Empty));
            builder.Append(",\"closed\":").Append(session.Closed ? "true" : "false");
            builder.Append(",\"events\":[");
            for (int i = 0; i < session.Events.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');
                WriteEvent(builder, session.Events[i]);
            }

            builder.Append("],\"attempts\":[");
            for (int i = 0; i < session.Attempts.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');
                WriteAttempt(builder, session.Attempts[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static SessionRecord Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new FormatException("El JSON de la sesión está vacío.");

            JsonValue root = JsonValue.Parse(json);
            if (root.Object == null)
                throw new FormatException("La sesión no es un objeto JSON.");

            var session = new SessionRecord();
            session.SchemaVersion = (int)root.Number("schemaVersion");
            session.SessionId = root.Text("sessionId");
            session.ParticipantCode = root.Text("participantCode");
            session.StartedUtc = ParseDate(root.Text("startedUtc"));
            session.Closed = root.Bool("closed");
            string ended = root.Text("endedUtc");
            if (!string.IsNullOrEmpty(ended))
                session.EndedUtc = ParseDate(ended);

            JsonValue events = root.Child("events");
            if (events != null && events.Array != null)
            {
                for (int i = 0; i < events.Array.Count; i++)
                    session.Events.Add(ReadEvent(events.Array[i]));
            }

            JsonValue attempts = root.Child("attempts");
            if (attempts != null && attempts.Array != null)
            {
                for (int i = 0; i < attempts.Array.Count; i++)
                    session.Attempts.Add(ReadAttempt(attempts.Array[i]));
            }

            return session;
        }

        private static void WriteEvent(StringBuilder builder, SessionEvent item)
        {
            builder.Append("{\"id\":").Append(Quote(item.Id));
            builder.Append(",\"utc\":").Append(Quote(Format(item.Utc)));
            builder.Append(",\"type\":").Append(Quote(item.Type.ToString()));
            builder.Append(",\"sessionId\":").Append(Quote(item.SessionId));
            builder.Append(",\"practiceId\":").Append(Quote(item.PracticeId));
            builder.Append(",\"detail\":").Append(Quote(item.Detail));
            builder.Append('}');
        }

        private static void WriteAttempt(StringBuilder builder, PracticeAttemptRecord item)
        {
            builder.Append("{\"practiceId\":").Append(Quote(item.PracticeId));
            builder.Append(",\"moduleName\":").Append(Quote(item.ModuleName));
            builder.Append(",\"startedUtc\":").Append(Quote(Format(item.StartedUtc)));
            builder.Append(",\"endedUtc\":").Append(Quote(item.Closed ? Format(item.EndedUtc) : string.Empty));
            builder.Append(",\"closed\":").Append(item.Closed ? "true" : "false");
            builder.Append(",\"durationSeconds\":").Append(item.DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture));
            builder.Append(",\"checkAttempts\":").Append(item.CheckAttempts.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"failedChecks\":").Append(item.FailedChecks.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"rejectedConnections\":").Append(item.RejectedConnections.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"resets\":").Append(item.Resets.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"completedTasks\":").Append(item.CompletedTasks.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"totalTasks\":").Append(item.TotalTasks.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"passed\":").Append(item.Passed ? "true" : "false");
            builder.Append('}');
        }

        private static SessionEvent ReadEvent(JsonValue value)
        {
            SessionEventType type;
            if (!Enum.TryParse(value.Text("type"), false, out type))
                throw new FormatException("Tipo de evento desconocido.");

            return new SessionEvent
            {
                Id = value.Text("id"),
                Utc = ParseDate(value.Text("utc")),
                Type = type,
                SessionId = value.Text("sessionId"),
                PracticeId = value.Text("practiceId"),
                Detail = value.Text("detail")
            };
        }

        private static PracticeAttemptRecord ReadAttempt(JsonValue value)
        {
            return new PracticeAttemptRecord
            {
                PracticeId = value.Text("practiceId"),
                ModuleName = value.Text("moduleName"),
                StartedUtc = ParseDate(value.Text("startedUtc")),
                EndedUtc = string.IsNullOrEmpty(value.Text("endedUtc")) ? default(DateTime) : ParseDate(value.Text("endedUtc")),
                Closed = value.Bool("closed"),
                DurationSeconds = value.Number("durationSeconds"),
                CheckAttempts = (int)value.Number("checkAttempts"),
                FailedChecks = (int)value.Number("failedChecks"),
                RejectedConnections = (int)value.Number("rejectedConnections"),
                Resets = (int)value.Number("resets"),
                CompletedTasks = (int)value.Number("completedTasks"),
                TotalTasks = (int)value.Number("totalTasks"),
                Passed = value.Bool("passed")
            };
        }

        private static string Format(DateTime value)
        {
            return value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        private static DateTime ParseDate(string value)
        {
            if (string.IsNullOrEmpty(value))
                return default(DateTime);

            return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
        }

        private static string Quote(string value)
        {
            var builder = new StringBuilder();
            builder.Append('"');
            if (value != null)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char character = value[i];
                    if (character == '\\' || character == '"')
                    {
                        builder.Append('\\').Append(character);
                        continue;
                    }

                    if (character == '\n')
                    {
                        builder.Append("\\n");
                        continue;
                    }

                    if (character == '\r')
                    {
                        builder.Append("\\r");
                        continue;
                    }

                    builder.Append(character);
                }
            }

            builder.Append('"');
            return builder.ToString();
        }
    }

    public sealed class JsonValue
    {
        public Dictionary<string, JsonValue> Object;
        public List<JsonValue> Array;
        public string String;
        public double Numeric;
        public bool Flag;
        public bool IsString;
        public bool IsNumber;
        public bool IsBool;

        public static JsonValue Parse(string json)
        {
            int index = 0;
            JsonValue value = Read(json, ref index);
            Skip(json, ref index);
            if (index != json.Length)
                throw new FormatException("El JSON tiene texto sobrante.");
            return value;
        }

        public JsonValue Child(string name)
        {
            JsonValue value;
            if (Object != null && Object.TryGetValue(name, out value))
                return value;
            return null;
        }

        public string Text(string name)
        {
            JsonValue child = Child(name);
            if (child == null || !child.IsString)
                return string.Empty;
            return child.String ?? string.Empty;
        }

        public double NumberOf(string name)
        {
            return Number(name);
        }

        public double Number(string name)
        {
            JsonValue child = Child(name);
            if (child == null || !child.IsNumber)
                return 0d;
            return child.Numeric;
        }

        public bool Bool(string name)
        {
            JsonValue child = Child(name);
            return child != null && child.IsBool && child.Flag;
        }

        private static JsonValue Read(string json, ref int index)
        {
            Skip(json, ref index);
            if (index >= json.Length)
                throw new FormatException("JSON incompleto.");

            char character = json[index];
            if (character == '{')
                return ReadObject(json, ref index);
            if (character == '[')
                return ReadArray(json, ref index);
            if (character == '"')
                return new JsonValue { IsString = true, String = ReadString(json, ref index) };
            if (character == 't' || character == 'f')
                return ReadBool(json, ref index);
            if (character == 'n')
            {
                Expect(json, ref index, "null");
                return new JsonValue();
            }

            return ReadNumber(json, ref index);
        }

        private static JsonValue ReadObject(string json, ref int index)
        {
            index++;
            var map = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
            Skip(json, ref index);
            if (index < json.Length && json[index] == '}')
            {
                index++;
                return new JsonValue { Object = map };
            }

            while (index < json.Length)
            {
                Skip(json, ref index);
                string name = ReadString(json, ref index);
                Skip(json, ref index);
                if (index >= json.Length || json[index] != ':')
                    throw new FormatException("Falta ':' en el JSON.");
                index++;
                map[name] = Read(json, ref index);
                Skip(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    continue;
                }

                if (index < json.Length && json[index] == '}')
                {
                    index++;
                    return new JsonValue { Object = map };
                }

                throw new FormatException("Objeto JSON mal cerrado.");
            }

            throw new FormatException("Objeto JSON incompleto.");
        }

        private static JsonValue ReadArray(string json, ref int index)
        {
            index++;
            var list = new List<JsonValue>();
            Skip(json, ref index);
            if (index < json.Length && json[index] == ']')
            {
                index++;
                return new JsonValue { Array = list };
            }

            while (index < json.Length)
            {
                list.Add(Read(json, ref index));
                Skip(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    continue;
                }

                if (index < json.Length && json[index] == ']')
                {
                    index++;
                    return new JsonValue { Array = list };
                }

                throw new FormatException("Arreglo JSON mal cerrado.");
            }

            throw new FormatException("Arreglo JSON incompleto.");
        }

        private static string ReadString(string json, ref int index)
        {
            if (index >= json.Length || json[index] != '"')
                throw new FormatException("Se esperaba una cadena.");

            index++;
            var builder = new StringBuilder();
            while (index < json.Length)
            {
                char character = json[index++];
                if (character == '"')
                    return builder.ToString();
                if (character != '\\')
                {
                    builder.Append(character);
                    continue;
                }

                if (index >= json.Length)
                    throw new FormatException("Escape incompleto.");
                char escaped = json[index++];
                if (escaped == 'n')
                    builder.Append('\n');
                else if (escaped == 'r')
                    builder.Append('\r');
                else
                    builder.Append(escaped);
            }

            throw new FormatException("Cadena sin cerrar.");
        }

        private static JsonValue ReadBool(string json, ref int index)
        {
            if (Match(json, index, "true"))
            {
                index += 4;
                return new JsonValue { IsBool = true, Flag = true };
            }

            if (Match(json, index, "false"))
            {
                index += 5;
                return new JsonValue { IsBool = true, Flag = false };
            }

            throw new FormatException("Booleano inválido.");
        }

        private static JsonValue ReadNumber(string json, ref int index)
        {
            int start = index;
            if (json[index] == '-')
                index++;
            while (index < json.Length && (char.IsDigit(json[index]) || json[index] == '.'))
                index++;
            string text = json.Substring(start, index - start);
            double number;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                throw new FormatException("Número inválido.");
            return new JsonValue { IsNumber = true, Numeric = number };
        }

        private static void Skip(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
                index++;
        }

        private static void Expect(string json, ref int index, string token)
        {
            if (!Match(json, index, token))
                throw new FormatException("Se esperaba " + token + ".");
            index += token.Length;
        }

        private static bool Match(string json, int index, string token)
        {
            if (index + token.Length > json.Length)
                return false;
            for (int i = 0; i < token.Length; i++)
            {
                if (json[index + i] != token[i])
                    return false;
            }

            return true;
        }
    }
}
