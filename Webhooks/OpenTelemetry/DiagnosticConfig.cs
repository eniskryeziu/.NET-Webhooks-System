using System.Diagnostics;

namespace Webhooks.OpenTelemetry
{
    internal static class DiagnosticConfig
    {
        internal static readonly ActivitySource Source = new("webhooks");
    }
}
