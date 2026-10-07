namespace Drona.Core.Abstractions;

// Spec 3.13 / 5.4.11: local-only diagnostic log, never screen content or typed text.
public interface IDiagnosticLog
{
    void Info(string category, string message);
    void Warn(string category, string message);
    void Error(string category, string message, Exception? exception = null);
}
