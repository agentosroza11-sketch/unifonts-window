using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerProofing.Core.Dictionary;
using KhmerWordAddIn.Interop;

namespace KhmerWordAddIn.UI;

/// <summary>
/// Redesigned Windows 11 Fluent Khmer Dictionary panel using Agentos UI typography,
/// debounced live search across 44k+ RAC words, rich definition detail card, CRUD, and CSV import/export.
/// </summary>
[ComVisible(true)]
[Guid("69F87C44-8E22-4B79-9D7A-1035E6A1A202")]
[ProgId("Unifonts.KhmerWordAddIn.DictionaryPane")]
public sealed class DictionaryTaskPaneHost : UserControl
{
    private readonly Label _titleLabel;
    private readonly Label _countBadge;
    private readonly TextBox _searchBox;
    private readonly System.Windows.Forms.Timer _searchDebounce;
    private readonly DataGridView _grid;

    private readonly Panel _detailCard;
    private readonly Label _detailWordLabel;
    private readonly Label _detailMetaLabel;
    private readonly TextBox _detailDefBox;

    private readonly TextBox _newWordBox;
    private readonly TextBox _newDefBox;
    private readonly Button _btnAdd;
    private readonly Button _btnDelete;
    private readonly Button _btnImport;
    private readonly Button _btnExport;

    private DictionaryRepository? _repository;
    private IReadOnlyList<DictEntry> _visibleEntries = Array.Empty<DictEntry>();

    public DictionaryTaskPaneHost()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);
        Font = RibbonIconFactory.CreateAgentOsFont(9.5f);

        _searchDebounce = new System.Windows.Forms.Timer { Interval = 140 };
        _searchDebounce.Tick += (_, _) =>
        {
            _searchDebounce.Stop();
            RefreshGrid();
        };

        // --- Header + Search ---
        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 0, 0, 8)
        };
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _titleLabel = new Label
        {
            Text = "Khmer Dictionary",
            AutoSize = true,
            Font = RibbonIconFactory.CreateAgentOsFont(12f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 6)
        };

        _countBadge = new Label
        {
            Text = "0 words",
            AutoSize = true,
            Padding = new Padding(8, 3, 8, 3),
            Font = RibbonIconFactory.CreateAgentOsFont(8.5f, FontStyle.Bold),
            Margin = new Padding(6, 2, 0, 6)
        };

        _searchBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "Search Khmer word, pronunciation, or definition...",
            Font = RibbonIconFactory.CreateAgentOsFont(10.5f),
            Margin = new Padding(0, 2, 0, 4)
        };
        _searchBox.TextChanged += (_, _) =>
        {
            _searchDebounce.Stop();
            _searchDebounce.Start();
        };

        topPanel.Controls.Add(_titleLabel, 0, 0);
        topPanel.Controls.Add(_countBadge, 1, 0);
        topPanel.Controls.Add(_searchBox, 0, 1);
        topPanel.SetColumnSpan(_searchBox, 2);

        // --- Modern Borderless Khmer DataGridView ---
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            VirtualMode = true,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = RibbonIconFactory.CreateAgentOsFont(10f)
        };
        _grid.RowTemplate.Height = 34; // Protects stacked Khmer Coeng subscripts in Agentos UI
        _grid.ColumnHeadersHeight = 32;
        _grid.ColumnHeadersDefaultCellStyle.Font = RibbonIconFactory.CreateAgentOsFont(9f, FontStyle.Bold);
        _grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Word", FillWeight = 32 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pron", FillWeight = 22 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "POS", FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Definition", FillWeight = 33 });

        _grid.CellValueNeeded += OnCellValueNeeded;
        _grid.SelectionChanged += OnSelectionChanged;

        // --- Rich Detail Preview Card + Add/Import Footer ---
        var bottomContainer = new Panel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0)
        };

        _detailCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 112,
            Padding = new Padding(10, 8, 10, 8)
        };

        _detailWordLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Select a word to inspect definition",
            Font = RibbonIconFactory.CreateAgentOsFont(12f, FontStyle.Bold)
        };

        _detailMetaLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Text = string.Empty,
            Font = RibbonIconFactory.CreateAgentOsFont(8.5f)
        };

        _detailDefBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            Font = RibbonIconFactory.CreateAgentOsFont(9.5f)
        };

        _detailCard.Controls.Add(_detailDefBox);
        _detailCard.Controls.Add(_detailMetaLabel);
        _detailCard.Controls.Add(_detailWordLabel);

        var actionsPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 8, 0, 0)
        };
        actionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _newWordBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "Add new Khmer word...",
            Font = RibbonIconFactory.CreateAgentOsFont(10f),
            Margin = new Padding(0, 0, 0, 4)
        };

        _newDefBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "Definition (optional)...",
            Font = RibbonIconFactory.CreateAgentOsFont(9.5f),
            Margin = new Padding(0, 0, 0, 6)
        };

        _btnAdd = CreateFluentButton("Add Word", isPrimary: true);
        _btnDelete = CreateFluentButton("Delete Selected", isPrimary: false);
        _btnImport = CreateFluentButton("Import CSV...", isPrimary: false);
        _btnExport = CreateFluentButton("Export CSV...", isPrimary: false);

        _btnAdd.Click += OnAddClicked;
        _btnDelete.Click += OnDeleteClicked;
        _btnImport.Click += OnImportClicked;
        _btnExport.Click += OnExportClicked;

        actionsPanel.Controls.Add(_newWordBox, 0, 0);
        actionsPanel.SetColumnSpan(_newWordBox, 2);
        actionsPanel.Controls.Add(_newDefBox, 0, 1);
        actionsPanel.SetColumnSpan(_newDefBox, 2);
        actionsPanel.Controls.Add(_btnAdd, 0, 2);
        actionsPanel.Controls.Add(_btnDelete, 1, 2);
        actionsPanel.Controls.Add(_btnImport, 0, 3);
        actionsPanel.Controls.Add(_btnExport, 1, 3);

        bottomContainer.Controls.Add(actionsPanel);
        bottomContainer.Controls.Add(_detailCard);

        Controls.Add(_grid);
        Controls.Add(topPanel);
        Controls.Add(bottomContainer);

        ApplyTheme();
    }

    public void Bind(DictionaryRepository repository)
    {
        if (_repository != null)
        {
            _repository.DictionaryChanged -= OnDictionaryChanged;
        }
        _repository = repository;
        _repository.DictionaryChanged += OnDictionaryChanged;
        RefreshGrid();
    }

    public void ApplyTheme()
    {
        var p = OfficeThemeService.GetPalette();
        bool dark = p.Mode == OfficeThemeMode.Dark;

        BackColor = p.Surface;
        ForeColor = p.Text;
        _titleLabel.ForeColor = p.Text;

        _countBadge.BackColor = dark ? Color.FromArgb(45, 70, 95) : Color.FromArgb(230, 242, 253);
        _countBadge.ForeColor = dark ? Color.FromArgb(145, 205, 255) : Color.FromArgb(0, 103, 192);

        _searchBox.BackColor = p.BadgeNormal;
        _searchBox.ForeColor = p.Text;
        _newWordBox.BackColor = p.BadgeNormal;
        _newWordBox.ForeColor = p.Text;
        _newDefBox.BackColor = p.BadgeNormal;
        _newDefBox.ForeColor = p.Text;

        Color cardBg = dark ? Color.FromArgb(46, 46, 50) : Color.FromArgb(244, 246, 250);
        _detailCard.BackColor = cardBg;
        _detailWordLabel.ForeColor = p.Text;
        _detailMetaLabel.ForeColor = p.SubText;
        _detailDefBox.BackColor = cardBg;
        _detailDefBox.ForeColor = p.Text;

        _grid.BackgroundColor = p.Surface;
        _grid.GridColor = dark ? Color.FromArgb(60, 60, 64) : Color.FromArgb(232, 235, 240);
        _grid.ColumnHeadersDefaultCellStyle.BackColor = cardBg;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = p.SubText;
        _grid.DefaultCellStyle.BackColor = p.BadgeNormal;
        _grid.DefaultCellStyle.ForeColor = p.Text;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = dark ? Color.FromArgb(42, 42, 46) : Color.FromArgb(249, 250, 252);
        _grid.DefaultCellStyle.SelectionBackColor = p.BadgeSelected;
        _grid.DefaultCellStyle.SelectionForeColor = p.BadgeSelectedText;

        StyleButton(_btnAdd, isPrimary: true, p);
        StyleButton(_btnDelete, isPrimary: false, p);
        StyleButton(_btnImport, isPrimary: false, p);
        StyleButton(_btnExport, isPrimary: false, p);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_repository != null) _repository.DictionaryChanged -= OnDictionaryChanged;
            _searchDebounce.Dispose();
        }
        base.Dispose(disposing);
    }

    private void OnCellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _visibleEntries.Count) return;
        var entry = _visibleEntries[e.RowIndex];
        e.Value = e.ColumnIndex switch
        {
            0 => entry.Word,
            1 => entry.Pronunciation,
            2 => entry.Pos,
            3 => entry.Definition,
            _ => string.Empty
        };
    }

    private DictEntry? GetSelectedEntry()
    {
        int idx = _grid.CurrentRow?.Index ?? -1;
        return idx >= 0 && idx < _visibleEntries.Count ? _visibleEntries[idx] : null;
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (GetSelectedEntry() is not { } entry) return;
        _detailWordLabel.Text = entry.Word;
        var metaParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(entry.Pronunciation)) metaParts.Add(entry.Pronunciation);
        if (!string.IsNullOrWhiteSpace(entry.Pos)) metaParts.Add(entry.Pos);
        metaParts.Add(entry.Source.ToString());
        _detailMetaLabel.Text = string.Join("  ·  ", metaParts);
        _detailDefBox.Text = string.IsNullOrWhiteSpace(entry.Definition) ? "(No definition)" : entry.Definition;
    }

    private void OnDictionaryChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        if (InvokeRequired) BeginInvoke(RefreshGrid);
        else RefreshGrid();
    }

    private void RefreshGrid()
    {
        if (_repository == null) return;

        string query = _searchBox.Text.Trim();
        _visibleEntries = string.IsNullOrEmpty(query)
            ? _repository.GetAllEntries()
            : _repository.Search(query, max: 5000);

        _grid.RowCount = _visibleEntries.Count;
        _grid.Invalidate();

        _countBadge.Text = string.IsNullOrEmpty(query)
            ? $"{_repository.Count:N0} words"
            : $"{_visibleEntries.Count:N0} / {_repository.Count:N0} words";

        if (_visibleEntries.Count > 0)
        {
            OnSelectionChanged(this, EventArgs.Empty);
        }
    }

    private void OnAddClicked(object? sender, EventArgs e)
    {
        if (_repository == null || string.IsNullOrWhiteSpace(_newWordBox.Text)) return;
        _repository.AddOrUpdateUserEntry(_newWordBox.Text.Trim(), definition: _newDefBox.Text.Trim());
        _newWordBox.Clear();
        _newDefBox.Clear();
    }

    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_repository == null || GetSelectedEntry() is not { } entry) return;
        _repository.DeleteWord(entry.Word);
    }

    private void OnImportClicked(object? sender, EventArgs e)
    {
        if (_repository == null) return;
        using var ofd = new OpenFileDialog
        {
            Title = "Import Khmer Dictionary CSV / TXT (select one or multiple *.csv files)",
            Filter = "Dictionary Files (*.csv;*.tsv;*.txt)|*.csv;*.tsv;*.txt|CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            Multiselect = true
        };
        if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
        {
            int beforeCount = _repository.Count;
            int importedFiles = 0;
            foreach (string file in ofd.FileNames)
            {
                _repository.ImportCsvIntoUserDictionary(file);
                importedFiles++;
            }
            int addedOrUpdated = Math.Max(0, _repository.Count - beforeCount);
            MessageBox.Show(
                $"Imported {importedFiles} dictionary file(s). Total dictionary size: {_repository.Count:N0} words (+{addedOrUpdated:N0} new).",
                "Khmer Dictionary",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    private void OnExportClicked(object? sender, EventArgs e)
    {
        if (_repository == null) return;
        using var sfd = new SaveFileDialog
        {
            Title = "Export Khmer Dictionary CSV (UTF-8 BOM)",
            Filter = "CSV File (*.csv)|*.csv",
            FileName = "khmer-dictionary-export.csv"
        };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            KhmerDictionaryLoader.ExportToCsv(sfd.FileName, _repository.GetAllEntries());
            MessageBox.Show("Dictionary exported successfully!", "Khmer Dictionary", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private static Button CreateFluentButton(string text, bool isPrimary) =>
        new()
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = RibbonIconFactory.CreateAgentOsFont(9.2f, isPrimary ? FontStyle.Bold : FontStyle.Regular),
            Margin = new Padding(2, 3, 2, 3)
        };

    private static void StyleButton(Button btn, bool isPrimary, ThemePalette p)
    {
        if (isPrimary)
        {
            btn.BackColor = p.BadgeSelected;
            btn.ForeColor = p.BadgeSelectedText;
            btn.FlatAppearance.BorderColor = p.BadgeSelected;
            btn.FlatAppearance.BorderSize = 1;
        }
        else
        {
            btn.BackColor = p.BadgeNormal;
            btn.ForeColor = p.Text;
            btn.FlatAppearance.BorderColor = p.Border;
            btn.FlatAppearance.BorderSize = 1;
        }
    }
}
