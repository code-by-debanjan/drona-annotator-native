namespace Drona.Wpf.Overlay;

// Lets the overlay window activate itself while text is being typed (Scenario 12 wires this to real
// Win32 activation); a text box otherwise cannot receive keyboard focus in a click-through overlay.
public interface ITextInputHost
{
    void BeginTextInput();

    void EndTextInput();
}
