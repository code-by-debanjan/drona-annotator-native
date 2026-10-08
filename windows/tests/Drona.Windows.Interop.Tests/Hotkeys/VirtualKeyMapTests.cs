using Drona.Core.Domain.Input;
using Drona.Windows.Interop.Hotkeys;
using Xunit;

namespace Drona.Windows.Interop.Tests.Hotkeys;

public class VirtualKeyMapTests
{
    [Theory]
    [InlineData(KeyCode.A, 0x41)]
    [InlineData(KeyCode.Z, 0x5A)]
    [InlineData(KeyCode.D0, 0x30)]
    [InlineData(KeyCode.D9, 0x39)]
    [InlineData(KeyCode.Escape, 0x1B)]
    [InlineData(KeyCode.Delete, 0x2E)]
    [InlineData(KeyCode.Comma, 0xBC)]
    [InlineData(KeyCode.Tab, 0x09)]
    [InlineData(KeyCode.F4, 0x73)]
    public void Maps_key_codes_to_virtual_key_codes(KeyCode key, uint expectedVk)
    {
        Assert.Equal(expectedVk, VirtualKeyMap.ToVirtualKey(key));
    }

    [Theory]
    [InlineData(ModifierKeys.None, 0u)]
    [InlineData(ModifierKeys.Alt, VirtualKeyMap.ModAlt)]
    [InlineData(ModifierKeys.Ctrl, VirtualKeyMap.ModControl)]
    [InlineData(ModifierKeys.Shift, VirtualKeyMap.ModShift)]
    [InlineData(ModifierKeys.Win, VirtualKeyMap.ModWin)]
    [InlineData(ModifierKeys.Ctrl | ModifierKeys.Shift, VirtualKeyMap.ModControl | VirtualKeyMap.ModShift)]
    public void Maps_modifier_combinations(ModifierKeys modifiers, uint expected)
    {
        Assert.Equal(expected, VirtualKeyMap.ToModifiers(modifiers));
    }
}
