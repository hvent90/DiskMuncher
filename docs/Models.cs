namespace DiskCleanupAgent.UI;

// ============================================================================
// Models
// ============================================================================

public enum RiskLevel
{
    Low,
    Medium,
    High
}

public class CleanupItem
{
    public required string Path { get; set; }
    public long SizeBytes { get; set; }
    public required string Category { get; set; }
    public required string Reasoning { get; set; }
    public RiskLevel Risk { get; set; }
    public bool SelectedByDefault { get; set; }
}

public class CleanupProposal
{
    public required string Summary { get; set; }
    public List<CleanupItem> Items { get; set; } = [];
    public long TotalBytesRecoverable => Items.Sum(i => i.SizeBytes);
}

public class ScanResult
{
    public required string Goal { get; set; }
    public required string Summary { get; set; }
    public List<CleanupItem> Items { get; set; } = [];
    public bool Success { get; set; }
    public string? Error { get; set; }
}

// ============================================================================
// Orchestrator Agent (stub - replace with Semantic Kernel implementation)
// ============================================================================

public class OrchestratorAgent
{
    public event Action<string>? OnStatusUpdate;

    private readonly ILlmService _llmService;
    private readonly SearchAgent _searchAgent;

    public OrchestratorAgent(ILlmService llmService)
    {
        _llmService = llmService;
        _searchAgent = new SearchAgent(llmService);
    }

    public async Task<CleanupProposal?> ProcessRequestAsync(string userRequest)
    {
        // This is a stub implementation
        // In the real implementation, this would:
        // 1. Send the request to the LLM
        // 2. LLM decides which searches to dispatch
        // 3. Aggregate results into a proposal

        OnStatusUpdate?.Invoke("Analyzing your request...");
        await Task.Delay(500);

        OnStatusUpdate?.Invoke("Scanning temp files...");
        var tempResult = await _searchAgent.ExecuteAsync("Find temporary files older than 7 days");

        OnStatusUpdate?.Invoke("Checking browser caches...");
        var cacheResult = await _searchAgent.ExecuteAsync("Find browser cache files");

        OnStatusUpdate?.Invoke("Looking for large files...");
        var largeResult = await _searchAgent.ExecuteAsync("Find files larger than 100MB in Downloads");

        OnStatusUpdate?.Invoke("Building cleanup proposal...");
        await Task.Delay(300);

        var allItems = new List<CleanupItem>();
        allItems.AddRange(tempResult.Items);
        allItems.AddRange(cacheResult.Items);
        allItems.AddRange(largeResult.Items);

        if (allItems.Count == 0) return null;

        return new CleanupProposal
        {
            Summary = $"Found {allItems.Count} items that can be safely removed.",
            Items = allItems
        };
    }
}

// ============================================================================
// Search Agent (stub - replace with Semantic Kernel implementation)
// ============================================================================

public class SearchAgent
{
    private readonly ILlmService _llmService;

    public SearchAgent(ILlmService llmService)
    {
        _llmService = llmService;
    }

    public async Task<ScanResult> ExecuteAsync(string goal)
    {
        // Stub: In real implementation, this would:
        // 1. Send goal to LLM
        // 2. LLM calls file system tools
        // 3. Return aggregated results

        await Task.Delay(300); // Simulate work

        // Return mock data for demonstration
        var items = GenerateMockItems(goal);

        return new ScanResult
        {
            Goal = goal,
            Summary = $"Found {items.Count} items",
            Items = items,
            Success = true
        };
    }

    private List<CleanupItem> GenerateMockItems(string goal)
    {
        // Mock data for UI testing
        if (goal.Contains("temp", StringComparison.OrdinalIgnoreCase))
        {
            return
            [
                new CleanupItem
                {
                    Path = @"C:\Users\User\AppData\Local\Temp\old_installer_cache",
                    SizeBytes = 524_288_000,
                    Category = "TempFile",
                    Reasoning = "Temporary folder not accessed in 45 days",
                    Risk = RiskLevel.Low,
                    SelectedByDefault = true
                },
                new CleanupItem
                {
                    Path = @"C:\Windows\Temp\crash_dumps",
                    SizeBytes = 156_000_000,
                    Category = "TempFile",
                    Reasoning = "Old crash dumps from 3 months ago",
                    Risk = RiskLevel.Low,
                    SelectedByDefault = true
                }
            ];
        }
        else if (goal.Contains("cache", StringComparison.OrdinalIgnoreCase))
        {
            return
            [
                new CleanupItem
                {
                    Path = @"C:\Users\User\AppData\Local\Google\Chrome\User Data\Default\Cache",
                    SizeBytes = 892_000_000,
                    Category = "BrowserCache",
                    Reasoning = "Chrome browser cache",
                    Risk = RiskLevel.Low,
                    SelectedByDefault = true
                },
                new CleanupItem
                {
                    Path = @"C:\Users\User\AppData\Local\Microsoft\Edge\User Data\Default\Cache",
                    SizeBytes = 345_000_000,
                    Category = "BrowserCache",
                    Reasoning = "Edge browser cache",
                    Risk = RiskLevel.Low,
                    SelectedByDefault = true
                }
            ];
        }
        else if (goal.Contains("large", StringComparison.OrdinalIgnoreCase))
        {
            return
            [
                new CleanupItem
                {
                    Path = @"C:\Users\User\Downloads\windows_setup.iso",
                    SizeBytes = 5_400_000_000,
                    Category = "LargeFile",
                    Reasoning = "Large ISO file, not accessed in 90 days",
                    Risk = RiskLevel.Medium,
                    SelectedByDefault = false
                },
                new CleanupItem
                {
                    Path = @"C:\Users\User\Downloads\game_installer.exe",
                    SizeBytes = 2_100_000_000,
                    Category = "OldInstaller",
                    Reasoning = "Installer file from 6 months ago",
                    Risk = RiskLevel.Medium,
                    SelectedByDefault = false
                },
                new CleanupItem
                {
                    Path = @"C:\Users\User\Documents\Projects\old_backup.zip",
                    SizeBytes = 1_800_000_000,
                    Category = "LargeFile",
                    Reasoning = "Large archive in Documents folder",
                    Risk = RiskLevel.High,
                    SelectedByDefault = false
                }
            ];
        }

        return [];
    }
}

// ============================================================================
// Cleanup Executor
// ============================================================================

public class CleanupExecutor
{
    public async Task MoveToRecycleBinAsync(string path)
    {
        await Task.Run(() =>
        {
            // Use Shell32 to move to Recycle Bin
            // This is safer than permanent deletion
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin
            );
        });
    }

    public async Task PermanentDeleteAsync(string path)
    {
        await Task.Run(() =>
        {
            if (File.Exists(path))
                File.Delete(path);
            else if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        });
    }
}

// ============================================================================
// LLM Service Interface
// ============================================================================

public interface ILlmService
{
    Task<string> CompleteAsync(string systemPrompt, string userMessage, IEnumerable<ToolDefinition>? tools = null);
}

public class ToolDefinition
{
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required object Parameters { get; set; }
}

// Stub implementation for testing
public class MockLlmService : ILlmService
{
    public Task<string> CompleteAsync(string systemPrompt, string userMessage, IEnumerable<ToolDefinition>? tools = null)
    {
        return Task.FromResult("Mock response");
    }
}
