using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace NetRunner.Player
{
    /// <summary>Single-stroke symbols on a nine-unit grid. Each pair is an x/y point.</summary>
    internal sealed class LatchGlyph : VisualElement
    {
        private static readonly IReadOnlyDictionary<string, string> Paths = new Dictionary<string, string>
        {
            ["01"] = "155195 2429494666698984",
            ["02"] = "2181882821 34354672 4767",
            ["03"] = "131837699893633113 3137 6369",
            ["04"] = "311113 719193 171939 799997 3553755735",
            ["05"] = "15133252729395 25436385 455565 5758",
            ["06"] = "3432517274 2484882824 5557",
            ["07"] = "133517 4777",
            ["08"] = "1363671713 64929766",
            ["09"] = "1282881812 125582",
            ["10"] = "12324494981812 2484",
            ["11"] = "1131331311 7797997977 3377 1772",
            ["12"] = "13519397591713 135593 5559",
            ["13"] = "15354259637595",
            ["14"] = "1828518998 355575 385878",
            ["15"] = "3151719397795939171331 3746736437",
            ["16"] = "1282 1585 1888 3133 6466 3739",
            ["17"] = "2232 5282 2535 5585 2838 5888",
            ["OS"] = "1141441411 6191946461 1646491916 6696996966"
        };

        private string key;
        private Color ink;

        public LatchGlyph(VisualElement parent, int x, int y, int size)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = x;
            style.top = y;
            style.width = style.height = size;
            generateVisualContent += Draw;
            parent.Add(this);
        }

        public void Set(string code, Color color)
        {
            if (key != code || ink != color)
            {
                key = code;
                ink = color;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            if (key == null || !Paths.TryGetValue(key, out string path))
            {
                return;
            }

            Painter2D pen = context.painter2D;
            float unit = contentRect.width / 10;
            pen.strokeColor = ink;
            pen.lineWidth = unit * .85f;
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            bool start = true;
            pen.BeginPath();
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] == ' ')
                {
                    start = true;
                    continue;
                }

                Vector2 point = new Vector2(path[i] - '0', path[++i] - '0') * unit;
                if (start)
                {
                    pen.MoveTo(point);
                    start = false;
                }
                else
                {
                    pen.LineTo(point);
                }
            }

            pen.Stroke();
        }
    }
}
