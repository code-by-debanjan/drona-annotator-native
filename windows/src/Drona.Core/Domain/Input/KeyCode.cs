namespace Drona.Core.Domain.Input;

// OS-agnostic key identity (no Win32 virtual-key codes here; the Interop layer maps to those).
public enum KeyCode
{
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    Escape,
    Delete,
    Comma,
    Tab,
    F4,
}
