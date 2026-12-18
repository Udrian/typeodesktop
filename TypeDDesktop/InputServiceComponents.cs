using System.Text.Json;
using TypeD.Code;
using TypeD.Components;
using TypeD.Helpers;
using TypeD.Models.Data;
using TypeDCore.Components;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;
using MouseButton = OpenTK.Windowing.GraphicsLibraryFramework.MouseButton;

namespace TypeDDesktop
{
    /// <summary>A named keyboard key or mouse button.</summary>
    public sealed class InputAlias
    {
        /// <summary>The name used by game code to query this input.</summary>
        public string Name { get; set; }
        /// <summary>The underlying key or button value.</summary>
        public int Key { get; set; }
    }

    /// <summary>Component templates for game-owned service configuration.</summary>
    public abstract class InputServiceTemplate<TCode> : ComponentTemplate<TCode>, IGameServiceTemplate, IServiceEventFilter where TCode : ComponentTypeCode
    {
        internal const string AliasesProperty = "Aliases";
        protected abstract Type ServiceType { get; }
        protected abstract Type KeyType { get; }
        /// <inheritdoc/>
        public override bool CanHaveChildren => false;
        /// <inheritdoc/>
        public override int MaxInstancesPerParent => 1;
        /// <inheritdoc/>
        public override void ChildrenFilter(FilterHelper filter) => filter.ExcludeAll = true;

        /// <inheritdoc/>
        public bool SupportsAliasFilter(string signalName) =>
            ServiceType == typeof(KeyboardInputService)
                ? signalName is nameof(KeyboardInputService.KeyPressed) or nameof(KeyboardInputService.KeyReleased) or nameof(KeyboardInputService.KeyHeld)
                : signalName is nameof(MouseInputService.ButtonPressed) or nameof(MouseInputService.ButtonReleased) or nameof(MouseInputService.ButtonHeld);

        /// <inheritdoc/>
        public IEnumerable<string> GetAliases(Component component) =>
            component.Properties.FirstOrDefault(p => p.Name == AliasesProperty)?.Value is List<InputAlias> aliases
                ? aliases.Where(alias => alias != null && !string.IsNullOrWhiteSpace(alias.Name)).Select(alias => alias.Name)
                : Enumerable.Empty<string>();

        /// <inheritdoc/>
        public string AliasFilterCode(string signalName, string serviceExpression, string eventExpression, string alias)
        {
            if (!SupportsAliasFilter(signalName))
                throw new InvalidOperationException($"Signal '{signalName}' does not support an input alias.");
            var property = ServiceType == typeof(KeyboardInputService) ? "Key" : "Button";
            return $"{serviceExpression}.MatchesKeyAlias({JsonSerializer.Serialize(alias)}, {eventExpression}.{property})";
        }

        /// <inheritdoc/>
        public IEnumerable<string> GetInitializationCode(Component component, string serviceExpression)
        {
            var value = component.Properties.FirstOrDefault(p => p.Name == AliasesProperty)?.Value;
            if (value is not List<InputAlias> aliases)
                throw new InvalidOperationException($"Missing aliases for {ServiceType.Name}.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var alias in aliases)
            {
                if (alias == null || string.IsNullOrWhiteSpace(alias.Name) || !names.Add(alias.Name))
                    throw new InvalidOperationException($"Aliases for {ServiceType.Name} must have unique, non-empty names.");
                if (!Enum.IsDefined(KeyType, alias.Key) || (KeyType == typeof(KeyboardKey) && alias.Key == (int)KeyboardKey.Unknown))
                    throw new InvalidOperationException($"Invalid key value {alias.Key} for {ServiceType.Name}.");
                yield return $"{serviceExpression}.SetKeyAlias({JsonSerializer.Serialize(alias.Name)}, ({KeyType.FullName}){alias.Key});";
            }
        }
    }

    /// <summary>Keyboard service configuration node.</summary>
    public sealed class KeyboardServiceTemplate : InputServiceTemplate<KeyboardServiceCode>
    {
        /// <inheritdoc/>
        protected override Type ServiceType => typeof(KeyboardInputService);
        /// <inheritdoc/>
        protected override Type KeyType => typeof(KeyboardKey);
    }

    /// <summary>Mouse service configuration node.</summary>
    public sealed class MouseServiceTemplate : InputServiceTemplate<MouseServiceCode>
    {
        /// <inheritdoc/>
        protected override Type ServiceType => typeof(MouseInputService);
        /// <inheritdoc/>
        protected override Type KeyType => typeof(MouseButton);
    }

    /// <summary>Code placeholder for the keyboard service node; the game emits its configuration.</summary>
    public sealed class KeyboardServiceCode(Component component) : ComponentTypeCode(component)
    {
        /// <inheritdoc/>
        public override Type TypeOBaseType => typeof(KeyboardInputService);
        /// <inheritdoc/>
        protected override void InitClass() { }
        /// <inheritdoc/>
        protected override void InitTypeDClass() { }
    }

    /// <summary>Code placeholder for the mouse service node; the game emits its configuration.</summary>
    public sealed class MouseServiceCode(Component component) : ComponentTypeCode(component)
    {
        /// <inheritdoc/>
        public override Type TypeOBaseType => typeof(MouseInputService);
        /// <inheritdoc/>
        protected override void InitClass() { }
        /// <inheritdoc/>
        protected override void InitTypeDClass() { }
    }
}
