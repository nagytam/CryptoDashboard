using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ChatMessage = CryptoDashboard.Application.Assistant.ChatMessage;
using Syncfusion.Blazor.InteractiveChat;
using CryptoDashboard.Application.Assistant;

namespace CryptoDashboard.Components;

public partial class AssistantChat
{
    /// <summary>The model's view of the conversation: user questions, replies, tool calls and results.</summary>
    private readonly List<ChatMessage> _history = [];

    /// <summary>Null while the model is being asked; then its availability word, "available" when it can answer.</summary>
    private string? _availability;

    protected override async Task OnInitializedAsync()
    {
        _availability = await ChatModel.GetAvailabilityAsync();
    }

    private async Task OnPromptRequested(AssistViewPromptRequestedEventArgs args)
    {
        var question = args.Prompt?.Trim();
        if (string.IsNullOrEmpty(question))
        {
            return;
        }

        var historyLength = _history.Count;
        _history.Add(ChatMessage.User(question));

        try
        {
            args.Response = await Assistant.AskAsync(_history);
        }
        catch (Exception exception)
        {
            // Drop the part of this exchange the model never finished, so the next question starts clean.
            _history.RemoveRange(historyLength, _history.Count - historyLength);
            // The HTTP transport is always reported as available, so a failure of the endpoint shows up here.
            var hint = ChatModel.RunsInBrowser
                ? ""
                : " Check that the GeminiNano endpoint is running and its settings are correct; the AI model page explains the configuration.";
            args.Response = $"The assistant could not answer: {exception.Message}{hint}";
        }
    }
}
