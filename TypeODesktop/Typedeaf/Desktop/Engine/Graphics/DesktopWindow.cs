using TypeOEngine.Typedeaf.Core.Attributes;
using TypeOEngine.Typedeaf.Core.Common;
using TypeOEngine.Typedeaf.Core.Engine;
using TypeOEngine.Typedeaf.Core.Engine.Graphics.Interfaces;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;

namespace TypeOEngine.Typedeaf.Desktop
{
    namespace Engine.Graphics
    {
        /// <summary>
        /// Abstract base class for Desktop windows that can be positioned and in windowed mode
        /// </summary>
        public abstract class DesktopWindow : TypeOObject, IWindow
        {
            /// <summary>
            /// Window position
            /// </summary>
            public abstract Vec2i Position { get; set; }
            /// <summary>
            /// Determines if the window should be in fullscreen
            /// </summary>
            public abstract bool Fullscreen { get; set; }
            /// <summary>
            /// Determines if the window should be without border
            /// </summary>
            public abstract bool Borderless { get; set; }
            /// <inheritdoc/>
            public abstract string Title { get; set; }
            /// <summary>Gets or sets the drawable client area size, excluding window decorations.</summary>
            public abstract Vec2i Size { get; set; }
            /// <inheritdoc/>
            public ICanvas Canvas { get; set; }

            // Services
            /// <summary>
            /// Gets or sets the service used to create canvases for this window.
            /// </summary>
            [TypeOInject]
            protected WindowService WindowService { get; set; }

            /// <summary>
            /// Initialize the Desktop Window
            /// </summary>
            /// <param name="title">Desktop window title</param>
            /// <param name="position">Desktop position for the window</param>
            /// <param name="size">Window size</param>
            /// <param name="fullscreen">Window fullscreen</param>
            /// <param name="borderless">Window borders</param>
            public abstract void Set(string title, Vec2i position, Vec2i size, bool fullscreen = false, bool borderless = false);

            /// <inheritdoc/>
            protected override void Initialize()
            {
                Canvas = WindowService.CreateCanvas(this);
            }

            /// <inheritdoc/>
            protected override void Cleanup()
            {
            }
        }
    }
}
