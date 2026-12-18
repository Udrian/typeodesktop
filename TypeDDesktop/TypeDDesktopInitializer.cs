using TypeD;
using TypeD.Models.Data;
using TypeD.Models.Data.Hooks;
using TypeD.Models.Interfaces;
using TypeD.Models.Providers.Interfaces;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;

namespace TypeDDesktop
{
    internal sealed class TypeDDesktopInitializer : TypeDModuleInitializer
    {
        private IComponentProvider ComponentProvider { get; set; }
        private IPropertyModel PropertyModel { get; set; }

        public override void Initializer(Project project)
        {
            ComponentProvider = Resources.Get<IComponentProvider>();
            PropertyModel = Resources.Get<IPropertyModel>();
            PropertyModel.Register(new InputAliasesDefinition());
            PropertyModel.RegisterTemplate(new InputAliasesTemplate());
            Hooks.AddHook<ExtractPropertiesHook>(ExtractProperties);
            ComponentProvider.AddBaseTypeComponent(ServiceComponent<KeyboardInputService>(new KeyboardServiceTemplate()));
            ComponentProvider.AddBaseTypeComponent(ServiceComponent<MouseInputService>(new MouseServiceTemplate()));
        }

        public override void Uninitializer()
        {
            ComponentProvider.RemoveBaseTypeComponent(ServiceComponent<KeyboardInputService>(new KeyboardServiceTemplate()));
            ComponentProvider.RemoveBaseTypeComponent(ServiceComponent<MouseInputService>(new MouseServiceTemplate()));
            Hooks.RemoveHook<ExtractPropertiesHook>(ExtractProperties);
            PropertyModel.Unregister(typeof(List<InputAlias>));
            PropertyModel.UnregisterTemplate(typeof(InputAliasesTemplate));
        }

        private static Component ServiceComponent<T>(TypeD.Components.ComponentTemplate template)
        {
            return new Component { ClassName = typeof(T).Name, Namespace = typeof(T).Namespace, Template = template, Icon = "game.png" };
        }

        private static void ExtractProperties(ExtractPropertiesHook hook)
        {
            if (!hook.Component.IsBasedOn(typeof(KeyboardInputService)) && !hook.Component.IsBasedOn(typeof(MouseInputService)))
                return;
            hook.Properties.Add(new Property
            {
                Name = "Aliases",
                Description = "Named inputs mapped to keyboard keys or mouse buttons.",
                Group = "Input",
                DeclaringTypeName = hook.Component.RootBaseComponent.FullName,
                Type = typeof(List<InputAlias>),
                Value = new List<InputAlias>(),
                GenerateCode = false
            });
        }
    }
}
