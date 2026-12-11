using System;
using System.Collections.Generic;
using NetRunner.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NetRunner.Player
{
    /// <summary>Session lifetime of LATCH. Views detach on sleep. Only the player's run owns the data.</summary>
    public sealed partial class LatchWorkspace : IDisposable
    {
        internal sealed class Row
        {
            public Row(string label, string hint, string detail, Action action)
            {
                Label = label;
                Hint = hint;
                Detail = detail;
                Action = action;
            }

            public string Label { get; }
            public string Hint { get; }
            public string Detail { get; }
            public Action Action { get; }
        }

        private sealed class Page
        {
            public Page(string title, string code, Action build)
            {
                Title = title;
                Code = code;
                Build = build;
            }

            public string Title { get; }
            public string Code { get; }
            public Action Build { get; }
            public int Focus { get; set; }
        }

        private const float SampleSeconds = .25f;
        private const int BackLimit = 12;
        private const int MaxInput = 96;
        private const float RelayRange = 48;
        private const float CampusRange = 74;
        private readonly LatchViewmodel owner;
        private readonly FirstPersonController player;
        private readonly SecurityCctv cameras;
        private readonly ILatchSite site;
        private readonly LatchServices services;
        private readonly Dictionary<string, Page> pages = new Dictionary<string, Page>();
        private readonly List<string> apps = new List<string>();
        private readonly List<string> back = new List<string>();
        private readonly List<string> recent = new List<string>();
        private readonly List<Row> rows = new List<Row>();
        private readonly LatchDisplay display = new LatchDisplay();
        private readonly List<Vector3> trail = new List<Vector3>();
        private readonly Dictionary<int, RenderTexture> stills = new Dictionary<int, RenderTexture>();
        private readonly AudioSource sound;
        private readonly AudioClip tick;
        private LatchOptions options;
        private string page = "home";
        private string lastPage = "home";
        private string toast;
        private float toastUntil;
        private float sampleAt;
        private float lastEvent;
        private float signal;
        private string visibleStatus;
        private int room = -1;
        private int floor = 1;
        private bool dirty = true;
        private bool locked = true;
        private Keyboard typing;
        private string draft = "";
        private string editTitle;
        private Action<string> submit;
        private Action confirm;
        private string question;

        internal LatchWorkspace(LatchViewmodel owner, FirstPersonController player, SecurityCctv cameras,
            ILatchSite site, string data)
        {
            this.owner = owner;
            this.player = player;
            this.cameras = cameras;
            this.site = site;
            Book = LatchJournal.Load(data);
            services = new LatchServices(Book);
            options = LatchOptions.Read(player.Preferences.ProfileDirectory);
            RegisterApps();
            sound = player.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            tick = CreateTick();
            Book.Recorded += OnRecorded;
        }

        public LatchJournal Book { get; }
        public string Current => locked ? "lock" : page;
        public bool Typing => submit != null;
        public bool Magnified { get; private set; }
        public bool Showing => display.Visible;
        internal ILatchSite Site => site;
        internal IReadOnlyList<Vector3> Trail => trail;
        internal RenderTexture StillAt(int index) => stills.TryGetValue(index, out RenderTexture image) ? image : null;
        internal LatchOptions Options => options;
        internal IReadOnlyList<Row> Rows => rows;
        internal int Focus => pages[page].Focus;
        internal string Title => pages[page].Title;
        internal string Code => pages[page].Code;
        internal int Floor => floor;
        internal int Room => room;
        internal Vector3 Position => player.transform.position;
        internal float Heading => player.transform.eulerAngles.y;
        internal bool Online => options.Radio && services.Connected;
        internal string Link => Online ? $"{signal:P0}" : services.Connecting ? "KAPCS." : "HELYI";
        internal bool HighContrast => options.Contrast || player.Preferences.Active.UseHighContrast;
        internal bool Still => options.Still || player.Preferences.Active.ReduceMotion;
        internal string Toast => Time.time < toastUntil ? toast : null;
        internal string Location => Known(room) ? site.Zones[room].Name : "Northline";
        internal string Input => Typing ? draft : null;
        internal string EditTitle => editTitle;
        internal string Question => question;
        internal string Dock(int slot) => pages.TryGetValue(options.Pins[slot], out Page app) ? app.Title : "—";

        public void Dispose()
        {
            Sleep();
            Book.Recorded -= OnRecorded;
            foreach (RenderTexture picture in stills.Values)
            {
                picture.Release();
                UnityEngine.Object.Destroy(picture);
            }
            UnityEngine.Object.Destroy(tick);
            UnityEngine.Object.Destroy(sound);
        }

        internal void CaptureFeed()
        {
            if (!cameras || !cameras.Watching || !cameras.Surface || !cameras.Available(cameras.Selected))
            {
                return;
            }

            int channel = cameras.Selected;
            if (!stills.TryGetValue(channel, out RenderTexture image))
            {
                image = new RenderTexture(288, 144, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                stills.Add(channel, image);
            }

            Graphics.Blit(cameras.Surface, image);
            Book.Record("CCTV", cameras.Label, "Kép a kamerarácson az aktuális munkamenet végéig.");
        }

        internal void Wake(LatchScreen screen)
        {
            display.Attach(screen.Desktop);
            dirty = true;
            Refresh();
        }

        internal void Sleep()
        {
            display.Detach();
            StopTyping();
            confirm = null;
            question = null;
        }

        internal void Step(float dt)
        {
            bool lit = display.Visible;
            Book.Advance(dt, owner.Active, (owner.Active || Book.Charge < 100) && site.Linked
                && site.RelayDistance <= HospitalInteraction.Reach);
            if (Time.time >= sampleAt)
            {
                float interval = Time.time - lastEvent;
                lastEvent = Time.time;
                sampleAt = Time.time + SampleSeconds;
                Survey(interval);
                if (lit)
                {
                    string status = $"{floor} {Link} {Book.Unread} {Book.Charge:0} {Toast}";
                    dirty |= visibleStatus != status || locked || page is "home" or "map" or "scan" or "env"
                        or "tools" or "access" or "diag" or "net" or "cctv";
                    visibleStatus = status;
                }
            }

            if (lit)
            {
                if (dirty)
                {
                    Refresh();
                }

                display.Animate(Still);
            }
        }

        private void Survey(float dt)
        {
            floor = Mathf.Clamp(RoomPlan.FloorAt(Position.y, StairRules.FloorHeight), 1, site.Highest + 1);
            if (player.IsGrounded && (trail.Count == 0 || (trail[trail.Count - 1] - Position).sqrMagnitude >= 1))
            {
                if (trail.Count >= 256)
                {
                    trail.RemoveAt(0);
                }

                trail.Add(Position);
            }

            room = site.At(Position);
            if (room >= 0 && site.Zones[room].Floor == floor && player.IsGrounded)
            {
                if (!Known(room))
                {
                    Book.Visit(room, site.Zones[room].Name);
                }
            }
            else
            {
                room = -1;
            }

            float local = site.Linked ? 1 - site.RelayDistance / RelayRange : 0;
            float campus = owner.CctvAvailable ? 1 - new Vector2(Position.x, Position.z).magnitude / CampusRange : 0;
            signal = Mathf.Clamp01(Mathf.Max(local, campus));
            services.Tick(dt, signal, options.Radio, site.Linked, owner.CctvAvailable, site.Highest,
                room >= 0 && site.Zones[room].Name == "Final Research Lab");
        }

        private void OnRecorded(LatchJournal.Entry entry)
        {
            dirty = true;
            if ((entry.Folder is "Üzenet" or "Időzítő" or "Hiba") && !options.Quiet)
            {
                Tell(entry.Title);
                Play(1.35f);
            }
        }

        private void Tell(string value)
        {
            toast = value;
            toastUntil = Time.time + 2.4f;
            dirty = true;
        }

        private void Register(string key, string title, string code, Action render, bool app = true)
        {
            pages.Add(key, new Page(title, code, render));
            if (app)
            {
                apps.Add(key);
            }
        }

        private void Add(string label, string hint, string detail, Action action = null)
        {
            rows.Add(new Row(label, hint, detail, action));
        }

        private void LinkTo(string key, string detail = null)
        {
            Page app = pages[key];
            Add(app.Title, app.Code, detail ?? Description(key), () => Open(key));
        }

        private void Refresh()
        {
            dirty = false;
            rows.Clear();
            if (!locked)
            {
                pages[page].Build();
            }

            if (rows.Count == 0)
            {
                Add("Nincs adat", "HELYI TÁR", "Folytasd a felderítést.");
            }

            pages[page].Focus = Mathf.Clamp(Focus, 0, rows.Count - 1);
            display.Draw(this);
        }

        private void Open(string key, bool remember = true)
        {
            if (!pages.ContainsKey(key))
            {
                Tell("Nincs ilyen alkalmazás");
                return;
            }

            if (page == key && remember)
            {
                pages[key].Focus = 0;
            }

            if (page != key && remember)
            {
                if (back.Count == BackLimit)
                {
                    back.RemoveAt(0);
                }

                back.Add(page);
            }

            page = key;
            if (apps.Contains(key))
            {
                recent.Remove(key);
                recent.Insert(0, key);
                Book.Record("Alkalmazás", Title);
            }

            if (key == "alerts")
            {
                Book.Unread = 0;
            }

            if (key == "map" && mapFloor == 0)
            {
                mapFloor = floor;
                pan = new Vector2(Position.x, Position.z);
            }

            display.Transition();
            dirty = true;
        }

        private void Back()
        {
            if (back.Count == 0)
            {
                Open("home", false);
                return;
            }

            string previous = back[back.Count - 1];
            back.RemoveAt(back.Count - 1);
            Open(previous, false);
        }

        private void Ask(string title, Action yes)
        {
            question = title;
            confirm = yes;
            dirty = true;
        }

        internal bool Read(Keyboard keys)
        {
            if (!display.Visible)
            {
                return false;
            }

            bool enter = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame
                || Mouse.current?.leftButton.wasPressedThisFrame == true;
            bool cancel = keys.backspaceKey.wasPressedThisFrame || Mouse.current?.rightButton.wasPressedThisFrame == true;
            if (Typing)
            {
                ReadEditor(keys, enter);
                return true;
            }

            if (confirm != null)
            {
                if (enter || cancel || keys.escapeKey.wasPressedThisFrame)
                {
                    Action answer = confirm;
                    question = null;
                    confirm = null;
                    if (enter)
                    {
                        answer();
                    }

                    dirty = true;
                }

                return true;
            }

            if (keys.pageUpKey.wasPressedThisFrame)
            {
                Magnified = !Magnified;
                return true;
            }

            if (locked)
            {
                if (enter)
                {
                    locked = false;
                    Open(lastPage, false);
                    Play(1);
                }

                return enter;
            }

            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (keys.homeKey.wasPressedThisFrame)
            {
                Open("home");
            }
            else if (keys.tabKey.wasPressedThisFrame)
            {
                Open(keys.shiftKey.isPressed ? "recent" : "apps");
            }
            else if (keys.f1Key.wasPressedThisFrame)
            {
                Open("quick");
            }
            else if (keys.endKey.wasPressedThisFrame)
            {
                Open("alerts");
            }
            else if (keys.insertKey.wasPressedThisFrame)
            {
                Search();
            }
            else if (keys.f5Key.wasPressedThisFrame || keys.f6Key.wasPressedThisFrame || keys.f7Key.wasPressedThisFrame)
            {
                Open(options.Pins[keys.f5Key.wasPressedThisFrame ? 0 : keys.f6Key.wasPressedThisFrame ? 1 : 2]);
            }
            else if (cancel)
            {
                Back();
            }
            else if (enter)
            {
                rows[Focus].Action?.Invoke();
            }
            else if (page == "map" && ReadMap(keys))
            {
                dirty = true;
            }
            else if (keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || scroll != 0
                || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
            {
                int step = keys.upArrowKey.wasPressedThisFrame || scroll > 0 ? -1 :
                    keys.leftArrowKey.wasPressedThisFrame ? -4 : keys.rightArrowKey.wasPressedThisFrame ? 4 : 1;
                pages[page].Focus = (Focus + step + rows.Count * 4) % rows.Count;
                dirty = true;
            }
            else
            {
                return false;
            }

            dirty = true;
            Play(enter ? 1 : .75f);
            return true;
        }

        private void Edit(string title, Action<string> save, string value = "")
        {
            typing = Keyboard.current;
            if (typing == null)
            {
                Tell("Nincs billentyűzet");
                return;
            }

            editTitle = title;
            draft = value;
            submit = save;
            typing.onTextInput += OnCharacter;
            dirty = true;
        }

        private void OnCharacter(char c)
        {
            if (!char.IsControl(c) && !char.IsSurrogate(c) && draft.Length < MaxInput)
            {
                draft += c;
                dirty = true;
            }
        }

        private void StopTyping()
        {
            if (typing != null)
            {
                typing.onTextInput -= OnCharacter;
            }

            typing = null;
            submit = null;
            dirty = true;
        }

        private void ReadEditor(Keyboard keys, bool enter)
        {
            if (keys.escapeKey.wasPressedThisFrame || Mouse.current?.rightButton.wasPressedThisFrame == true)
            {
                StopTyping();
            }
            else if (enter)
            {
                Action<string> save = submit;
                StopTyping();
                if (draft.Trim().Length > 0)
                {
                    save(draft.Trim());
                }
            }
            else if (keys.backspaceKey.wasPressedThisFrame && draft.Length > 0)
            {
                draft = draft.Substring(0, draft.Length - 1);
            }
            else if (page == "term")
            {
                Complete(keys);
            }

            dirty = true;
        }

        private void Play(float pitch)
        {
            if (options.Volume > 0 && sound && sound.isActiveAndEnabled)
            {
                sound.pitch = pitch;
                sound.PlayOneShot(tick, options.Volume * .001f * player.Preferences.Active.Effects * player.Preferences.Active.Master);
            }
        }

        private static AudioClip CreateTick()
        {
            const int rate = 22050;
            var samples = new float[rate / 16];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Mathf.Sin(2 * Mathf.PI * 840 * i / rate) * Mathf.Exp(-6f * i / samples.Length);
            }

            AudioClip clip = AudioClip.Create("LATCH tactile", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
