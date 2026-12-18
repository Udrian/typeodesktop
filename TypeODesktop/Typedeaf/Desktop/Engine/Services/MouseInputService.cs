using TypeOEngine.Typedeaf.Core.Attributes;
using TypeOEngine.Typedeaf.Core.Common;
using TypeOEngine.Typedeaf.Core.Engine.Services;
using TypeOEngine.Typedeaf.Core.Engine.Services.Input;
using TypeOEngine.Typedeaf.Core.Engine.Events;
using TypeOEngine.Typedeaf.Core.Interfaces;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares.Interfaces;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace TypeOEngine.Typedeaf.Desktop
{
    namespace Engine.Services
    {
        /// <summary>Service that exposes mouse position, wheel and button state.</summary>
        public class MouseInputService : Service, IUpdatable
        {
            private static readonly MouseButton[] Buttons =
            {
                MouseButton.Button1, MouseButton.Button2, MouseButton.Button3, MouseButton.Button4,
                MouseButton.Button5, MouseButton.Button6, MouseButton.Button7, MouseButton.Button8
            };

            /// <summary>Raised when a physical mouse button is pressed.</summary>
            [TypeOEvent]
            public EventSignal<MouseInputEvent> ButtonPressed { get; private set; }
            /// <summary>Raised when a physical mouse button is released.</summary>
            [TypeOEvent]
            public EventSignal<MouseInputEvent> ButtonReleased { get; private set; }
            /// <summary>Raised each frame while a physical mouse button is held.</summary>
            [TypeOEvent]
            public EventSignal<MouseInputEvent> ButtonHeld { get; private set; }

            bool IUpdatable.Pause { get; set; }

            void IUpdatable.Update(double dt)
            {
                foreach (var button in Buttons)
                {
                    if (MouseHardware.CurrentButtonDownEvent(button))
                    {
                        if (MouseHardware.OldButtonUpEvent(button))
                            ButtonPressed.Emit(new MouseInputEvent(button));
                        ButtonHeld.Emit(new MouseInputEvent(button));
                    }
                    else if (MouseHardware.CurrentButtonUpEvent(button) && MouseHardware.OldButtonDownEvent(button))
                        ButtonReleased.Emit(new MouseInputEvent(button));
                }
            }

            /// <summary>Checks whether a physical button matches a configured alias; unknown aliases do not match.</summary>
            public bool MatchesKeyAlias(object alias, MouseButton button)
            {
                return KeyConverter.ContainsInput(alias) && Equals(KeyConverter.GetKey(alias), button);
            }

            /// <summary>Gets or sets the mouse hardware.</summary>
            [TypeOInject]
            protected IMouseHardware MouseHardware { get; set; }

            /// <summary>Gets or sets the converter that maps input aliases to hardware buttons.</summary>
            protected KeyConverter KeyConverter { get; set; }


            /// <summary>Gets the current mouse position.</summary>
            public Vec2 MousePosition { get { return MouseHardware.CurrentMousePosition; } }
            /// <summary>Gets the mouse movement since the previous frame.</summary>
            public Vec2 MousePositionRelative { get { return MouseHardware.CurrentMousePosition - MouseHardware.OldMousePosition; } }

            /// <summary>Gets the current scroll wheel position.</summary>
            public Vec2 WheelPosition { get { return MouseHardware.CurrentWheelPosition; } }
            /// <summary>Gets the scroll wheel movement since the previous frame.</summary>
            public Vec2 WheelPositionRelative { get { return MouseHardware.CurrentWheelPosition - MouseHardware.OldWheelPosition; } }

            /// <inheritdoc/>
            protected override void Initialize()
            {
                KeyConverter = new KeyConverter();
            }

            /// <inheritdoc/>
            protected override void Cleanup()
            {
            }

            /// <summary>Maps an input to a hardware mouse button.</summary>
            /// <param name="input">The input to alias.</param>
            /// <param name="key">The mouse button it maps to.</param>
            public void SetKeyAlias(object input, object key)
            {
                KeyConverter.SetKeyAlias(input, key);
            }

            /// <summary>
            /// Removes a key alias.
            /// </summary>
            /// <param name="input">The key alias to remove.</param>
            public void RemoveKeyAlias(object input)
            {
                KeyConverter.RemoveKeyAlias(input);
            }

            /// <summary>
            /// Clears all key aliases registered with the key converter.
            /// </summary>
            public void ClearKeyAliases()
            {
                KeyConverter.ClearKeyAliases();
            }

            /// <summary>Determines whether the input is currently held down.</summary>
            /// <param name="input">The input to check.</param>
            /// <returns><c>true</c> if the input is down.</returns>
            public bool IsDown(object input)
            {
                if(!KeyConverter.ContainsInput(input)) return false;

                return MouseHardware.CurrentButtonDownEvent(KeyConverter.GetKey(input));
            }
            /// <summary>Determines whether the input was pressed this frame.</summary>
            /// <param name="input">The input to check.</param>
            /// <returns><c>true</c> if the input went down this frame.</returns>
            public bool IsPressed(object input)
            {
                if(!KeyConverter.ContainsInput(input)) return false;

                return MouseHardware.CurrentButtonDownEvent(KeyConverter.GetKey(input)) && MouseHardware.OldButtonUpEvent(KeyConverter.GetKey(input));
            }
            /// <summary>Determines whether the input was released this frame.</summary>
            /// <param name="input">The input to check.</param>
            /// <returns><c>true</c> if the input went up this frame.</returns>
            public bool IsReleased(object input)
            {
                if(!KeyConverter.ContainsInput(input)) return false;

                return MouseHardware.CurrentButtonUpEvent(KeyConverter.GetKey(input)) && MouseHardware.OldButtonDownEvent(KeyConverter.GetKey(input));
            }
        }
    }
}
