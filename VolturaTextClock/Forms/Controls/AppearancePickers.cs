using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal static class AppearancePickers
{
    internal static (string Family, float Size, bool Bold, bool Italic)? ChooseFont(
        Form owner, AppPalette palette, string title, string family, float size, bool bold, bool italic)
    {
        using var dialog = new AppearanceDialog(owner, palette, title, "Ok");
        using var installed = new InstalledFontCollection();
        var families = installed.Families;
        var names = families.Select(font => font.Name).Append(family)
            .Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(name => name).ToArray();
        foreach (var font in families) font.Dispose();
        var fontField = new SettingsComboBox { Width = 260, AccessibleName = UiText.Get("FontFamily"), MaxDropDownItems = 12 };
        fontField.Items.AddRange(names);
        fontField.SelectedIndex = Array.FindIndex(names, name => string.Equals(name, family, StringComparison.CurrentCultureIgnoreCase));
        var sizes = Enumerable.Range(8, 29).Select(value => (float)value).Append(size).Distinct().Order().ToArray();
        var sizeField = new SettingsComboBox { Width = 110, AccessibleName = UiText.Get("FontSize"), FormattingEnabled = true };
        sizeField.Items.AddRange(sizes.Cast<object>().ToArray());
        sizeField.Format += (_, e) => e.Value = $"{(float)e.ListItem:0.##} px";
        sizeField.SelectedItem = size;
        var boldField = new SettingsCheckBox { Text = UiText.Get("FontBold"), Checked = bold };
        var italicField = new SettingsCheckBox { Text = UiText.Get("FontItalic"), Checked = italic };
        var styles = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty };
        styles.Controls.AddRange(new Control[] { boldField, italicField });
        var sample = new Label { Text = UiText.Get("FontSample"), Width = 260, Height = 62, TextAlign = ContentAlignment.MiddleCenter };
        AddField(dialog, "FontFamily", fontField);
        AddField(dialog, "FontSize", sizeField);
        dialog.Content.Controls.AddRange(new Control[] { styles, sample });

        Font sampleFont = null;
        try
        {
            RefreshSample();
            fontField.SelectedIndexChanged += (_, _) => RefreshSample();
            sizeField.SelectedIndexChanged += (_, _) => RefreshSample();
            boldField.CheckedChanged += (_, _) => RefreshSample();
            italicField.CheckedChanged += (_, _) => RefreshSample();
            return dialog.ShowOn(owner) == DialogResult.OK
                ? ((string)fontField.SelectedItem, (float)sizeField.SelectedItem, boldField.Checked, italicField.Checked)
                : null;
        }
        finally { sampleFont?.Dispose(); }

        void RefreshSample()
        {
            var style = (boldField.Checked ? FontStyle.Bold : FontStyle.Regular) |
                (italicField.Checked ? FontStyle.Italic : FontStyle.Regular);
            float points = (float)sizeField.SelectedItem * 72 / 96;
            Font replacement;
            try { replacement = new Font((string)fontField.SelectedItem, points, style); }
            catch (ArgumentException) { replacement = new Font(FontFamily.GenericSansSerif, points, style); }
            sample.Font = replacement;
            sampleFont?.Dispose();
            sampleFont = replacement;
        }
    }

    internal static string ChooseColor(Form owner, AppPalette palette, string title, Color initial)
    {
        using var dialog = new AppearanceDialog(owner, palette, title, "Ok");
        var field = new TextBox
        {
            Text = ToHex(initial), MaxLength = 7, Width = 110, BorderStyle = BorderStyle.FixedSingle,
            AccessibleName = UiText.Get("HexColor")
        };
        var swatches = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        var presets = new[] { "#FFFFF9", "#B5B0A6", "#61666C", "#292521", "#FFD99E", "#FF775C", "#AADDFF", "#ABDEB8" };
        foreach (string preset in presets)
        {
            var button = new Button
            {
                AccessibleName = preset, Width = 23, Height = 23, Margin = new Padding(3), FlatStyle = FlatStyle.Flat
            };
            button.Click += (_, _) => field.Text = preset;
            swatches.Controls.Add(button);
        }
        var preview = new Panel { Width = 232, Height = 45, AccessibleName = UiText.Get("ColorPreview") };
        var value = initial;
        preview.Paint += (_, e) =>
        {
            e.Graphics.Clear(value);
            using var border = new Pen(palette.Border);
            e.Graphics.DrawRectangle(border, 0, 0, preview.Width - 1, preview.Height - 1);
        };
        field.TextChanged += (_, _) =>
        {
            string hex = field.Text.Trim().TrimStart('#');
            uint rgb = 0;
            bool valid = hex.Length == 6 && uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
            dialog.SetCanConfirm(valid);
            if (!valid) return;
            value = Color.FromArgb(unchecked((int)(0xff000000u | rgb)));
            preview.Invalidate();
        };
        AddField(dialog, "HexColor", field);
        dialog.Content.Controls.AddRange(new Control[] { swatches, preview });
        dialog.Load += (_, _) =>
        {
            for (int index = 0; index < presets.Length; index++)
            {
                var button = (Button)swatches.Controls[index];
                var color = ColorTranslator.FromHtml(presets[index]);
                button.BackColor = color;
                button.FlatAppearance.MouseOverBackColor = color;
                button.FlatAppearance.MouseDownBackColor = color;
            }
        };
        return dialog.ShowOn(owner) == DialogResult.OK ? ToHex(value) : null;

        static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private static void AddField(AppearanceDialog dialog, string key, Control field)
    {
        dialog.Content.Controls.Add(new Label { Text = UiText.Get(key), AutoSize = true, Margin = new Padding(3, 5, 3, 1) });
        dialog.Content.Controls.Add(field);
    }
}
