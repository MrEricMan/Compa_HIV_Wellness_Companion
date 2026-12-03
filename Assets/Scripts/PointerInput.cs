using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Single place to read "the pointer" with the new Input System.
/// Pointer.current is whichever pointing device was used last, so this works
/// the same for a mouse, a pen and a finger on a touchscreen.
/// </summary>
public static class PointerInput
{
    /// <summary>Screen position of the pointer in pixels (last known position if nothing is pressed).</summary>
    public static Vector2 Position
    {
        get
        {
            var pointer = Pointer.current;
            return pointer != null ? pointer.position.ReadValue() : Vector2.zero;
        }
    }

    /// <summary>True on the frame a mouse button, pen tip or finger went down.</summary>
    public static bool PressedThisFrame
    {
        get
        {
            var pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame;
        }
    }

    /// <summary>True while a mouse button, pen tip or finger is down.</summary>
    public static bool IsPressed
    {
        get
        {
            var pointer = Pointer.current;
            return pointer != null && pointer.press.isPressed;
        }
    }
}
