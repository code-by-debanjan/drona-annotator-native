namespace Drona.Windows.Interop.Hotkeys;

// Puts RegisterHotKey/UnregisterHotKey behind an interface so WindowsHotkeyService's scope and
// suspend/resume bookkeeping can be tested with a fake that counts registrations (Roadmap
// Scenario 14 plan step 1).
public interface IHotkeyNativeApi
{
    // Returns null on success, or the Win32 error code (Marshal.GetLastWin32Error()) on failure -
    // in particular ERROR_HOTKEY_ALREADY_REGISTERED (1409).
    int? RegisterHotKey(nint hwnd, int id, uint fsModifiers, uint vk);

    void UnregisterHotKey(nint hwnd, int id);
}
