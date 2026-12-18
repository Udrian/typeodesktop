using OpenTK.Windowing.GraphicsLibraryFramework;
using TypeOEngine.Typedeaf.Core.Engine.Events;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;

namespace TypeOEngine.Typedeaf.Desktop.Engine.Services
{
    /// <summary>Describes a physical keyboard input.</summary>
    public sealed class KeyboardInputEvent : TypeOEvent
    {
        /// <summary>Creates an event for the specified key.</summary>
        public KeyboardInputEvent(KeyboardKey key) => Key = key;
        /// <summary>Gets the physical key.</summary>
        public KeyboardKey Key { get; }
    }

    /// <summary>Describes a physical mouse button input.</summary>
    public sealed class MouseInputEvent : TypeOEvent
    {
        /// <summary>Creates an event for the specified button.</summary>
        public MouseInputEvent(MouseButton button) => Button = button;
        /// <summary>Gets the physical button.</summary>
        public MouseButton Button { get; }
    }
}
