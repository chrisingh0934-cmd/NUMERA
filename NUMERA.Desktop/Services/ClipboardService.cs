using System.Runtime.InteropServices;
using System.Security;
using System.Windows;

namespace Numera.Desktop.Services;

public interface IClipboardService
{
    bool TryGetText(out string? text);

    bool TrySetText(string text);
}

/// <summary>Wraps the Windows clipboard and turns clipboard-busy or access errors into a simple result.</summary>
public sealed class WindowsClipboardService : IClipboardService
{
    public bool TryGetText(out string? text)
    {
        text = null;
        try
        {
            if (!Clipboard.ContainsText())
            {
                return true;
            }

            text = Clipboard.GetText();
            return true;
        }
        catch (Exception ex) when (IsClipboardException(ex))
        {
            return false;
        }
    }

    public bool TrySetText(string text)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (Exception ex) when (IsClipboardException(ex))
            {
                if (attempt == 2)
                {
                    return false;
                }

                Thread.Sleep(25);
            }
        }

        return false;
    }

    private static bool IsClipboardException(Exception exception)
    {
        return exception is COMException
            or ExternalException
            or InvalidOperationException
            or NotSupportedException
            or SecurityException;
    }
}
