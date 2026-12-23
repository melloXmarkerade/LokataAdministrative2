using System.Text.Json;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.JSInterop;

namespace LokataAdministrative2.Tests
{
    /// <summary>Stands in for the browser: records the pop-ups that would be shown, and confirms them right away.</summary>
    public class Browser : IJSRuntime
    {
        public List<string> Alerts { get; } = new();

        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => InvokeAsync<T>(identifier, CancellationToken.None, args);

        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (args is [Guid alert, ..])
            {
                Alerts.Add(string.Join(" ", args.Select(a => JsonSerializer.Serialize(a))));
                SweetAlertService.ReceiveFireResult(alert.ToString(), new SweetAlertResult { IsConfirmed = true });
            }
            return ValueTask.FromResult(default(T)!);
        }
    }
}
