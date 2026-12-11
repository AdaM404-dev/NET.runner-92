using System;
using UnityEngine;
using UnityEngine.UIElements;
using static NetRunner.Player.LatchScreen;

namespace NetRunner.Player
{
    /// <summary>A retained, four-row controller layout at the physical panel's native resolution.</summary>
    internal sealed class LatchDisplay
    {
        private const int Slots = 4;
        private const float FadeSeconds = .14f;
        private static readonly Color Ink = new Color(.035f, .075f, .10f);
        private static readonly Color Card = new Color(.09f, .157f, .184f);
        private static readonly Color Paper = new Color(.92f, .96f, .94f);
        private static readonly Color Slate = new Color(.66f, .76f, .78f);
        private static readonly Color Mint = new Color(.54f, .91f, .82f);
        private static readonly Color Gold = new Color(1f, .76f, .42f);
        private readonly VisualElement[] cells = new VisualElement[Slots];
        private readonly Label[] names = new Label[Slots];
        private readonly Label[] badges = new Label[Slots];
        private readonly VisualElement[] tiles = new VisualElement[6];
        private readonly LatchGlyph[] symbols = new LatchGlyph[6];
        private readonly Label[] captions = new Label[6];
        private readonly Image[] photos = new Image[6];
        private LatchGlyph glyph;
        private VisualElement grid;
        private VisualElement root;
        private VisualElement body;
        private VisualElement card;
        private VisualElement map;
        private VisualElement cover;
        private VisualElement dimmer;
        private Label status;
        private Label title;
        private Label counter;
        private Label hint;
        private Label detail;
        private Label action;
        private Label dock;
        private Label keys;
        private Label eyebrow;
        private Label banner;
        private Label message;
        private Label prompt;
        private LatchWorkspace device;
        private float transitionAt;

        public bool Visible { get; private set; }

        public void Attach(VisualElement panel)
        {
            if (panel == null)
            {
                return;
            }

            Visible = true;
            panel.style.display = DisplayStyle.Flex;
            if (root == panel)
            {
                return;
            }

            root = panel;
            root.Clear();
            root.style.overflow = Overflow.Hidden;
            VisualElement bar = Box(root, 0, 0, 640, 34, Ink);
            Box(bar, 16, 9, 5, 16, Mint);
            Box(bar, 24, 9, 5, 11, Mint);
            Box(bar, 32, 9, 5, 6, Mint);
            LabelAt(bar, "LATCH   /   07", 46, 1, 142, 31, 18, Mint);
            status = LabelAt(bar, "", 181, 1, 441, 31, 18, Slate, TextAnchor.MiddleRight);
            body = Box(root, 0, 34, 640, 226, Color.clear);
            glyph = new LatchGlyph(body, 16, 8, 28);
            title = LabelAt(body, "", 54, 0, 462, 45, 28, Paper);
            counter = LabelAt(body, "", 526, 0, 96, 45, 18, Slate, TextAnchor.MiddleRight);
            for (int i = 0; i < Slots; i++)
            {
                VisualElement cell = Rounded(body, 14, 46 + i * 44, 302, 40, Card, 7);
                cells[i] = cell;
                names[i] = LabelAt(cell, "", 11, 0, 269, 40, 21, Paper);
                badges[i] = LabelAt(cell, "›", 277, 0, 21, 38, 25, Mint);
            }

            card = Rounded(body, 326, 46, 300, 172, Card, 10);
            hint = LabelAt(card, "", 13, 6, 274, 27, 17, Mint);
            detail = LabelAt(card, "", 13, 36, 274, 110, 19, Paper, TextAnchor.UpperLeft);
            detail.style.whiteSpace = WhiteSpace.Normal;
            detail.style.unityFontStyleAndWeight = FontStyle.Normal;
            action = LabelAt(card, "", 13, 142, 274, 25, 16, Gold);
            map = Box(card, 6, 6, 288, 133, Ink);
            map.style.overflow = Overflow.Hidden;
            map.generateVisualContent += DrawMap;
            grid = Box(body, 14, 46, 612, 174, Ink);
            for (int i = 0; i < tiles.Length; i++)
            {
                VisualElement tile = Rounded(grid, i % 3 * 206, i / 3 * 89, 200, 83, Card, 8);
                tiles[i] = tile;
                symbols[i] = new LatchGlyph(tile, 83, 9, 34);
                var photo = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleAndCrop };
                photo.style.position = Position.Absolute;
                photo.style.left = 4;
                photo.style.top = 4;
                photo.style.width = 192;
                photo.style.height = 46;
                tile.Add(photo);
                photos[i] = photo;
                captions[i] = LabelAt(tile, "", 4, 49, 192, 31, 20, Paper, TextAnchor.MiddleCenter);
            }

            Box(root, 16, 260, 608, 1, Card);
            dock = LabelAt(root, "", 16, 262, 608, 30, 18, Mint);
            keys = LabelAt(root, "", 16, 291, 608, 29, 17, Slate);
            cover = Rounded(root, 12, 39, 616, 248, Card, 12);
            eyebrow = LabelAt(cover, "", 22, 14, 572, 34, 19, Mint);
            banner = LabelAt(cover, "", 22, 54, 572, 56, 36, Paper);
            message = LabelAt(cover, "", 22, 107, 572, 84, 21, Slate, TextAnchor.UpperLeft);
            message.style.whiteSpace = WhiteSpace.Normal;
            prompt = LabelAt(Rounded(cover, 20, 190, 576, 44, Mint, 7), "", 12, 0, 552, 43, 21, Ink);
            dimmer = Box(root, 0, 0, 640, 324, Color.black);
            Transition();
        }

        public void Detach()
        {
            Visible = false;
            if (root != null)
            {
                root.style.display = DisplayStyle.None;
            }
        }

        public void Transition() => transitionAt = Time.unscaledTime;

        public void Animate(bool still)
        {
            if (Visible)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - transitionAt) / FadeSeconds);
                body.style.opacity = still ? 1 : .55f + .45f * t;
            }
        }

        public void Draw(LatchWorkspace state)
        {
            if (!Visible)
            {
                return;
            }

            device = state;
            bool large = state.Options.Large;
            Color accent = state.HighContrast ? Color.white : Mint;
            root.style.backgroundColor = state.HighContrast ? Color.black : Ink;
            card.style.backgroundColor = state.HighContrast ? Color.black : Card;
            status.text = $"L{state.Floor}     {state.Link}     /     {state.Book.Unread} új     /     {state.Book.Charge:0}%";
            status.style.color = state.Book.Charge <= 15 ? Gold : Paper;
            glyph.Set(state.Code, accent);
            title.text = state.Title;
            counter.text = $"{state.Focus + 1:00}  /  {state.Rows.Count:00}";
            bool gallery = state.Current == "cctv" && state.Rows.Count > 1;
            bool tiled = gallery || state.Current == "apps";
            grid.style.display = tiled ? DisplayStyle.Flex : DisplayStyle.None;
            card.style.display = tiled ? DisplayStyle.None : DisplayStyle.Flex;
            if (tiled)
            {
                DrawGrid(state, gallery, accent);
            }

            int first = state.Focus / Slots * Slots;
            for (int i = 0; i < Slots; i++)
            {
                int index = first + i;
                bool selected = index == state.Focus;
                cells[i].style.display = !tiled && index < state.Rows.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (index >= state.Rows.Count)
                {
                    continue;
                }

                LatchWorkspace.Row line = state.Rows[index];
                cells[i].style.backgroundColor = selected ? accent : Card;
                names[i].style.color = selected ? Ink : Paper;
                names[i].style.fontSize = large ? 24 : 21;
                names[i].text = line.Label;
                badges[i].style.color = selected ? Ink : Slate;
                badges[i].text = line.Action == null ? "" : "›";
            }

            LatchWorkspace.Row row = state.Rows[state.Focus];
            hint.text = row.Hint;
            detail.style.fontSize = large ? 22 : 19;
            detail.style.color = state.HighContrast ? Color.white : Paper;
            detail.text = row.Detail;
            action.text = row.Action == null ? "Backspace   Vissza" : "Enter   OK     /     Backspace   Vissza";
            bool chart = state.Current == "map";
            map.style.display = chart ? DisplayStyle.Flex : DisplayStyle.None;
            if (chart)
            {
                action.text = state.MapHint;
                map.MarkDirtyRepaint();
            }

            dock.text = state.Toast ?? $"F5   {state.Dock(0)}   /   F6   {state.Dock(1)}   /   F7   {state.Dock(2)}";
            dock.style.color = state.Toast != null ? Gold : accent;
            keys.text = "Tab  Appok   /   Home  Központ   /   Ins  Keresés   /   PgUp  Nagyítás";
            if (chart)
            {
                dock.text = "Enter  Szint vagy cél    /    ← →  Zoom    /    Shift + nyilak  Mozgatás";
            }
            else if (tiled)
            {
                dock.text = gallery ? "Enter  Élő kép    /    Space  Kép mentése élő adásból" : row.Detail;
            }
            bool locked = state.Current == "lock";
            bool modal = locked || state.Typing || state.Question != null;
            cover.style.display = modal ? DisplayStyle.Flex : DisplayStyle.None;
            body.style.display = modal ? DisplayStyle.None : DisplayStyle.Flex;
            dock.style.display = modal ? DisplayStyle.None : DisplayStyle.Flex;
            if (modal)
            {
                eyebrow.text = locked ? "NORTHLINE     /     MEDICAL     •     2087" : state.Typing ? state.EditTitle : state.Title;
                banner.text = locked ? state.Location : state.Typing ? state.Title : "Megerősítés";
                message.text = locked ? state.Goal + "\n" + state.RelayHint : state.Typing ? state.Input + "_" : state.Question;
                prompt.text = locked ? "Enter    /    Feloldás" : state.Typing ? "Enter    Mentés           Esc    Mégse" : "Enter    Igen           Backspace    Mégse";
                keys.text = locked ? "PgUp  Nagyítás   /   Feloldás után: Tab  Appok   /   F1  Panel" : "";
            }

            dimmer.style.opacity = Mathf.Max(1f - state.Options.Brightness * .01f, state.Book.Charge <= 15 ? .20f : 0f);
        }

        private void DrawGrid(LatchWorkspace state, bool gallery, Color accent)
        {
            int offset = state.Focus / tiles.Length * tiles.Length;
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = offset + i;
                tiles[i].style.display = index < state.Rows.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (index >= state.Rows.Count)
                {
                    continue;
                }

                bool selected = index == state.Focus;
                LatchWorkspace.Row row = state.Rows[index];
                tiles[i].style.backgroundColor = selected ? accent : Card;
                symbols[i].Set(gallery ? "08" : row.Hint, selected ? Ink : Mint);
                photos[i].image = gallery ? state.StillAt(index) : null;
                captions[i].style.color = selected ? Ink : Paper;
                captions[i].text = row.Label;
            }
        }

        private void DrawMap(MeshGenerationContext context)
        {
            if (device == null || device.Current != "map")
            {
                return;
            }

            Painter2D pen = context.painter2D;
            float scale = device.Zoom * 2.85f;
            Vector2 Point(float x, float z) => new Vector2(144 + (x - device.Pan.x) * scale, 67 - (z - device.Pan.y) * scale);
            foreach (int id in device.Book.Rooms)
            {
                if (id >= device.Site.Zones.Count)
                {
                    continue;
                }

                ILatchSite.Zone zone = device.Site.Zones[id];
                if (zone.Floor != device.MapFloor)
                {
                    continue;
                }

                foreach (Rect tile in zone.Tiles)
                {
                    pen.fillColor = id == device.Room ? new Color(.14f, .42f, .43f) : Card;
                    pen.strokeColor = zone.Name.StartsWith("Restricted", StringComparison.Ordinal) ? Gold : Slate;
                    pen.lineWidth = 1;
                    pen.BeginPath();
                    pen.MoveTo(Point(tile.xMin, tile.yMin));
                    pen.LineTo(Point(tile.xMin, tile.yMax));
                    pen.LineTo(Point(tile.xMax, tile.yMax));
                    pen.LineTo(Point(tile.xMax, tile.yMin));
                    pen.ClosePath();
                    pen.Fill();
                    pen.Stroke();
                }
            }

            pen.fillColor = Gold;
            foreach (int id in device.Book.Rooms)
            {
                if (id >= device.Site.Zones.Count)
                {
                    continue;
                }

                ILatchSite.Zone zone = device.Site.Zones[id];
                if (zone.Floor == device.MapFloor && device.ObjectiveRoom(zone))
                {
                    Vector2 center = zone.Tiles[0].center;
                    pen.BeginPath();
                    pen.Arc(Point(center.x, center.y), 4, 0, 360);
                    pen.Fill();
                }
            }

            pen.fillColor = Mint;
            foreach (Vector3 step in device.Trail)
            {
                if (NetRunner.Core.RoomPlan.FloorAt(step.y, NetRunner.Core.StairRules.FloorHeight) == device.MapFloor)
                {
                    pen.BeginPath();
                    pen.Arc(Point(step.x, step.z), 1.2f, 0, 360);
                    pen.Fill();
                }
            }

            int target = device.MapTarget;
            if (target >= 0 && target < device.Site.Zones.Count && device.Site.Zones[target].Floor == device.MapFloor)
            {
                Vector2 center = device.Site.Zones[target].Tiles[0].center;
                pen.strokeColor = Gold;
                pen.lineWidth = 3;
                pen.BeginPath();
                pen.Arc(Point(center.x, center.y), 6, 0, 360);
                pen.Stroke();
            }

            if (device.MapFloor == device.Floor)
            {
                Vector2 p = Point(device.Position.x, device.Position.z);
                float angle = device.Heading * Mathf.Deg2Rad;
                Vector2 forward = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                Vector2 side = Vector2.Perpendicular(forward);
                pen.fillColor = Mint;
                pen.BeginPath();
                pen.MoveTo(p + forward * 9);
                pen.LineTo(p - forward * 6 + side * 6);
                pen.LineTo(p - forward * 6 - side * 6);
                pen.ClosePath();
                pen.Fill();
            }
        }

        private static VisualElement Rounded(VisualElement parent, int x, int y, int width, int height, Color color, int radius)
        {
            VisualElement box = Box(parent, x, y, width, height, color);
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = radius;
            box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = radius;
            return box;
        }

        private static Label LabelAt(VisualElement parent, string value, int x, int y, int width, int height, int size,
            Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            Label label = Text(parent, value, x, y, width, height, size, color);
            label.enableRichText = false;
            label.style.marginTop = label.style.marginBottom = label.style.marginRight = 0;
            label.style.paddingTop = label.style.paddingBottom = label.style.paddingRight = 0;
            label.style.unityTextAlign = alignment;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            return label;
        }
    }
}
