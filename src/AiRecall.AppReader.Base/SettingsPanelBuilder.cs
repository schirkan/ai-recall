using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Pure-logic factory that converts a <see cref="PropertyDescriptor"/> into
/// a string representation suitable for the dynamic settings form
/// (Spec 0009 §Config-Schema via Reflection §Custom-Type-Editoren).
///
/// Returns three values:
///   <list type="bullet">
///     <item><c>DisplayKind</c> — which control kind to render</item>
///     <item><c>DisplayText</c> — current value rendered as text</item>
///     <item><c>ParseValue(text)</c> — parses edited text back to the property type</item>
///   </list>
///
/// The descriptor + the owning <paramref name="instance"/> must both be
/// passed because the descriptor typically comes from
/// <c>TypeDescriptor.GetProperties(instance)</c> (instance-bound); calling
/// <c>prop.GetValue(null)</c> on such a descriptor returns the type's
/// default value, not the instance's current value — which would silently
/// overwrite real config with defaults on save. See bug-bash 2026-07-05
/// finding I-1.
///
/// Lives in the plugin-SDK (AppReader.Base) so that both the TrayApp and the
/// plugins themselves can build forms for arbitrary POCOs (Spec 0020).
/// </summary>
public static class PropertyEditorFactory
{
    public enum EditorKind
    {
        TextBox,           // string, int, long (parsed)
        CheckBox,          // bool
        ComboBox,          // enum
        ListStringTextBox, // List<string> als comma-separated
        ReadOnly           // nicht editierbar
    }

    public readonly record struct EditorInfo(EditorKind Kind, string DisplayText, Func<string, object?>? Parser);

    public static EditorInfo GetEditor(PropertyDescriptor prop, object? instance)
    {
        ArgumentNullException.ThrowIfNull(prop);

        if (prop.IsReadOnly) return new EditorInfo(EditorKind.ReadOnly, prop.GetValue(instance)?.ToString() ?? "", null);

        var type = prop.PropertyType;

        // Bug-Bash 2026-07-06 I-20: Nullable<T> explizit behandeln, damit der
        // Fallback nicht "(Nullable`1)" anzeigt (z. B. fuer MarkdownSettings.GithubFlavored).
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
        {
            var inner = Nullable.GetUnderlyingType(type)!;
            var current = prop.GetValue(instance);
            var display = current?.ToString() ?? "null";

            if (inner == typeof(bool))
            {
                // bool?: CheckBox. null wird als unchecked dargestellt; ein
                // unangetastetes "null" bleibt null beim Save.
                var wasNull = current is null;
                var boolDisplay = current is bool b ? (b ? "true" : "false") : "null";
                return new EditorInfo(EditorKind.CheckBox, boolDisplay, s =>
                {
                    if (wasNull && s == "null") return null;
                    return bool.Parse(s);
                });
            }

            if (inner == typeof(int))
            {
                return new EditorInfo(EditorKind.TextBox, display, s =>
                    string.IsNullOrEmpty(s) || s == "null" ? null : int.Parse(s));
            }

            if (inner == typeof(long))
            {
                return new EditorInfo(EditorKind.TextBox, display, s =>
                    string.IsNullOrEmpty(s) || s == "null" ? null : long.Parse(s));
            }

            if (inner == typeof(string))
            {
                return new EditorInfo(EditorKind.TextBox, current as string ?? "", s =>
                    string.IsNullOrEmpty(s) ? null : s);
            }

            if (inner.IsEnum)
            {
                return new EditorInfo(EditorKind.ComboBox, display, s =>
                    string.IsNullOrEmpty(s) || s == "null"
                        ? null
                        : Enum.Parse(inner, s, ignoreCase: true));
            }
        }

        if (type == typeof(bool))
        {
            var v = (bool)prop.GetValue(instance)!;
            return new EditorInfo(EditorKind.CheckBox, v ? "true" : "false", s => bool.Parse(s));
        }

        if (type == typeof(int))
        {
            var v = (int)prop.GetValue(instance)!;
            return new EditorInfo(EditorKind.TextBox, v.ToString(), s => int.Parse(s));
        }

        if (type == typeof(long))
        {
            var v = (long)prop.GetValue(instance)!;
            return new EditorInfo(EditorKind.TextBox, v.ToString(), s => long.Parse(s));
        }

        if (type == typeof(string))
        {
            var v = (string?)prop.GetValue(instance) ?? "";
            return new EditorInfo(EditorKind.TextBox, v, s => s);
        }

        if (type.IsEnum)
        {
            var v = prop.GetValue(instance);
            return new EditorInfo(EditorKind.ComboBox, v?.ToString() ?? "", s => Enum.Parse(type, s, ignoreCase: true));
        }

        if (type == typeof(List<string>) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)))
        {
            var list = (List<string>?)prop.GetValue(instance);
            var joined = list is null ? "" : string.Join(", ", list);
            return new EditorInfo(EditorKind.ListStringTextBox, joined, s =>
            {
                if (string.IsNullOrEmpty(s)) return new List<string>();
                return s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            });
        }

        return new EditorInfo(EditorKind.ReadOnly, $"({type.Name})", null);
    }
}

/// <summary>
/// Generisches Settings-Formular fuer beliebige POCO-Instanzen (Spec 0020).
/// <para>
/// Wird vom Core fuer Core-Sektionen (Audio, Transcription, Trigger, …) und
/// von Plugins fuer ihre eigenen Settings benutzt. Plugins, die eine eigene
/// UI brauchen, implementieren <see cref="IAppReaderSettingsPanelProvider"/>
/// und liefern dann ihr eigenes Panel.
/// </para>
/// <para>
/// Layout: Label-Spalte links, Editor rechts, Beschreibung darunter.
/// Das Layout wird bei jedem Resize neu berechnet — die Editoren wachsen mit
/// dem Panel, statt ueber den Rand hinaus zu laufen.
/// </para>
/// </summary>
public sealed class SettingsPanel : Panel
{
    private const int PaddingSize = 12;
    private const int LabelColWidth = 200;
    private const int EditorMinWidth = 240;
    private const int EditorHeight = 26;
    private const int LabelVOffset = 4;
    private const int DescGap = 2;
    private const int DescHeight = 16;
    private const int RowGap = 10;
    private const int HeaderHeight = 30;
    private const int StartY = 8;
    private const int NoteHeight = 38;

    private sealed class Row
    {
        public Label Label { get; set; } = null!;
        public Control Editor { get; set; } = null!;
        public Label? Description { get; set; }
        public int Top { get; set; }
        public int Height { get; set; }
    }

    private readonly object _instance;
    private readonly List<PropertyDescriptor> _properties = new();
    private readonly Dictionary<string, Control> _editors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PropertyDescriptor> _descriptors = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Row> _rows = new();
    private readonly Label? _noteLabel;
    private bool _layingOut;

    /// <summary>Die bearbeitete Instanz (Arbeitskopie des Dialogs).</summary>
    public object Instance => _instance;

    /// <summary>Die gerenderten Properties (read-only fuer Tests/Diagnose).</summary>
    public IReadOnlyList<PropertyDescriptor> Properties => _properties;

    public SettingsPanel(object instance, string? displayName = null, string? note = null)
    {
        ArgumentNullException.ThrowIfNull(instance);
        _instance = instance;

        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(PaddingSize);
        BackColor = SystemColors.Control;

        var header = new Label
        {
            Text = displayName ?? instance.GetType().Name,
            Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
            Location = new Point(PaddingSize, StartY),
            AutoSize = true
        };
        Controls.Add(header);

        if (!string.IsNullOrWhiteSpace(note))
        {
            _noteLabel = new Label
            {
                Text = note,
                Location = new Point(PaddingSize, StartY + HeaderHeight),
                Width = EditorMinWidth,
                Height = DescHeight * 2,
                ForeColor = SystemColors.GrayText,
                Font = new Font(Font.FontFamily, Font.Size - 1),
                AutoEllipsis = true
            };
            Controls.Add(_noteLabel);
        }

        var labelFont = new Font(Font, FontStyle.Bold);
        var labelX = PaddingSize;
        int y = StartY + HeaderHeight + (_noteLabel is null ? 0 : NoteHeight);

        foreach (PropertyDescriptor? prop in TypeDescriptor.GetProperties(instance))
        {
            if (prop is null) continue;
            if (prop.IsReadOnly) continue;
            if (prop.PropertyType.IsArray) continue;

            var info = PropertyEditorFactory.GetEditor(prop, instance);
            if (info.Kind == PropertyEditorFactory.EditorKind.ReadOnly) continue;

            var hasDesc = !string.IsNullOrWhiteSpace(prop.Description);

            var lbl = new Label
            {
                Text = prop.Name + ":",
                Location = new Point(labelX, y + LabelVOffset),
                Width = LabelColWidth,
                Font = labelFont
            };
            Controls.Add(lbl);

            var editor = CreateEditor(info, prop);
            editor.Location = new Point(labelX + LabelColWidth + PaddingSize, y);
            editor.Height = EditorHeight;
            Controls.Add(editor);

            _editors[prop.Name] = editor;
            _descriptors[prop.Name] = prop;
            _properties.Add(prop);

            Label? desc = null;
            if (hasDesc)
            {
                desc = new Label
                {
                    Text = prop.Description!,
                    Location = new Point(labelX + LabelColWidth + PaddingSize, y + EditorHeight + DescGap),
                    Width = EditorMinWidth,
                    Height = DescHeight,
                    ForeColor = SystemColors.GrayText,
                    Font = new Font(Font.FontFamily, Font.Size - 1),
                    AutoEllipsis = true
                };
                Controls.Add(desc);
            }

            var rowHeight = EditorHeight + (hasDesc ? DescGap + DescHeight : 0);
            _rows.Add(new Row
            {
                Label = lbl,
                Editor = editor,
                Description = desc,
                Top = y,
                Height = rowHeight
            });

            y += rowHeight + RowGap;
        }

        LayoutRows();
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        LayoutRows();
    }

    /// <summary>
    /// Berechnet Label-/Editor-Spalten und die Zeilenhoehen neu. Wird bei
    /// jedem Resize aufgerufen, damit die Editoren nie ueber den Rand hinaus
    /// laufen (Bug-Bash 2026-07-06 I-16/I-25: Layout ist relativ, nicht fix).
    /// </summary>
    private void LayoutRows()
    {
        if (_layingOut) return;
        _layingOut = true;
        try
        {
            var editorX = PaddingSize + LabelColWidth + PaddingSize;
            var available = ClientSize.Width - editorX - PaddingSize;
            var editorWidth = Math.Max(EditorMinWidth, available);

            if (_noteLabel is not null)
            {
                _noteLabel.Width = Math.Max(EditorMinWidth, available);
            }

            foreach (var row in _rows)
            {
                row.Editor.Location = new Point(editorX, row.Top);
                row.Editor.Width = editorWidth;
                if (row.Description is not null)
                {
                    row.Description.Location = new Point(editorX, row.Top + EditorHeight + DescGap);
                    row.Description.Width = editorWidth;
                }
            }
        }
        finally
        {
            _layingOut = false;
        }
    }

    /// <summary>
    /// Schreibt die aktuellen Editor-Werte zurueck in die Instanz.
    /// Parse-Fehler werden geloggt und uebersprungen (der alte Wert bleibt).
    /// </summary>
    public void ApplyEdits(Action<string, Exception>? onError = null)
    {
        foreach (var prop in _properties)
        {
            if (!_editors.TryGetValue(prop.Name, out var control)) continue;
            var info = PropertyEditorFactory.GetEditor(prop, _instance);
            if (info.Parser is null) continue;

            try
            {
                var raw = ReadEditorValue(control, info.Kind);
                var value = info.Parser(raw);
                prop.SetValue(_instance, value);
            }
            catch (Exception ex)
            {
                onError?.Invoke(prop.Name, ex);
            }
        }
    }

    private static Control CreateEditor(PropertyEditorFactory.EditorInfo info, PropertyDescriptor prop)
    {
        switch (info.Kind)
        {
            case PropertyEditorFactory.EditorKind.CheckBox:
                var cb = new CheckBox
                {
                    Checked = info.DisplayText.Equals("true", StringComparison.OrdinalIgnoreCase),
                    Text = "Enabled"
                };
                return cb;

            case PropertyEditorFactory.EditorKind.ComboBox:
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                var enumType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                if (Nullable.GetUnderlyingType(prop.PropertyType) is not null) combo.Items.Add("null");
                foreach (var name in Enum.GetNames(enumType)) combo.Items.Add(name);
                combo.SelectedItem = info.DisplayText;
                return combo;

            case PropertyEditorFactory.EditorKind.ListStringTextBox:
                return new TextBox
                {
                    Text = info.DisplayText,
                    PlaceholderText = "comma-separated values",
                    BorderStyle = BorderStyle.Fixed3D,
                    AutoSize = false
                };

            case PropertyEditorFactory.EditorKind.TextBox:
                return new TextBox { Text = info.DisplayText, BorderStyle = BorderStyle.Fixed3D, AutoSize = false };

            case PropertyEditorFactory.EditorKind.ReadOnly:
            default:
                return new TextBox
                {
                    Text = info.DisplayText,
                    ReadOnly = true,
                    BackColor = SystemColors.Control,
                    BorderStyle = BorderStyle.Fixed3D
                };
        }
    }

    private static string ReadEditorValue(Control control, PropertyEditorFactory.EditorKind kind)
    {
        return kind switch
        {
            PropertyEditorFactory.EditorKind.CheckBox => ((CheckBox)control).Checked ? "true" : "false",
            PropertyEditorFactory.EditorKind.ComboBox => ((ComboBox)control).SelectedItem?.ToString() ?? "",
            PropertyEditorFactory.EditorKind.TextBox or
            PropertyEditorFactory.EditorKind.ListStringTextBox => ((TextBox)control).Text,
            _ => ""
        };
    }
}

/// <summary>
/// Fabrik fuer das generische <see cref="SettingsPanel"/> (Spec 0020).
/// </summary>
public static class SettingsPanelBuilder
{
    /// <summary>
    /// Baut ein generisches Settings-Formular fuer die gegebene POCO-Instanz.
    /// </summary>
    public static SettingsPanel Create(object instance, string? displayName = null, string? note = null)
        => new(instance, displayName, note);
}
