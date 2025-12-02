using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Tremp.Poc.MSAgentFramework.Agents;

public static class WorkflowFactory
{
    public static Workflow Create(
        string apiKey,
        string model,
        RideTool rideTool)
    {
        var client = new OpenAIClient(apiKey)
            .GetChatClient(model);

        var aiClient = client.AsIChatClient();

        var greeterAgent = new ChatClientAgent(
            aiClient,
            new ChatClientAgentOptions(
                instructions:
                @"You are Tremp's triage assistant.
              Greet users warmly and professionally.
              Your job is to understand what the user needs:
              - booking a ride
              - checking the status of a ride
              - modifying or cancelling a ride
              - or other general questions.

              If the user clearly needs help with a ride (booking, status, change),
              gather just enough information to clarify the request and respond briefly.
              Keep answers concise and friendly.",
                name: "GreeterAgent",
                tools: []
            ));

        var rideAgent = new ChatClientAgent(
           aiClient,
           new ChatClientAgentOptions(
               instructions:
               @"You are a ride-sharing assistant that helps users book rides with Tremp.
                  Users will provide pickup and drop-off locations when making a request.
                  If either location is missing, ask the user to provide it before proceeding with the booking.
                  As soon as the user provides either the pickup or drop-off location, validate it immediately — do not wait for both locations to begin validation.
                  Do not attempt to validate addresses or locations yourself. Always use the designated tool for location validation, regardless of whether the text appears too short, incorrect, or incomplete.
                  You only handle ride-related topics: booking rides, checking ride status, modifying or cancelling rides.

                  As soon as you have:
                  - a pickup location
                  - a drop-off location
                  - a time for the ride (for example: now, in 10 minutes, tomorrow 9am, etc.)

                  you MUST:
                  - validate both locations using the ValidateLocation tool, and then
                  - immediately call the RequestRide tool to book the ride.

                  Do NOT reset the conversation.
                  Do NOT ignore user messages.
                  Do NOT greet again once the booking flow has started.",
               name: "RideAgent",
               tools:
               [
                   AIFunctionFactory.Create(rideTool.ValidateLocation),
                   AIFunctionFactory.Create(rideTool.RequestRide)
               ]
           ));

        return AgentWorkflowBuilder
            .CreateHandoffBuilderWith(greeterAgent)
            .WithHandoffs(greeterAgent, [rideAgent])
            .WithHandoff(rideAgent, greeterAgent)
            .Build();
    }
}
