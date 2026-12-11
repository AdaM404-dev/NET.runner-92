using System;
using System.Collections.Generic;
using NetRunner.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Entry = NetRunner.Core.LatchJournal.Entry;

namespace NetRunner.Player
{
    public sealed partial class LatchWorkspace
    {
        private readonly Dictionary<string, string> descriptions = new Dictionary<string, string>();
        private int pin;
        private int mapFloor;
        internal string MapHint => Known(MapTarget) ? Direction().Replace("\n", " • ") : $"X {Position.x:0}   Z {Position.z:0}    /    {Heading:000}°";
        internal bool ObjectiveRoom(ILatchSite.Zone zone)
        {
            if (Objective == 0)
            {
                return zone.Name == "Reception Hall";
            }

            if (Objective == 1)
            {
                return zone.Floor == site.Highest + 1 &&
                    zone.Name == (StairRules.CoreForLeg(site.Highest) < 0 ? "West Stair" : "East Stair");
            }

            return zone.Name == "Final Research Lab";
        }
        private float zoom = 1;
        private Vector2 pan;
        private string query = "";
        private string filter = "";
        private string logFilter = "";
        private Entry file;
        private Entry source;
        private Entry recentFile;
        private bool favorites;
        private string output = "help • parancslista";
        private string directory = "/";
        private readonly List<string> commands = new List<string>();
        private int recall;

        internal int MapFloor => mapFloor;
        internal float Zoom => zoom;
        internal Vector2 Pan => pan;
        internal int Objective => LatchServices.Goal(owner.CctvAvailable, site.Highest);
        internal int MapTarget => Book.Waypoint;
        internal string Goal => LatchServices.Objective(Objective);
        internal string RelayHint => site.TargetName == "Szervizrelé"
            ? player.Preferences.Label(GameAction.Interact) + "  Relé"
            : player.Preferences.Label(GameAction.Tablet) + "  Elrakás";

        internal string GoalLabel => Objective switch
        {
            0 => "Recepció  /  CCTV",
            1 => "Feljutás   L" + (site.Highest + 2),
            _ => "Kutatás  /  L4"
        };

        private void RegisterApps()
        {
            App("home", "Központ", "01", "A művelet és a helyi rendszerek állapota.", Dashboard);
            App("missions", "Feladatok", "02", "Fő célok, mellékfeladatok és előzmények.", Missions);
            App("map", "Térkép", "03", "Bejárt helyiségek, útvonal és célpont.", Map);
            App("scan", "Szkenner", "04", "Irányítsd a nézetet egy eszközre.", Scanner);
            App("net", "Hálózat", "05", "Helyi kapcsolatok és szolgáltatások.", Network);
            App("access", "Beléptetés", "06", "Ajtó, lift és jogosultságok.", Access);
            App("term", "Terminál", "07", "Helyi parancsok és az adattár.", Terminal);
            App("cctv", "Kamerák", "08", "Élő képek a recepciós engedéllyel.", Surveillance);
            App("mail", "Üzenetek", "09", "A Northline automatikus üzenetei.", Mail);
            App("files", "Fájlok", "10", "Helyi naplók és könyvjelzők.", Files);
            App("intel", "Elemzés", "11", "Kapcsold össze a bejegyzéseket.", Intelligence);
            App("kit", "Felszerelés", "12", "Aktív eszközök és digitális kulcsok.", Kit);
            App("diag", "Diagnosztika", "13", "Kijelző, érzékelők, hibák.", Diagnostics);
            App("env", "Környezet", "14", "Helyi infrastruktúra és mozgás.", EnvironmentPage);
            App("tools", "Eszközök", "15", "Jegyzet, iránytű, stopper és időzítő.", Tools);
            App("settings", "Beállítások", "16", "Kijelző, hang, értesítések és dokk.", Settings);
            App("log", "Napló", "17", "Időrend, műveletek és hibák.", Activity);
            Register("apps", "Alkalmazások", "OS", () => ListApps(apps), false);
            Register("recent", "Legutóbbiak", "OS", () => ListApps(recent), false);
            Register("alerts", "Értesítések", "OS", Alerts, false);
            Register("quick", "Gyorspanel", "OS", Quick, false);
            Register("search", "Keresés", "OS", Results, false);
            Register("file", "Adatlap", "OS", Preview, false);
            Register("pin", "Dokk", "OS", Pins, false);
            Register("help", "Kezelés", "OS", Help, false);
        }

        private void App(string key, string title, string code, string description, Action build)
        {
            descriptions[key] = description;
            Register(key, title, code, build);
        }

        private string Description(string key) => descriptions.TryGetValue(key, out string value) ? value : "Enter • megnyitás";

        private void ListApps(List<string> list)
        {
            foreach (string key in list)
            {
                LinkTo(key);
            }
        }

        private void Dashboard()
        {
            Add(GoalLabel, "AKTÍV CÉL", Goal + "\n" + Guidance(), () => Open("missions"));
            Add(Location, $"L{floor}  /  {Heading:000}°", Direction(), () => Open("map"));
            Add(site.TargetName ?? "Közeli eszközök", site.DoorStatus ?? "SZKENNER",
                "Célozz a nézet közepével. Enter • vizsgálat", () => Open("scan"));
            Add($"Értesítések   {Book.Unread}", "BEÉRKEZETT", Latest(), () => Open("alerts"));
            LinkTo("net");
            LinkTo("apps");
            LinkTo("help");
        }

        private string Latest()
        {
            foreach (Entry entry in Book.History)
            {
                if (entry.Folder != "Alkalmazás")
                {
                    return entry.Title + "\n" + entry.Body;
                }
            }

            return "Nincs új esemény.";
        }

        private string Guidance()
        {
            if (Objective == 0)
            {
                return "A terminált a recepciós pult mögött találod.";
            }

            if (Objective == 1)
            {
                string side = StairRules.CoreForLeg(site.Highest) < 0 ? "nyugati" : "keleti";
                return $"L{site.Highest + 1} • A {side} lépcsőn juthatsz tovább. A lift csak visszaútra használható.";
            }

            return services.LabVisited ? "A labor helyét rögzítetted." : "L4 • Vizsgáld át a kutatási részleget.";
        }

        private void Missions()
        {
            Add(GoalLabel, "FŐ FELADAT", Goal + "\n" + Guidance(), () => Open("map"));
            Add("Recepció", owner.CctvAvailable ? "KÉSZ" : "ENGEDÉLY SZÜKSÉGES", "Kameraengedély a pult terminálján.", () => Open("cctv"));
            Add($"Szintek   {site.Highest + 1} / 4", site.Highest == 3 ? "KÉSZ" : "FELJUTÁS", "A nyugati lift csak elért szintre visz.", () => Open("access"));
            Add("Szervizrelé", site.Linked ? "KÉSZ" : "MELLÉKFELADAT", "Emeld fel a készüléket a relére célozva, majd koppints a kijelzőre.", () => Open("net"));
            if (Book.HasSurvey)
            {
                Add("Helyszíni jelentés", HasScan() ? "KÉSZ" : "MELLÉKFELADAT", "Rögzíts egy helyi mérést a szkennerrel.", () => Open("scan"));
            }

            Add("Előzmények", "NAPLÓ", "Feladatok időrendben.", () => ShowLog("Feladat"));
            LinkTo("mail");
        }

        private bool Known(int id)
        {
            if (id < 0 || id >= site.Zones.Count || site.Zones[id].Floor > site.Highest + 1)
            {
                return false;
            }

            foreach (int visited in Book.Rooms)
            {
                if (visited == id)
                {
                    return true;
                }
            }

            return false;
        }

        private string Direction()
        {
            if (!Known(MapTarget))
            {
                return "Jelölj ki egy bejárt helyiséget a térképen.";
            }

            ILatchSite.Zone zone = site.Zones[MapTarget];
            if (zone.Floor != floor)
            {
                return $"L{zone.Floor} • {zone.Name}\nVálts szintet a lifttel.";
            }

            Vector2 delta = zone.Tiles[0].center - new Vector2(Position.x, Position.z);
            float bearing = Mathf.Repeat(Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 360);
            return $"{zone.Name}\n{delta.magnitude:0} m  /  {bearing:000}°";
        }

        private void Map()
        {
            Add($"L{mapFloor}   /   {zoom:0.0}×", "SZINT  /  ENTER", "← → zoom   Shift + nyilak • mozgatás", () =>
            {
                mapFloor = mapFloor % (site.Highest + 1) + 1;
                pan = Vector2.zero;
            });
            Add("Középre", "SAJÁT HELY", Direction(), () =>
            {
                mapFloor = floor;
                pan = new Vector2(Position.x, Position.z);
            });
            Add("Cél törlése", "ÚTJELZŐ", Direction(), () => Book.Waypoint = -1);
            foreach (int id in Book.Rooms)
            {
                if (Known(id) && site.Zones[id].Floor == mapFloor)
                {
                    Add((id == MapTarget ? "• " : "") + site.Zones[id].Name, "CÉLPONT", "", () => PinRoom(id));
                }
            }
        }

        private void PinRoom(int id)
        {
            if (Known(id))
            {
                Book.Waypoint = id;
                mapFloor = site.Zones[id].Floor;
                pan = site.Zones[id].Tiles[0].center;
                Tell("Útjelző • " + site.Zones[id].Name);
            }
        }

        private bool ReadMap(Keyboard keys)
        {
            int dx = (keys.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            int dy = (keys.upArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.downArrowKey.wasPressedThisFrame ? 1 : 0);
            if (keys.shiftKey.isPressed && (dx != 0 || dy != 0))
            {
                pan = Vector2.ClampMagnitude(pan + new Vector2(dx, dy) * (8 / zoom), 120);
                return true;
            }

            zoom = Mathf.Clamp(zoom + dx * .5f, .5f, 4);
            return dx != 0;
        }

        private void Scanner()
        {
            Add(site.TargetName ?? "Helyszín mérése", "RÖGZÍTÉS", Reading(), Scan);
            LinkTo("access");
            LinkTo("net");
            Folder("Mérés");
        }

        private string Reading() => $"L{floor} • {Location}\n{site.DoorStatus ?? site.TargetName ?? "Helyi jel"}   {signal:P0}\n{Heading:000}°  /  {Position.y:0.0} m";

        private void Scan()
        {
            Book.Add("Mérés", site.TargetName ?? Location, Reading(), room);
            Tell(Book.Files.Count > 0 && Book.Files[0].Body == Reading() ? "Mérés mentve" : "A tárhely megtelt");
        }

        private bool HasScan()
        {
            foreach (Entry item in Book.Files)
            {
                if (item.Folder == "Mérés")
                {
                    return true;
                }
            }

            return false;
        }

        private void Network()
        {
            Add("Northline", Link, site.Linked || owner.CctvAvailable ? $"Helyi jel  {signal:P0}\nLATCH → Northline → szolgáltatások" : "Csatlakoztasd a relét vagy szerezd meg a kameraengedélyt.", () => Set("radio"));
            Add("Szervizrelé", site.Linked ? "AKTÍV" : "NINCS KAPCSOLAT", "A relé a déli átkelőnél található.", () => Open("access"));
            Add("Recepció", owner.CctvAvailable ? "CCTV" : "ZÁROLVA", "Önálló zárt láncú hálózat.", () => Open("cctv"));
            Add("Kapcsolati napló", "ELŐZMÉNYEK", "Csatlakozások és jelvesztés.", () => ShowLog("Hálózat"));
            Folder("Mérés");
        }

        private void Access()
        {
            Add(site.DoorStatus ?? "Ajtó keresése", "HELYI VEZÉRLÉS", site.DoorStatus == null ?
                "Célozz egy elérhető ajtóra." : site.TargetName + "\nEnter • művelet", UseDoor);
            Add($"Lift hívása   L{floor}", "TÁVVEZÉRLÉS", LiftInfo(), Lift);
            Add($"Jogosultság   L1 – L{site.Highest + 1}", "NYUGATI LIFT", "A lépcsőn elért szintek.", () => Open("map"));
            LinkTo("kit");
            Add("Hozzáférési napló", "ELŐZMÉNYEK", "", () => ShowLog("Hozzáférés"));
        }

        private string LiftInfo() => site.LiftFloor < 0 ? "Nincs adat" :
            $"L{site.LiftFloor + 1} • {(site.LiftBusy ? "Foglalt" : "Készenlét")}\nA híváshoz aktív relé és hálózat kell.";

        private void UseDoor() => Report(site.UseDoor() ? "Ajtó • parancs elfogadva" : "Ajtó • nem elérhető");

        private void Lift()
        {
            Report(Online && site.Linked && site.CallLift(floor - 1) ? "Lift • hívás elfogadva" : "Lift • hívás elutasítva");
        }

        private void Report(string result)
        {
            Book.Record("Hozzáférés", result, Location);
            Tell(result);
        }

        private void Surveillance()
        {
            if (!owner.CctvAvailable || !cameras || cameras.Count == 0)
            {
                Add("CCTV zárolva", "RECEPCIÓ", "Oldd meg a recepciós terminál feladatát.", () => Open("missions"));
                return;
            }

            for (int i = 0; i < cameras.Count; i++)
            {
                int channel = i;
                Add(LatchScreen.ChannelName(cameras.Channel(i)), $"CAM {i + 1:00}", cameras.Available(i) ? "Közvetlen kapcsolat\n15 kép/mp • Enter" : "Nincs jel", () =>
                {
                    if (cameras.Available(channel))
                    {
                        cameras.Select(channel);
                        owner.ToggleCctv();
                    }
                });
            }
        }

        private void Kit()
        {
            Add("LATCH-07", "BAL ALKAR", $"Töltés  {Book.Charge:0}%\nKijelző • 150 × 76 mm", () => Open("diag"));
            LinkTo("scan");
            if (owner.CctvAvailable)
            {
                LinkTo("cctv", "Recepciós kameraengedély • aktív");
            }

            if (site.Linked)
            {
                LinkTo("access", "Szervizrelé • aktív");
            }
        }

        private void EnvironmentPage()
        {
            Add(Location, "HELYZET", Reading(), () => Open("map"));
            Add("Nyugati lift", "ÁLLAPOT", LiftInfo(), () => Open("access"));
            Add("Szervizrelé", "TÁPELLÁTÁS", site.Linked ? $"Online • {site.RelayDistance:0.0} m" : "Nincs kapcsolat", () => Open("net"));
            Add("Helyi mérés", "NORTHLINE", "Mérés mentése a fájlok közé.", Scan);
        }

        private void Diagnostics()
        {
            Add("LATCH-07   /   OS 1.0", "RENDSZER", $"Töltés  {Book.Charge:0}%\nFájlok  {Book.Files.Count} / 32\nKijelző  640 × 324");
            Add("Pozíció", "ÉRZÉKELŐ", $"X {Position.x:0.0}   Z {Position.z:0.0}\n{Heading:000}°  /  L{floor}", () => Open("map"));
            Add("Rádió újraindítása", Link, "Kapcsolat bontása, majd újrakeresés.", () =>
            {
                services.Tick(0, 0, false, site.Linked, owner.CctvAvailable, site.Highest, false);
                if (!options.Radio)
                {
                    Set("radio");
                }
            });
            Add("Hibanapló", "ESEMÉNYEK", "Hibák és figyelmeztetések.", () => ShowLog("Hiba"));
            LinkTo("settings");
        }
    }
}
