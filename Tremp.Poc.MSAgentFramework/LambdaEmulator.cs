using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Tremp.Poc.MSAgentFramework;

public static class LambdaEmulator
{
    public static async Task<string> Execute(
        string sessionId,
        string userInput,
        Func<Workflow> workflowFactory,
        TimeSpan sessionTtl,
        CheckpointManager checkpointManager,
        ICheckpointStore<JsonElement> checkpointStore)
    {
        if (string.IsNullOrWhiteSpace(userInput))
            return string.Empty;

        if (IsConversationExpired(sessionId, sessionTtl))
        {
            DeleteConversation(sessionId);
            DeleteCheckpointsForRun(sessionId);
            return "[DEBUG] Session expired (> 1h). Starting a new workflow.\n";
        }

        var existingMessages = await ConversationStore.LoadAsync(sessionId);
        var lastCheckpoint = await TryGetLastCheckpointAsync(checkpointStore, sessionId);

        var workflow = workflowFactory();
        Checkpointed<StreamingRun> checkpointedRun;

        if (lastCheckpoint is null)
        {
            checkpointedRun = await InProcessExecution.StreamAsync(
                workflow,
                existingMessages,
                checkpointManager,
                sessionId);
        }
        else
        {
            checkpointedRun = await InProcessExecution.ResumeStreamAsync(
                workflow,
                lastCheckpoint,
                checkpointManager,
                sessionId);
        }

        var userMessage = new ChatMessage(ChatRole.User, userInput);
        await checkpointedRun.Run.TrySendMessageAsync(userMessage);

        await checkpointedRun.Run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        if (checkpointedRun.LastCheckpoint is not null)
        {
            Console.WriteLine($"[DEBUG] Last checkpoint id: {checkpointedRun.LastCheckpoint.CheckpointId}");
        }

        List<ChatMessage> finalMessages = new(existingMessages) { userMessage };

        await foreach (WorkflowEvent evt in checkpointedRun.Run.WatchStreamAsync())
        {
            if (evt is WorkflowOutputEvent output &&
                output.Data is List<ChatMessage> list)
            {
                finalMessages = list;
                break;
            }
        }

        await ConversationStore.SaveAsync(sessionId, finalMessages);

        var lastAssistant = finalMessages
            .LastOrDefault(m =>
                m.Role == ChatRole.Assistant &&
                !string.IsNullOrWhiteSpace(m.Text));

        if (lastAssistant is not null)
            return lastAssistant.Text;

        return "[no assistant response]";
    }

    private static string GetConversationFilePath(string sessionId) =>
        Path.Combine(
            AppContext.BaseDirectory,
            "conversations",
            $"{sessionId}.json");

    private static bool IsConversationExpired(string sessionId, TimeSpan ttl)
    {
        var path = GetConversationFilePath(sessionId);

        if (!File.Exists(path))
            return false;

        var lastWriteUtc = File.GetLastWriteTimeUtc(path);
        var nowUtc = DateTime.UtcNow;

        return lastWriteUtc < nowUtc - ttl;
    }

    private static async Task<CheckpointInfo?> TryGetLastCheckpointAsync(
        ICheckpointStore<JsonElement> store,
        string runId)
    {
        var index = await store.RetrieveIndexAsync(runId).ConfigureAwait(false);
        return index?.LastOrDefault();
    }

    private static void DeleteConversation(string sessionId)
    {
        var path = GetConversationFilePath(sessionId);

        if (File.Exists(path))
        {
            try
            {
                File.Delete(path);
            }
            catch { }
        }
    }

    private static void DeleteCheckpointsForRun(string runId)
    {
        var dir = new DirectoryInfo("checkpoints");
        if (!dir.Exists)
            return;

        var files = dir.GetFiles($"{runId}_*.json");
        foreach (var file in files)
        {
            try
            {
                file.Delete();
            }
            catch { }
        }
    }
}