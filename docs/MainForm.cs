using Microsoft.Web.WebView2.WinForms;
using System.Text.Json;

namespace DiskCleanupAgent.UI;

public partial class MainForm : Form
{
    private WebView2 _chatView = null!;
    private DataGridView _proposalGrid = null!;
    private Panel _proposalPanel = null!;
    private Label _summaryLabel = null!;
    private Button _executeButton = null!;
    private SplitContainer _splitContainer = null!;

    // Services (injected or created)
    private readonly OrchestratorAgent _orchestrator;

    public MainForm(OrchestratorAgent orchestrator)
    {
        _orchestrator = orchestrator;
        InitializeComponent();
        InitializeWebView();
    }

    private void InitializeComponent()
    {
        Text = "Disk Cleanup Agent";
        Size = new Size(1000, 700);
        MinimumSize = new Size(800, 500);
        StartPosition = FormStartPosition.CenterScreen;

        // Split container: chat on top, proposal grid on bottom
        _splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 350,
            Panel2MinSize = 150
        };

        // Chat WebView (top panel)
        _chatView = new WebView2
        {
            Dock = DockStyle.Fill
        };
        _splitContainer.Panel1.Controls.Add(_chatView);

        // Proposal panel (bottom panel)
        _proposalPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Visible = false // Hidden until proposal is ready
        };

        // Proposal header
        var proposalHeader = new Label
        {
            Text = "Cleanup Proposal",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 30,
            Padding = new Padding(8, 6, 0, 0)
        };
        _proposalPanel.Controls.Add(proposalHeader);

        // Proposal grid
        _proposalGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None
        };
        SetupProposalGridColumns();
        _proposalPanel.Controls.Add(_proposalGrid);

        // Footer with summary and execute button
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            Padding = new Padding(8)
        };

        _summaryLabel = new Label
        {
            Text = "Selected: 0 items (0 MB)",
            AutoSize = true,
            Location = new Point(8, 15),
            Font = new Font("Segoe UI", 10)
        };
        footerPanel.Controls.Add(_summaryLabel);

        _executeButton = new Button
        {
            Text = "Execute Cleanup",
            Size = new Size(130, 35),
            Anchor = AnchorStyles.Right,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        _executeButton.Location = new Point(footerPanel.Width - _executeButton.Width - 16, 8);
        _executeButton.Click += ExecuteButton_Click;
        footerPanel.Controls.Add(_executeButton);

        // Quick action buttons
        var selectAllLowRisk = new Button
        {
            Text = "Select Low Risk",
            Size = new Size(110, 35),
            Anchor = AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        selectAllLowRisk.Location = new Point(_executeButton.Left - selectAllLowRisk.Width - 8, 8);
        selectAllLowRisk.Click += (s, e) => SelectByRisk(RiskLevel.Low, true);
        footerPanel.Controls.Add(selectAllLowRisk);

        var deselectAll = new Button
        {
            Text = "Deselect All",
            Size = new Size(100, 35),
            Anchor = AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        deselectAll.Location = new Point(selectAllLowRisk.Left - deselectAll.Width - 8, 8);
        deselectAll.Click += (s, e) => SelectAll(false);
        footerPanel.Controls.Add(deselectAll);

        _proposalPanel.Controls.Add(footerPanel);

        // Bring grid to front (added last, so need to reorder)
        _proposalGrid.BringToFront();

        _splitContainer.Panel2.Controls.Add(_proposalPanel);
        Controls.Add(_splitContainer);
    }

    private void SetupProposalGridColumns()
    {
        _proposalGrid.Columns.Clear();

        // Checkbox column
        var checkCol = new DataGridViewCheckBoxColumn
        {
            Name = "Selected",
            HeaderText = "",
            Width = 40,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        };
        _proposalGrid.Columns.Add(checkCol);

        // Path column
        _proposalGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Path",
            HeaderText = "Path",
            FillWeight = 40,
            ReadOnly = true
        });

        // Size column
        _proposalGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Size",
            HeaderText = "Size",
            Width = 80,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            ReadOnly = true
        });

        // Category column
        _proposalGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Category",
            HeaderText = "Category",
            Width = 100,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            ReadOnly = true
        });

        // Risk column
        _proposalGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Risk",
            HeaderText = "Risk",
            Width = 70,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            ReadOnly = true
        });

        // Reasoning column
        _proposalGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Reasoning",
            HeaderText = "Reasoning",
            FillWeight = 40,
            ReadOnly = true
        });

        // Event handlers
        _proposalGrid.CellValueChanged += (s, e) =>
        {
            if (e.ColumnIndex == 0) UpdateSummary();
        };
        _proposalGrid.CellFormatting += ProposalGrid_CellFormatting;
    }

    private async void InitializeWebView()
    {
        await _chatView.EnsureCoreWebView2Async();

        // Load the chat HTML
        var htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "chat.html");
        if (File.Exists(htmlPath))
        {
            _chatView.Source = new Uri(htmlPath);
        }
        else
        {
            // Fallback: load from embedded resource or show error
            _chatView.NavigateToString("<html><body><h2>Chat UI not found</h2></body></html>");
        }

        // Handle messages from JavaScript
        _chatView.WebMessageReceived += ChatView_WebMessageReceived;
    }

    private async void ChatView_WebMessageReceived(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var json = e.TryGetWebMessageAsString();
            var message = JsonSerializer.Deserialize<WebMessage>(json);

            if (message?.Type == "user_message" && message.Content != null)
            {
                await ProcessUserMessage(message.Content);
            }
            else if (message?.Type == "show_proposal")
            {
                ShowProposalPanel();
            }
        }
        catch (Exception ex)
        {
            await SendErrorToChat($"Error processing message: {ex.Message}");
        }
    }

    private async Task ProcessUserMessage(string userMessage)
    {
        try
        {
            // Subscribe to status updates
            _orchestrator.OnStatusUpdate += async (status) =>
            {
                await UpdateChatStatus(status);
            };

            // Run the orchestrator
            var proposal = await _orchestrator.ProcessRequestAsync(userMessage);

            if (proposal != null && proposal.Items.Count > 0)
            {
                // Populate the grid
                PopulateProposalGrid(proposal);

                // Notify chat UI
                var summary = $"Found **{proposal.Items.Count} items** totaling **{FormatBytes(proposal.TotalBytesRecoverable)}** that can be cleaned up.";
                await ExecuteJavaScript($"onProposalReady({JsonSerializer.Serialize(summary)})");
            }
            else
            {
                await SendAgentResponse("I couldn't find any files matching your request. Try being more specific about what you'd like to clean up.");
            }
        }
        catch (Exception ex)
        {
            await SendErrorToChat($"An error occurred: {ex.Message}");
        }
    }

    private void PopulateProposalGrid(CleanupProposal proposal)
    {
        _proposalGrid.Rows.Clear();

        foreach (var item in proposal.Items.OrderBy(i => i.Risk).ThenByDescending(i => i.SizeBytes))
        {
            var rowIndex = _proposalGrid.Rows.Add(
                item.SelectedByDefault,
                item.Path,
                FormatBytes(item.SizeBytes),
                item.Category,
                item.Risk.ToString(),
                item.Reasoning
            );

            // Store the full item in the row's Tag for later
            _proposalGrid.Rows[rowIndex].Tag = item;
        }

        UpdateSummary();
    }

    private void ShowProposalPanel()
    {
        _proposalPanel.Visible = true;
        _splitContainer.SplitterDistance = Math.Max(200, _splitContainer.Height - 300);
    }

    private void UpdateSummary()
    {
        long totalBytes = 0;
        int count = 0;

        foreach (DataGridViewRow row in _proposalGrid.Rows)
        {
            if (row.Cells["Selected"].Value is true && row.Tag is CleanupItem item)
            {
                totalBytes += item.SizeBytes;
                count++;
            }
        }

        _summaryLabel.Text = $"Selected: {count} items ({FormatBytes(totalBytes)})";
        _executeButton.Enabled = count > 0;
    }

    private void SelectByRisk(RiskLevel risk, bool selected)
    {
        foreach (DataGridViewRow row in _proposalGrid.Rows)
        {
            if (row.Tag is CleanupItem item && item.Risk == risk)
            {
                row.Cells["Selected"].Value = selected;
            }
        }
        UpdateSummary();
    }

    private void SelectAll(bool selected)
    {
        foreach (DataGridViewRow row in _proposalGrid.Rows)
        {
            row.Cells["Selected"].Value = selected;
        }
        UpdateSummary();
    }

    private void ProposalGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_proposalGrid.Columns[e.ColumnIndex].Name == "Risk" && e.Value != null)
        {
            var risk = e.Value.ToString();
            e.CellStyle.ForeColor = risk switch
            {
                "Low" => Color.Green,
                "Medium" => Color.DarkOrange,
                "High" => Color.Red,
                _ => Color.Black
            };
            e.CellStyle.Font = new Font(_proposalGrid.Font, FontStyle.Bold);
        }
    }

    private async void ExecuteButton_Click(object? sender, EventArgs e)
    {
        var selectedItems = new List<CleanupItem>();

        foreach (DataGridViewRow row in _proposalGrid.Rows)
        {
            if (row.Cells["Selected"].Value is true && row.Tag is CleanupItem item)
            {
                selectedItems.Add(item);
            }
        }

        if (selectedItems.Count == 0) return;

        var totalSize = FormatBytes(selectedItems.Sum(i => i.SizeBytes));
        var result = MessageBox.Show(
            $"Are you sure you want to delete {selectedItems.Count} items ({totalSize})?\n\nFiles will be moved to the Recycle Bin.",
            "Confirm Cleanup",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning
        );

        if (result == DialogResult.Yes)
        {
            await ExecuteCleanup(selectedItems);
        }
    }

    private async Task ExecuteCleanup(List<CleanupItem> items)
    {
        _executeButton.Enabled = false;
        var executor = new CleanupExecutor();

        int success = 0, failed = 0;

        foreach (var item in items)
        {
            try
            {
                await executor.MoveToRecycleBinAsync(item.Path);
                success++;

                // Remove from grid
                foreach (DataGridViewRow row in _proposalGrid.Rows)
                {
                    if (row.Tag == item)
                    {
                        _proposalGrid.Rows.Remove(row);
                        break;
                    }
                }
            }
            catch
            {
                failed++;
            }
        }

        UpdateSummary();

        var message = $"Cleanup complete! Deleted {success} items.";
        if (failed > 0) message += $" {failed} items could not be deleted (may be in use).";

        await SendAgentResponse(message);

        if (_proposalGrid.Rows.Count == 0)
        {
            _proposalPanel.Visible = false;
        }
    }

    // JavaScript interop helpers
    private async Task ExecuteJavaScript(string script)
    {
        if (_chatView.CoreWebView2 != null)
        {
            await _chatView.CoreWebView2.ExecuteScriptAsync(script);
        }
    }

    private async Task SendAgentResponse(string content)
    {
        var escaped = JsonSerializer.Serialize(content);
        await ExecuteJavaScript($"onAgentResponse({escaped})");
    }

    private async Task SendErrorToChat(string content)
    {
        var escaped = JsonSerializer.Serialize(content);
        await ExecuteJavaScript($"onError({escaped})");
    }

    private async Task UpdateChatStatus(string status)
    {
        var escaped = JsonSerializer.Serialize(status);
        await ExecuteJavaScript($"onStatusUpdate({escaped})");
    }

    private static string FormatBytes(long bytes)
    {
        string[] suffixes = ["B", "KB", "MB", "GB", "TB"];
        int order = 0;
        double size = bytes;

        while (size >= 1024 && order < suffixes.Length - 1)
        {
            order++;
            size /= 1024;
        }

        return $"{size:0.##} {suffixes[order]}";
    }

    // Message model for JS interop
    private record WebMessage(string Type, string? Content);
}
