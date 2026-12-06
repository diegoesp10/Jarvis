namespace Jarvis.Core.Tools;

public interface IUserConfirmation
{
    Task<bool> ConfirmAsync(string question, CancellationToken ct);
}
