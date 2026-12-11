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
        private static readonly string[] Verbs =
        {
            "help", "status", "scan", "door", "lift", "link", "net", "ls", "cd", "cat", "open", "clear"
        };

        private void Mail()
        {
            Add("Northline • Szerviz", "AUTOMATA", Online ? "Enter • felmérési kérés küldése" : "Nincs hálózat. A levelek helyben olvashatók.", () =>
            {
                if (!Online)
                {
                    Open("net");
                    return;
                }

                if (!Book.HasSurvey)
                {
                    Book.HasSurvey = true;
                    Book.Add("Kimenő", "Felmérési kérés", "Helyi mérési feladat kérése.", room);
                    Book.Add("Üzenet", "Szerviz • Felmérés", "Rögzíts mérést a szkennerrel. A jelentés az adattárba kerül.", room);
                    Book.Record("Feladat", "Helyszíni jelentés");
                }

                Open("missions");
            });
            foreach (Entry entry in Book.Files)
            {
                if (entry.Folder is "Üzenet" or "Kimenő")
                {
                    Document(entry);
                }
            }
        }

        private void Document(Entry entry)
        {
            Add((entry.Star ? "• " : "") + entry.Title, entry.Stamp + "  /  " + entry.Folder, entry.Body, () => View(entry));
        }

        private void View(Entry item)
        {
            file = item;
            recentFile = item;
            Open("file");
        }

        private void Folder(string name)
        {
            foreach (Entry item in Book.Files)
            {
                if (name == item.Folder)
                {
                    Document(item);
                }
            }
        }

        private void Files()
        {
            Add(filter == "" ? "Összes mappa" : filter, "SZŰRÉS", "Enter • következő mappa", () =>
            {
                filter = filter switch
                {
                    "" => "Mérés",
                    "Mérés" => "Jegyzet",
                    "Jegyzet" => "Üzenet",
                    "Üzenet" => "Kapcsolat",
                    "Kapcsolat" => "Kimenő",
                    _ => ""
                };
            });
            Add(favorites ? "Csak jelöltek" : "Könyvjelzők", "SZŰRÉS", "Enter • váltás", () => favorites = !favorites);
            if (recentFile != null && filter == "" && !favorites)
            {
                Add("Legutóbbi", recentFile.Title, recentFile.Body, () => View(recentFile));
            }

            foreach (Entry item in Book.Files)
            {
                if ((filter == "" || item.Folder == filter) && (!favorites || item.Star))
                {
                    Document(item);
                }
            }
        }

        private void Preview()
        {
            if (file == null)
            {
                LinkTo("files");
                return;
            }

            Add(file.Title, file.Folder + "  /  " + file.Stamp, file.Body, Back);
            Add(file.Star ? "Jelölés törlése" : "Könyvjelző", "HELYI TÁR", file.Body, () => Book.Mark(file));
            if (Known(file.Room))
            {
                Add("Hely a térképen", "CSATOLMÁNY", site.Zones[file.Room].Name, () =>
                {
                    PinRoom(file.Room);
                    Open("map");
                });
            }

            Add(source == null ? "Összekapcsolás" : "Kapcsolat mentése", "ELEMZÉS", source?.Title ?? "Válassz egy másik fájlt is.", () =>
            {
                if (source == null)
                {
                    source = file;
                    Open("intel");
                }
                else if (source != file)
                {
                    Book.Add("Kapcsolat", "Párosítás", source.Title + " + " + file.Title, file.Room);
                    source = null;
                    Open("intel");
                }
                else
                {
                    source = null;
                }
            });
            Add("Törlés", "HELYI TÁR", file.Title, () => Ask("Törlöd a fájlt?", () =>
            {
                Book.Delete(file);
                source = recentFile = file = null;
                Back();
            }));
        }

        private void Intelligence()
        {
            Add("Új jegyzet", "HELYSZÍN", source == null ? "A kijelölt helyet csatoljuk." : "Kapcsolat innen • " + source.Title, Note);
            LinkTo("map");
            foreach (Entry item in Book.Files)
            {
                Document(item);
            }
        }

        private void Search() => Edit("Keresés • app, hely, fájl, napló", value =>
        {
            query = value;
            pages["search"].Focus = 0;
            Open("search");
        });

        private bool Matches(string value) => value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private void Results()
        {
            Add(query, "ÚJ KERESÉS", "Találatok a felfedezett adatok között.", Search);
            foreach (string key in apps)
            {
                if (Matches(pages[key].Title) || Matches(key))
                {
                    LinkTo(key);
                }
            }

            foreach (int id in Book.Rooms)
            {
                if (Known(id) && Matches(site.Zones[id].Name))
                {
                    Add(site.Zones[id].Name, "HELY", "Térképre", () =>
                    {
                        PinRoom(id);
                        Open("map");
                    });
                }
            }

            foreach (Entry item in Book.Files)
            {
                if (Matches(item.Title) || Matches(item.Body))
                {
                    Document(item);
                }
            }

            foreach (Entry entry in Book.History)
            {
                if (Matches(entry.Title) || Matches(entry.Body) || Matches(entry.Folder))
                {
                    LogRow(entry);
                }
            }

            if (rows.Count == 1)
            {
                Add("Nincs találat", "KERESÉS", query, Search);
            }
        }

        private void ShowLog(string category)
        {
            logFilter = category;
            pages["log"].Focus = 0;
            Open("log");
        }

        private void Activity()
        {
            Add(logFilter == "" ? "Minden esemény" : logFilter, "SZŰRÉS", "Enter • kategória   Ins • keresés", () =>
            {
                var folders = new List<string> { "" };
                foreach (Entry entry in Book.History)
                {
                    if (!folders.Contains(entry.Folder))
                    {
                        folders.Add(entry.Folder);
                    }
                }

                logFilter = folders[(folders.IndexOf(logFilter) + 1) % folders.Count];
            });
            foreach (Entry entry in Book.History)
            {
                if (logFilter == "" || entry.Folder == logFilter)
                {
                    LogRow(entry);
                }
            }
        }

        private void LogRow(Entry entry)
        {
            Add(entry.Title, entry.Stamp + "   " + entry.Folder, entry.Body, () =>
            {
                if (Known(entry.Room))
                {
                    PinRoom(entry.Room);
                    Open("map");
                }
                else
                {
                    Open(entry.Folder switch
                    {
                        "Hiba" => "diag",
                        "Hálózat" => "net",
                        "Időzítő" => "tools",
                        "Feladat" => "missions",
                        "Üzenet" => "mail",
                        "Hozzáférés" => "access",
                        _ => "intel"
                    });
                }
            });
        }

        private void Alerts()
        {
            foreach (Entry entry in Book.History)
            {
                if (entry.Folder is "Üzenet" or "Hiba" or "Hálózat" or "Időzítő")
                {
                    LogRow(entry);
                }
            }
        }

        private void Terminal()
        {
            Add("$ " + directory, "ENTER  /  PARANCS", output, () =>
            {
                recall = commands.Count;
                Edit("Tab • kiegészítés    ↑ ↓ • előzmények", Execute);
            });
            Add("help", "ALAPOK", "status  net  scan  link  door  lift\nls  cd  cat  open  clear", () => Execute("help"));
            Add("ls", "ADATTÁR", "cd files   •   ls   •   cat 1\ncd ..   •   cd apps   •   open map", () => Execute("ls"));
            foreach (string line in commands)
            {
                Add(line, "ELŐZMÉNY", "Enter • szerkesztés", () => Edit("Parancs", Execute, line));
            }
        }

        private void Complete(Keyboard keys)
        {
            if (keys.tabKey.wasPressedThisFrame)
            {
                foreach (string key in Verbs)
                {
                    if (key.StartsWith(draft, StringComparison.OrdinalIgnoreCase))
                    {
                        draft = key;
                        break;
                    }
                }

                foreach (string key in apps)
                {
                    if (("open " + key).StartsWith(draft, StringComparison.OrdinalIgnoreCase))
                    {
                        draft = "open " + key;
                        break;
                    }
                }
            }
            else if (keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame)
            {
                recall = Mathf.Clamp(recall + (keys.upArrowKey.wasPressedThisFrame ? -1 : 1), 0, commands.Count);
                draft = recall == commands.Count ? "" : commands[recall];
            }
        }

        private void Execute(string command)
        {
            commands.Add(command);
            if (commands.Count > 16)
            {
                commands.RemoveAt(0);
            }

            pages["term"].Focus = 0;
            string[] parts = command.ToLowerInvariant().Split(new[] { ' ' }, 2);
            string arg = parts.Length == 2 ? parts[1].Trim() : "";
            output = "Ismeretlen parancs • help";
            switch (parts[0])
            {
                case "help":
                    output = "status net scan link door lift\nls cd cat open clear";
                    break;
                case "clear":
                    commands.Clear();
                    output = "";
                    break;
                case "status":
                    output = Reading();
                    break;
                case "net":
                    output = Link + " • " + LiftInfo();
                    break;
                case "scan":
                    Scan();
                    output = toast;
                    break;
                case "link":
                    owner.Tap();
                    output = "Relé • lásd a naplót";
                    break;
                case "door":
                    UseDoor();
                    output = toast;
                    break;
                case "lift":
                    Lift();
                    output = toast;
                    break;
                case "open":
                    output = apps.Contains(arg) ? arg : "Nincs ilyen alkalmazás.";
                    if (apps.Contains(arg))
                    {
                        Open(arg);
                    }

                    break;
                case "cd":
                    if (arg is "/" or ".." or "apps" or "files" or "/apps" or "/files")
                    {
                        directory = arg == ".." ? "/" : "/" + arg.Trim('/');
                        output = directory;
                    }
                    else
                    {
                        output = "Nincs ilyen mappa.";
                    }

                    break;
                case "ls":
                    if (directory == "/files")
                    {
                        output = $"1 – {Book.Files.Count}  /  cat <sorszám>";
                        Open("files");
                    }
                    else
                    {
                        output = directory == "/" ? "apps/    files/" : string.Join("  ", apps);
                    }

                    break;
                case "cat":
                    if (directory == "/files" && int.TryParse(arg, out int index) && index > 0 && index <= Book.Files.Count)
                    {
                        View(Book.Files[index - 1]);
                        output = file.Title;
                    }
                    else
                    {
                        output = "cd files • cat 1";
                    }

                    break;
            }
        }

        private void Note() => Edit("Helyi jegyzet", Book.Note);

        private void Tools()
        {
            Add("Jegyzet", "ADATTÁR", "Új bejegyzés az elemzéshez.", Note);
            Add($"Stopper    {Book.Stopwatch:0.0} s", Book.Running ? "SZÜNET" : "INDÍTÁS", "A háttérben is fut.", () => Book.Running = !Book.Running);
            Add("Stopper nullázása", "IDŐMÉRÉS", "", () => Book.Stopwatch = 0);
            Add($"Időzítő    {Book.Timer:0} s", "BEÁLLÍTÁS", "0 – 3600 másodperc", () => Edit("Időzítő • másodperc", value =>
            {
                if (int.TryParse(value, out int seconds) && seconds >= 0 && seconds <= 3600)
                {
                    Book.Timer = seconds;
                }
                else
                {
                    Tell("Érvénytelen idő");
                }
            }));
            Add($"Iránytű    {Heading:000}°", "ÉSZAK  /  000°", Direction(), () => Open("map"));
        }

        private void Set(string key)
        {
            options.Toggle(key);
            SaveOptions();
        }

        private void SaveOptions()
        {
            if (!options.Save(player.Preferences.ProfileDirectory))
            {
                Book.Record("Hiba", "Sikertelen mentés", "Beállítások", true);
            }

            dirty = true;
        }

        private void Option(string key, string label, string value)
        {
            Add(label, "BEÁLLÍTÁS", value + "\nEnter • váltás", () => Set(key));
        }

        private static string OnOff(bool value) => value ? "Be" : "Ki";

        private void Quick()
        {
            Option("light", "Fényerő", options.Brightness + "%");
            Option("sound", "Hangerő", options.Volume + "%");
            Option("radio", "Rádió", OnOff(options.Radio));
            Option("silent", "Ne zavarjanak", OnOff(options.Quiet));
            if (page == "quick")
            {
                LinkTo("settings");
            }
        }

        private void Settings()
        {
            Quick();
            Option("theme", "Nagy kontraszt", OnOff(HighContrast));
            Option("scale", "Nagy betűk", OnOff(options.Large));
            Option("motion", "Kevesebb mozgás", OnOff(Still));
            for (int i = 0; i < options.Pins.Length; i++)
            {
                int slot = i;
                Add($"F{i + 5}   {Dock(i)}", "DOKK", "Alkalmazás cseréje", () =>
                {
                    pin = slot;
                    Open("pin");
                });
            }

            LinkTo("diag");
            LinkTo("help");
            Add("Zárolás", "LATCH-07", "Enter • feloldás", () =>
            {
                lastPage = "home";
                locked = true;
            });
            Add("Alaphelyzet", "BEÁLLÍTÁSOK", "A feljegyzések megmaradnak.", () => Ask("Visszaállítod a beállításokat?", () =>
            {
                options = new LatchOptions();
                SaveOptions();
            }));
            Add("Kikapcsolás", "LATCH-07", "A következő indításkor zárolva.", () => Ask("Kikapcsolod a kijelzőt?", () =>
            {
                locked = true;
                owner.Cancel();
            }));
        }

        private void Pins()
        {
            foreach (string key in apps)
            {
                Add(pages[key].Title, $"F{pin + 5}", Description(key), () =>
                {
                    options.Pins[pin] = key;
                    SaveOptions();
                    Back();
                });
            }
        }

        private void Help()
        {
            Add("Navigáció", "KEZELÉS", "Nyilak / görgő • kijelölés\nEnter / bal klikk • indítás\nBackspace / jobb klikk • vissza");
            Add("Alkalmazások", "VÁLTÁS", "Tab • lista   Shift+Tab • váltó\nHome • kezdőlap\nF5 – F7 • dokk");
            Add("Rendszer", "GYORSGOMBOK", "F1 • gyorspanel\nEnd • értesítések\nInsert • keresés");
            Add("Kijelző", "BEVITEL", "Szöveg • Enter ment, Esc elvet.\nA játék közben is fut.");
        }
    }
}
