using System;

namespace NetRunner.Core
{
    /// <summary>Northline dispatch and local telemetry. CCTV retains its independent reception grant.</summary>
    public sealed class LatchServices
    {
        private const float AssociationSeconds = 1.2f;
        private const int Welcome = 1;
        private const int Reception = 2;
        private const int Relay = 4;
        private const int FirstAscent = 8;
        private const int Lab = 64;
        private readonly LatchJournal book;
        private float association;

        public LatchServices(LatchJournal journal)
        {
            book = journal;
        }

        public bool Connected { get; private set; }
        public bool Connecting => association > 0 && !Connected;
        public bool LabVisited => (book.Progress & Lab) != 0;

        public static int Goal(bool cctv, int highest) => !cctv ? 0 : highest < StairRules.TopFloor ? 1 : 2;

        public static string Objective(int goal)
        {
            return goal switch
            {
                0 => "Törd fel a CCTV-kamerákat",
                1 => "Juss fel az emeletre",
                _ => "Derítsd fel a kutatást"
            };
        }

        public void Tick(float dt, float carrier, bool radio, bool relay, bool cctv, int highest, bool lab)
        {
            Send(Welcome, "Northline • Karantén", "A belépés szünetel. A biztonsági terminál a recepciós pult mögött van.");
            if (relay)
            {
                Send(Relay, "Relé • Kapcsolat kész", "A szervizcsatorna elérhető. A hálózaton keresztül hívható a nyugati lift.");
            }

            if (cctv)
            {
                Send(Reception, "Recepció • CCTV", "A kamerák elérhetők. A lépcsőn elért szintek megnyílnak a liftben.");
            }

            for (int level = 1; level <= highest; level++)
            {
                int flag = FirstAscent << (level - 1);
                // Avoid formatting one message per unlocked floor on every idle survey.
                if ((book.Progress & flag) != 0)
                {
                    continue;
                }

                Send(flag, $"Lift • L{level + 1} aktív",
                    level == StairRules.TopFloor ? "Elérted a kutatási szintet." : "Új megálló a nyugati liftben.");
            }

            if (lab)
            {
                Send(Lab, "Felmérés • Labor", "A végső labor helyét rögzítetted a térképen.");
            }

            association = radio && carrier > 0 && (relay || cctv) ? association + dt : 0;
            bool next = association >= AssociationSeconds;
            if (next != Connected)
            {
                Connected = next;
                book.Record("Hálózat", next ? "Northline • online" : "Kapcsolat megszakadt", "", !next);
            }
        }

        private void Send(int flag, string title, string body)
        {
            if ((book.Progress & flag) != 0)
            {
                return;
            }

            book.Progress |= flag;
            book.Add("Üzenet", title, body);
            book.Record("Feladat", title);
        }
    }
}
