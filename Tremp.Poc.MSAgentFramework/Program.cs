using System;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;
using Microsoft.Agents.AI.Workflows;
using Tremp.Poc.MSAgentFramework.Agents;
using Tremp.Poc.MSAgentFramework.DependencyInyection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using System.IO;

namespace Tremp.Poc.MSAgentFramework;

static class Program
{
    private const string API_KEY = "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";
    private const string MODEL = "gpt-4o";

    private const string UserRunId = "demo-user-1";
    private static readonly TimeSpan SessionTtl = TimeSpan.FromHours(1);

    static async Task Main(string[] args)
    {
        Console.WriteLine("POC - MICROSOFT AGENT FRAMEWORK FOR TREMP");

        var services = ToolServiceRegistry.Build();

        var toolHost = services.GetRequiredService<RideTool>();

        Func<Workflow> workflowFactory = () =>
            WorkflowFactory.Create(API_KEY, MODEL, toolHost);

        var checkpointDirectory = new DirectoryInfo("checkpoints");
        if (!checkpointDirectory.Exists)
        {
            checkpointDirectory.Create();
        }

        var checkpointStore = new FileSystemJsonCheckpointStore(checkpointDirectory);
        var checkpointManager = CheckpointManager.CreateJson(checkpointStore);

        await Ejecutar(workflowFactory, checkpointManager, checkpointStore);

        Console.ReadKey();
        Console.Clear();
    }

    public static async Task Ejecutar(
        Func<Workflow> workflowFactory,
        CheckpointManager checkpointManager,
        ICheckpointStore<System.Text.Json.JsonElement> checkpointStore)
    {
        Console.WriteLine("POC: Handoff Workflow (Greeter <-> Ride)");
        Console.WriteLine("Mode Lambda Emulator stateless");
        Console.WriteLine();

        while (true)
        {
            Console.Write("You: ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            var response = await LambdaEmulator.Execute(
                UserRunId,
                input,
                workflowFactory,
                SessionTtl,
                checkpointManager,
                checkpointStore);

            Console.WriteLine();
            Console.WriteLine($"Assistant: {response}");
            Console.WriteLine();
        }
    }
}