using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerWordAddIn.Interop;
using KhmerWordAddIn.Scanning;

namespace KhmerWordAddIn.UI;

/// <summary>
/// Redesigned Windows 11 Fluent Khmer Proofing Review panel using Agentos UI typography,
/// clean issue table, context detail card, and flat Fluent fix actions.
/// </summary>
[ComVisible(true)]
[Guid("69F87C44-8E22-4B79-9D7A-1035E6A1A201")]
[ProgId("Unifonts.KhmerWordAddIn.ReviewPane")]
public sealed class ReviewTaskPaneHost : UserControl
{
    private readonly Label _titleLabel;
    private readonly Label _summaryBadge;
    private readonly Button _btnRescan;
    private readonly DataGridView _grid;

    private readonly Panel _detailCard;
    private readonly Label _detailRuleLabel;
    private readonly Label _detailContextLabel;

    private readonly ComboBox _suggestionCombo;
    private readonly Button _btnGoTo;
    private readonly Button _btnReplace;
    private readonly Button _btnAddDict;
    private readonly Button _btnIgnore;

    private List<DocumentIssueItem> _issues = new();

    public event EventHandler? RescanRequested;
    public event EventHandler<DocumentIssueItem>? GoToRequested;
    public event EventHandler<(DocumentIssueItem Issue, string Replacement)>? ReplaceRequested;
    public event EventHandler<DocumentIssueItem>? AddToDictionaryRequested;
    public event EventHandler<DocumentIssueItem>? IgnoreRequested;

    public ReviewTaskPaneHost()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);
        Font = RibbonIconFactory.CreateAgentOsFont(9.5f);

        // --- Header ---
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 0, 0, 8)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _titleLabel = new Label
        {
            Text = "Khmer Proofing Review",
            AutoSize = true,
            Font = RibbonIconFactory.CreateAgentOsFont(12f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 4)
        };

        _btnRescan = CreateFluentButton("Re-scan", isPrimary: true);
        _btnRescan.Dock = DockStyle.None;
        _btnRescan.Width = 86;
        _btnRescan.Height = 28;
        _btnRescan.Click += (_, _) => RescanRequested?.Invoke(this, EventArgs.Empty);

        _summaryBadge = new Label
        {
            Text = "Ready — click Check Spelling",
            AutoSize = true,
            Font = RibbonIconFactory.CreateAgentOsFont(9f),
            Margin = new Padding(0, 2, 0, 2)
        };

        header.Controls.Add(_titleLabel, 0, 0);
        header.Controls.Add(_btnRescan, 1, 0);
        header.Controls.Add(_summaryBadge, 0, 1);
        header.SetColumnSpan(_summaryBadge, 2);

        // --- Modern Issue DataGridView ---
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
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
        _grid.RowTemplate.Height = 34;
        _grid.ColumnHeadersHeight = 32;
        _grid.ColumnHeadersDefaultCellStyle.Font = RibbonIconFactory.CreateAgentOsFont(9f, FontStyle.Bold);
        _grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Word", DataPropertyName = nameof(DocumentIssueItem.Word), FillWeight = 32 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = nameof(DocumentIssueItem.Kind), FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pg", DataPropertyName = nameof(DocumentIssueItem.PageNumber), FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Suggestions", DataPropertyName = nameof(DocumentIssueItem.SuggestionsPreview), FillWeight = 36 });

        _grid.SelectionChanged += OnSelectionChanged;
        _grid.CellDoubleClick += (_, _) =>
        {
            if (SelectedIssue is { } issue) GoToRequested?.Invoke(this, issue);
        };

        // --- Detail Card + Actions ---
        var bottomContainer = new Panel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0)
        };

        _detailCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(10, 8, 10, 8)
        };

        _detailRuleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = "Select an issue to inspect context",
            Font = RibbonIconFactory.CreateAgentOsFont(9.2f, FontStyle.Bold)
        };

        _detailContextLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = string.Empty,
            Font = RibbonIconFactory.CreateAgentOsFont(9.5f)
        };

        _detailCard.Controls.Add(_detailContextLabel);
        _detailCard.Controls.Add(_detailRuleLabel);

        var actionPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 8, 0, 0)
        };
        actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _suggestionCombo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDown,
            Font = RibbonIconFactory.CreateAgentOsFont(10.5f),
            Margin = new Padding(2, 0, 2, 6)
        };
        actionPanel.Controls.Add(_suggestionCombo, 0, 0);
        actionPanel.SetColumnSpan(_suggestionCombo, 2);

        _btnReplace = CreateFluentButton("Replace", isPrimary: true);
        _btnGoTo = CreateFluentButton("Go To", isPrimary: false);
        _btnAddDict = CreateFluentButton("Add to Dict", isPrimary: false);
        _btnIgnore = CreateFluentButton("Ignore", isPrimary: false);

        _btnGoTo.Click += (_, _) => { if (SelectedIssue is { } i) GoToRequested?.Invoke(this, i); };
        _btnReplace.Click += (_, _) =>
        {
            if (SelectedIssue is { } i && !string.IsNullOrEmpty(_suggestionCombo.Text))
            {
                ReplaceRequested?.Invoke(this, (i, _suggestionCombo.Text));
            }
        };
        _btnAddDict.Click += (_, _) => { if (SelectedIssue is { } i) AddToDictionaryRequested?.Invoke(this, i); };
        _btnIgnore.Click += (_, _) => { if (SelectedIssue is { } i) IgnoreRequested?.Invoke(this, i); };

        actionPanel.Controls.Add(_btnGoTo, 0, 1);
        actionPanel.Controls.Add(_btnReplace, 1, 1);
        actionPanel.Controls.Add(_btnAddDict, 0, 2);
        actionPanel.Controls.Add(_btnIgnore, 1, 2);

        bottomContainer.Controls.Add(actionPanel);
        bottomContainer.Controls.Add(_detailCard);

        Controls.Add(_grid);
        Controls.Add(header);
        Controls.Add(bottomContainer);

        ApplyTheme();
    }

    public DocumentIssueItem? SelectedIssue =>
        _grid.CurrentRow?.DataBoundItem as DocumentIssueItem;

    public void SetStatus(string message) => _summaryBadge.Text = message;

    public void SetIssues(List<DocumentIssueItem> issues)
    {
        _issues = issues;
        _grid.DataSource = null;
        _grid.DataSource = _issues;
        _summaryBadge.Text = _issues.Count == 0
            ? "No Khmer issues found!"
            : $"Found {_issues.Count:N0} Khmer issue(s)";

        if (_issues.Count == 0)
        {
            _detailRuleLabel.Text = "Select an issue to inspect context";
            _detailContextLabel.Text = string.Empty;
            _suggestionCombo.Items.Clear();
            _suggestionCombo.Text = string.Empty;
        }

        ApplyTheme();
    }

    public void RemoveIssue(DocumentIssueItem issue, int? replacementLength = null)
    {
        int delta = replacementLength.HasValue ? replacementLength.Value - issue.Word.Length : 0;
        var updated = new List<DocumentIssueItem>(_issues.Count);
        foreach (var item in _issues)
        {
            if (ReferenceEquals(item, issue)) continue;
            if (delta != 0 && item.StoryType == issue.StoryType && item.RangeStart >= issue.RangeEnd)
            {
                updated.Add(item with
                {
                    RangeStart = item.RangeStart + delta,
                    RangeEnd = item.RangeEnd + delta
                });
            }
            else
            {
                updated.Add(item);
            }
        }
        SetIssues(updated);
    }

    public void ApplyTheme()
    {
        var p = OfficeThemeService.GetPalette();
        bool dark = p.Mode == OfficeThemeMode.Dark;

        BackColor = p.Surface;
        ForeColor = p.Text;
        _titleLabel.ForeColor = p.Text;
        _summaryBadge.ForeColor = p.SubText;

        Color cardBg = dark ? Color.FromArgb(46, 46, 50) : Color.FromArgb(244, 246, 250);
        _detailCard.BackColor = cardBg;
        _detailRuleLabel.ForeColor = p.Text;
        _detailContextLabel.ForeColor = p.SubText;

        _suggestionCombo.BackColor = p.BadgeNormal;
        _suggestionCombo.ForeColor = p.Text;

        _grid.BackgroundColor = p.Surface;
        _grid.GridColor = dark ? Color.FromArgb(60, 60, 64) : Color.FromArgb(232, 235, 240);
        _grid.ColumnHeadersDefaultCellStyle.BackColor = cardBg;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = p.SubText;
        _grid.DefaultCellStyle.BackColor = p.BadgeNormal;
        _grid.DefaultCellStyle.ForeColor = p.Text;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = dark ? Color.FromArgb(42, 42, 46) : Color.FromArgb(249, 250, 252);
        _grid.DefaultCellStyle.SelectionBackColor = p.BadgeSelected;
        _grid.DefaultCellStyle.SelectionForeColor = p.BadgeSelectedText;

        StyleButton(_btnRescan, isPrimary: true, p);
        StyleButton(_btnReplace, isPrimary: true, p);
        StyleButton(_btnGoTo, isPrimary: false, p);
        StyleButton(_btnAddDict, isPrimary: false, p);
        StyleButton(_btnIgnore, isPrimary: false, p);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        _suggestionCombo.Items.Clear();
        _suggestionCombo.Text = string.Empty;
        if (SelectedIssue is not { } issue) return;

        _detailRuleLabel.Text = $"{issue.Kind} · {issue.StoryLabel} (Page {issue.PageNumber}) — {issue.Message}";
        _detailContextLabel.Text = $"…{issue.ContextSnippet}…";

        foreach (string s in issue.Suggestions)
        {
            _suggestionCombo.Items.Add(s);
        }
        if (_suggestionCombo.Items.Count > 0)
        {
            _suggestionCombo.SelectedIndex = 0;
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
