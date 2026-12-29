// SPDX-License-Identifier: GPL-3.0-only
namespace RockList
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text.RegularExpressions;
    using System.Web.Script.Serialization;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Drawing.Imaging;
    using System.Drawing.Text;

    internal sealed class KeyFace
    {
        private static readonly Dictionary<string, object> defaults =
            new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(@"__DEFAULT_COLORS__");
        internal string Label { get; private set; }
        private string caption;
        private bool toggle;
        private Color top, bottom, rim, labelColor, captionColor;

        internal static Dictionary<string, object> ObjectAt(Dictionary<string, object> data, string key)
        {
            object value;
            return data != null && data.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }

        internal static bool? BoolAt(Dictionary<string, object> data, string key)
        {
            object value;
            return data != null && data.TryGetValue(key, out value) && value is bool ? (bool?)value : null;
        }

        private static string TextAt(Dictionary<string, object> data, string key, string fallback)
        {
            object value;
            var text = data != null && data.TryGetValue(key, out value) ? value as string : null;
            return Regex.Replace(String.IsNullOrWhiteSpace(text) ? fallback : text, @"\s+", " ").Trim();
        }

        private static Color ReadColor(Dictionary<string, object> palette, Dictionary<string, object> fallback, string key)
        {
            object value;
            string hex = palette != null && palette.TryGetValue(key, out value) ? value as string : null;
            int rgb;
            if (hex == null || hex.Length != 7 || hex[0] != '#' ||
                !Int32.TryParse(hex.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb))
                hex = (string)fallback[key];
            return ColorTranslator.FromHtml(hex);
        }

        internal static KeyFace Read(Dictionary<string, object> state, string key, string label, string status,
            bool enabled, bool? on)
        {
            on = BoolAt(state, "on") ?? on;
            enabled = BoolAt(state, "enabled") ?? enabled;
            string preset = on.HasValue ? (on.Value ? "_on" : "_off") : enabled ? key : "_idle";
            var fallback = ObjectAt(defaults, preset) ?? ObjectAt(defaults, "_ready");
            var palette = ObjectAt(state, "colors");
            return new KeyFace {
                Label = TextAt(state, "label", label),
                caption = TextAt(state, "caption", on.HasValue ? (on.Value ? "ON" : "OFF") : status),
                toggle = on.HasValue,
                top = ReadColor(palette, fallback, "top"),
                bottom = ReadColor(palette, fallback, "bottom"),
                rim = ReadColor(palette, fallback, "border"),
                labelColor = ReadColor(palette, fallback, "label"),
                captionColor = ReadColor(palette, fallback, "caption")
            };
        }

        internal string Signature()
        {
            return String.Join("\n", Label, caption, toggle.ToString(), top.Name, bottom.Name, rim.Name,
                labelColor.Name, captionColor.Name);
        }

        internal string Render()
        {
            using (var bitmap = new Bitmap(144, 144))
            using (var g = Graphics.FromImage(bitmap))
            using (var edge = new GraphicsPath())
            using (var fill = new LinearGradientBrush(new Rectangle(0, 0, 144, 144), top, bottom, LinearGradientMode.Vertical))
            using (var border = new Pen(rim, 3))
            using (var labelInk = new SolidBrush(labelColor))
            using (var captionInk = new SolidBrush(captionColor))
            using (var centered = new StringFormat {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit
            })
            {
                g.Clear(Color.FromArgb(16, 20, 25));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                edge.AddArc(4, 4, 28, 28, 180, 90);
                edge.AddArc(112, 4, 28, 28, 270, 90);
                edge.AddArc(112, 112, 28, 28, 0, 90);
                edge.AddArc(4, 112, 28, 28, 90, 90);
                edge.CloseFigure();
                g.FillPath(fill, edge);
                g.DrawPath(border, edge);

                bool wrapLabel = !toggle && Label.Length >= 18 && Label.Contains(" ");
                if (wrapLabel)
                {
                    int split = Label.LastIndexOf(' ', Label.Length / 2);
                    if (split < 0) split = Label.IndexOf(' ');
                    string heading = Label.Substring(0, split) + "\n" + Label.Substring(split + 1);
                    using (var font = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel))
                        g.DrawString(heading, font, labelInk, new RectangleF(8, 9, 128, 48), centered);
                }
                else
                {
                    using (var font = LabelFont(g, Label, 122))
                    using (var singleLine = new StringFormat {
                        Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                        FormatFlags = StringFormatFlags.NoWrap
                    })
                        g.DrawString(Label, font, labelInk, new PointF(72, toggle ? 46 : 37), singleLine);
                }

                using (var font = new Font("Segoe UI", toggle ? 51 : 21, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var captionBox = toggle ? new RectangleF(8, 60, 128, 61) : new RectangleF(9, wrapLabel ? 60 : 55, 126, 67);
                    g.DrawString(caption, font, captionInk, captionBox, centered);
                }
                using (var bytes = new MemoryStream())
                {
                    bitmap.Save(bytes, ImageFormat.Png);
                    return "data:image/png;base64," + Convert.ToBase64String(bytes.ToArray());
                }
            }
        }

        private static Font LabelFont(Graphics g, string text, float width)
        {
            using (var font = new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                float measured = g.MeasureString(text, font).Width;
                float size = measured > width ? 24 * width / measured : 24;
                return new Font(font.FontFamily, size, FontStyle.Bold, GraphicsUnit.Pixel);
            }
        }
    }
}
