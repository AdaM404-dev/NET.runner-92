using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NetRunner.Core
{
    /// <summary>Bounded field notebook. Authoritative unlocks always come from the scene.</summary>
    public sealed class LatchJournal
    {
        public sealed class Entry
        {
            public Entry(int time, string folder, string title, string body, int room, bool star = false)
            {
                Time = time;
                Folder = Limit(folder, 16);
                Title = Limit(title, 40);
                Body = Limit(body, 100);
                Room = room;
                Star = star;
            }

            public int Time { get; }
            public string Folder { get; }
            public string Title { get; }
            public string Body { get; }
            public int Room { get; }
            public bool Star { get; internal set; }
            public string Stamp => TimeSpan.FromSeconds(Time).ToString(@"hh\:mm\:ss");
        }

        public const int MaxRooms = 128;
        private const int Version = 1;
        private const int MaxHistory = 48;
        private const int MaxFiles = 32;
        private const int MaxPayload = 40000;
        private const float ActiveSecondsPerPercent = 45;
        private const float SleepSecondsPerPercent = 24;
        private const float Reserve = 5;
        private readonly List<int> rooms = new List<int>();
        private readonly List<Entry> history = new List<Entry>();
        private readonly List<Entry> files = new List<Entry>();
        private double elapsed;

        public event Action<Entry> Recorded;
        public IReadOnlyList<int> Rooms => rooms;
        public IReadOnlyList<Entry> History => history;
        public IReadOnlyList<Entry> Files => files;
        public int Seconds => (int)elapsed;
        public float Charge { get; private set; } = 100;
        public float Timer { get; set; }
        public float Stopwatch { get; set; }
        public bool Running { get; set; }
        public int Waypoint { get; set; } = -1;
        public int Unread { get; set; }
        public bool HasSurvey { get; set; }
        public int Progress { get; set; }

        public void Advance(float dt, bool lit, bool powered)
        {
            elapsed += dt;
            float previous = Charge;
            float rate = powered ? .5f : lit ? -1 / ActiveSecondsPerPercent : 1 / SleepSecondsPerPercent;
            Charge = Math.Clamp(Charge + rate * dt, Reserve, 100);
            if (previous > 15 && Charge <= 15)
            {
                Record("Hiba", "Alacsony töltés", "Energiatakarékos kijelző. Tedd el a töltéshez.", true);
            }

            if (Running)
            {
                Stopwatch += dt;
            }

            if (Timer > 0)
            {
                Timer = Math.Max(0, Timer - dt);
                if (Timer == 0)
                {
                    Record("Időzítő", "Lejárt az idő", "", true);
                }
            }
        }

        public void Visit(int index, string name)
        {
            if (index >= 0 && index < MaxRooms && !rooms.Contains(index))
            {
                rooms.Add(index);
                Record("Hely", name, "", false, index);
            }
        }

        public void Record(string folder, string title, string detail = "", bool notify = false, int room = -1)
        {
            var entry = new Entry(Seconds, folder, title, detail, room);
            history.Insert(0, entry);
            if (history.Count > MaxHistory)
            {
                history.RemoveAt(MaxHistory);
            }

            if (notify)
            {
                Unread = Math.Min(Unread + 1, MaxHistory);
            }

            Recorded?.Invoke(entry);
        }

        public void Note(string body) => Add("Jegyzet", Limit(body, 24), body, Waypoint);

        public void Add(string folder, string title, string body, int room = -1)
        {
            if (files.Count >= MaxFiles)
            {
                int oldest = files.FindLastIndex(item => !item.Star && item.Folder != "Jegyzet");

                if (oldest < 0)
                {
                    Record("Hiba", "A tárhely megtelt", "Törölj egy jegyzetet.", true);
                    return;
                }

                files.RemoveAt(oldest);
            }

            files.Insert(0, new Entry(Seconds, folder, title, body, room));
            Record(folder, title, body, folder == "Üzenet", room);
        }

        public void Mark(Entry file) => file.Star = !file.Star;
        public void Delete(Entry file) => files.Remove(file);

        public string Save()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(Version);
            writer.Write(Seconds);
            writer.Write(Charge);
            writer.Write(Timer);
            writer.Write(Stopwatch);
            writer.Write(Running);
            writer.Write(Waypoint);
            writer.Write(Unread);
            writer.Write(HasSurvey);
            writer.Write(Progress);
            writer.Write(rooms.Count);
            foreach (int id in rooms)
            {
                writer.Write(id);
            }

            Write(writer, files, MaxFiles);
            Write(writer, history, MaxHistory);
            return Convert.ToBase64String(stream.ToArray());
        }

        public static LatchJournal Load(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxPayload)
            {
                return new LatchJournal();
            }

            try
            {
                using var reader = new BinaryReader(new MemoryStream(Convert.FromBase64String(value)));
                if (reader.ReadInt32() != Version)
                {
                    return new LatchJournal();
                }

                var result = new LatchJournal
                {
                    elapsed = Math.Max(0, reader.ReadInt32()),
                    Charge = Bounded(reader.ReadSingle(), Reserve, 100),
                    Timer = Bounded(reader.ReadSingle(), 0, 3600),
                    Stopwatch = Bounded(reader.ReadSingle(), 0, int.MaxValue),
                    Running = reader.ReadBoolean(),
                    Waypoint = reader.ReadInt32(),
                    Unread = Math.Clamp(reader.ReadInt32(), 0, MaxHistory),
                    HasSurvey = reader.ReadBoolean(),
                    Progress = reader.ReadInt32()
                };
                int count = Count(reader, MaxRooms);
                for (int i = 0; i < count; i++)
                {
                    int id = reader.ReadInt32();
                    if (id >= 0 && id < MaxRooms && !result.rooms.Contains(id))
                    {
                        result.rooms.Add(id);
                    }
                }

                if (!result.rooms.Contains(result.Waypoint))
                {
                    result.Waypoint = -1;
                }

                Read(reader, result.files, MaxFiles);
                Read(reader, result.history, MaxHistory);
                return result;
            }
            catch (Exception error) when (error is IOException or ArgumentException or FormatException or InvalidDataException)
            {
                return new LatchJournal();
            }
        }

        private static float Bounded(float number, float min, float max)
        {
            return number >= min && number <= max ? number : min;
        }

        private static int Count(BinaryReader reader, int max)
        {
            int count = reader.ReadInt32();
            return count >= 0 && count <= max ? count : throw new InvalidDataException();
        }

        private static void Read(BinaryReader reader, List<Entry> list, int max)
        {
            int count = Count(reader, max);
            for (int i = 0; i < count; i++)
            {
                list.Add(new Entry(reader.ReadInt32(), reader.ReadString(), reader.ReadString(),
                    reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean()));
            }
        }

        private static void Write(BinaryWriter writer, List<Entry> list, int max)
        {
            long offset = writer.BaseStream.Position;
            writer.Write(0);
            int count = 0;
            foreach (Entry entry in list)
            {
                if (count >= max || writer.BaseStream.Position > MaxPayload * 3 / 4 - 600)
                {
                    break;
                }

                writer.Write(entry.Time);
                writer.Write(entry.Folder);
                writer.Write(entry.Title);
                writer.Write(entry.Body);
                writer.Write(entry.Room);
                writer.Write(entry.Star);
                count++;
            }

            long end = writer.BaseStream.Position;
            writer.BaseStream.Position = offset;
            writer.Write(count);
            writer.BaseStream.Position = end;
        }

        private static string Limit(string text, int length) => text.Length <= length ? text : text.Substring(0, length);
    }
}
