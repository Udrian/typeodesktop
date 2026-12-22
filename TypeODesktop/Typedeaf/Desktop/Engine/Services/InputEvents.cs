using OpenTK.Windowing.GraphicsLibraryFramework;
using TypeOEngine.Typedeaf.Core.Engine.Events;
using TypeOEngine.Typedeaf.Core.Attributes;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;

namespace TypeOEngine.Typedeaf.Desktop.Engine.Services
{
    /// <summary>Describes a physical keyboard input.</summary>
    public sealed class KeyboardInputEvent : TypeOEvent
    {
        /// <summary>Creates a configurable keyboard payload with an unknown key.</summary>
        public KeyboardInputEvent() : this(KeyboardKey.Unknown) { }
        /// <summary>Creates an event for the specified key.</summary>
        public KeyboardInputEvent(KeyboardKey key) => Key = key;
        /// <summary>Gets or sets the physical key.</summary>
        [TypeOProperty("Physical keyboard key.", KeyboardKey.Unknown, Group = "Input")]
        public KeyboardKey Key { get; set; }
    }

    /// <summary>Describes a physical mouse button input.</summary>
    public sealed class MouseInputEvent : TypeOEvent
    {
        /// <summary>Creates a configurable mouse payload with the left button.</summary>
        public MouseInputEvent() : this(MouseButton.Left) { }
        /// <summary>Creates an event for the specified button.</summary>
        public MouseInputEvent(MouseButton button) => Button = button;
        /// <summary>Gets or sets the physical button.</summary>
        [TypeOProperty("Physical mouse button.", MouseButton.Left, Group = "Input")]
        public MouseButton Button { get; set; }
    }
}
