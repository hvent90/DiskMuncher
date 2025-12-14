namespace DiskCleanupAgent.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Create services
        // In production, you'd use the real Anthropic or Azure OpenAI service
        var llmService = new MockLlmService();
        var orchestrator = new OrchestratorAgent(llmService);

        // Run the app
        Application.Run(new MainForm(orchestrator));
    }
}
