namespace CryptoDashboard.Commands;

/// <summary>
/// A user action with what a button needs to show it. Buttons bind to a command instead of a handler, so the
/// behaviour lives in a class that can be unit tested without rendering anything.
/// </summary>
public interface ICommand
{
    /// <summary>Text shown on the button.</summary>
    string Label { get; }

    /// <summary>Tooltip that explains what the command does.</summary>
    string Hint { get; }

    /// <summary>CSS classes of the icon shown on the button.</summary>
    string Icon { get; }

    /// <summary>Whether the command can run in the current state.</summary>
    bool IsEnabled { get; }

    bool IsDisabled => !IsEnabled;

    /// <summary>Runs the command. Does nothing while the command is disabled.</summary>
    Task OnExecuteAsync();
}
