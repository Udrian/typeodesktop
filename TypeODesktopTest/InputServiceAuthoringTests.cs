using System.Text.Json;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TypeD;
using TypeD.Code;
using TypeD.Helpers;
using TypeD.Models.Data;
using TypeD.Models.Data.Hooks;
using TypeD.Models.DTO;
using TypeD.Models.Interfaces;
using TypeD.Models.Providers.Interfaces;
using TypeDCore.Components;
using TypeDDesktop;
using TypeODesktopTest.Mock;
using TypeOEngine.Typedeaf.Core;
using TypeOEngine.Typedeaf.Core.Attributes;
using TypeOEngine.Typedeaf.Core.Engine;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares.Interfaces;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace TypeODesktopTest
{
    public class InputServiceAuthoringTests
    {
        private static Component Config(params InputAlias[] aliases)
        {
            var component = new Component();
            component.Properties.Add(new Property { Name = "Aliases", Value = aliases.ToList() });
            return component;
        }

        [Fact]
        public void KeyboardAliases_RoundTripAndGenerateEscapedNames()
        {
            var aliases = new List<InputAlias>
            {
                new() { Name = "jump \"high\"\n", Key = (int)KeyboardKey.Space }
            };
            var restored = JsonSerializer.Deserialize<List<InputAlias>>(JsonSerializer.Serialize(aliases));
            var code = Assert.Single(new KeyboardServiceTemplate().GetInitializationCode(Config(restored.ToArray()), "keyboard"));
            Assert.StartsWith("keyboard.SetKeyAlias(", code);
            Assert.Contains(JsonSerializer.Serialize(aliases[0].Name), code);
            Assert.Contains($"(TypeOEngine.Typedeaf.Desktop.Engine.Hardwares.KeyboardKey){(int)KeyboardKey.Space}", code);
        }

        [Fact]
        public void MouseAliases_GenerateActualMouseButtonValues()
        {
            var code = Assert.Single(new MouseServiceTemplate().GetInitializationCode(
                Config(new InputAlias { Name = "Fire", Key = (int)MouseButton.Right }), "mouse"));
            Assert.StartsWith("mouse.SetKeyAlias(", code);
            Assert.Contains($"(OpenTK.Windowing.GraphicsLibraryFramework.MouseButton){(int)MouseButton.Right}", code);
        }

        [Fact]
        public void InvalidAliases_AreRejectedDuringGeneration()
        {
            var template = new KeyboardServiceTemplate();
            Assert.Throws<InvalidOperationException>(() => template.GetInitializationCode(
                Config(new InputAlias { Name = "Jump", Key = (int)KeyboardKey.Space },
                    new InputAlias { Name = "Jump", Key = (int)KeyboardKey.A }), "ctx").ToList());
            Assert.Throws<InvalidOperationException>(() => template.GetInitializationCode(
                Config(new InputAlias { Name = " ", Key = (int)KeyboardKey.Space }), "ctx").ToList());
            Assert.Throws<InvalidOperationException>(() => template.GetInitializationCode(
                Config(new InputAlias { Name = "Jump", Key = int.MaxValue }), "ctx").ToList());
            Assert.Throws<InvalidOperationException>(() => template.GetInitializationCode(
                Config(new InputAlias { Name = "Jump", Key = (int)KeyboardKey.Unknown }), "ctx").ToList());
        }

        [Fact]
        public void ServiceNodes_AreOfferedUnderGameAndRoundTripThroughComponentProvider()
        {
            var resources = new TestResources();
            TypeDInit.Init(resources);
            resources.Get<ISaveModel>().Init(resources);
            resources.Get<IProjectModel>().Init(resources);
            resources.Get<IComponentModel>().Init(resources);
            var provider = resources.Get<IComponentProvider>();
            provider.Init(resources);
            var hooks = resources.Get<IHookModel>();
            hooks.AddHook<ExtractPropertiesHook>(hook =>
                hook.Properties.Add(new Property { Name = "ID", Type = typeof(string), Value = "" }));

            var initializerType = typeof(KeyboardServiceTemplate).Assembly.GetType("TypeDDesktop.TypeDDesktopInitializer", true);
            var initializer = (TypeDModuleInitializer)Activator.CreateInstance(initializerType);
            typeof(TypeDModuleInitializer).GetProperty("Resources").SetValue(initializer, resources);
            typeof(TypeDModuleInitializer).GetProperty("Hooks").SetValue(initializer, hooks);
            initializer.Initializer(null);
            try
            {
                var constructor = typeof(Project).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
                var projectData = JsonSerializer.Deserialize(
                    """{"ProjectName":"Game","CSSolutionPath":"Game.sln","CSProjName":"Game"}""",
                    constructor.GetParameters()[1].ParameterType);
                var project = (Project)constructor.Invoke(new[] { Path.GetTempPath(), projectData });
                var game = provider.CreateInstance(project, CoreComponent.GameComponent());
                var keyboard = provider.GetBaseTypeComponents().Single(c => c.FullName == typeof(KeyboardInputService).FullName);
                var mouse = provider.GetBaseTypeComponents().Single(c => c.FullName == typeof(MouseInputService).FullName);
                Assert.Equal(1, keyboard.Template.MaxInstancesPerParent);
                Assert.Equal(1, mouse.Template.MaxInstancesPerParent);
                var filter = new FilterHelper { ExactMatch = true };
                game.Template.ChildrenFilter(filter);
                Assert.False(filter.Filter(keyboard.FullName));
                Assert.False(filter.Filter(mouse.FullName));

                var instance = provider.CreateInstance(project, keyboard);
                instance.Properties.Single(p => p.Name == "Aliases").Value =
                    new List<InputAlias> { new() { Name = "Jump", Key = (int)KeyboardKey.Space } };
                var saved = JsonSerializer.Serialize(provider.CaptureNode(instance));
                var restored = provider.RestoreNode(project, JsonSerializer.Deserialize<ComponentChildDTO>(saved));
                var alias = Assert.Single((List<InputAlias>)restored.Properties.Single(p => p.Name == "Aliases").Value);
                Assert.Equal("Jump", alias.Name);
                Assert.Equal((int)KeyboardKey.Space, alias.Key);
                Assert.Equal(new[] { "Jump" }, ((IServiceEventFilter)restored.Template).GetAliases(restored));
                var mouseInstance = provider.CreateInstance(project, mouse);
                mouseInstance.Properties.Single(p => p.Name == "Aliases").Value =
                    new List<InputAlias> { new() { Name = "Fire", Key = (int)MouseButton.Right } };
                Assert.Equal(new[] { "Fire" }, ((IServiceEventFilter)mouseInstance.Template).GetAliases(mouseInstance));
                VerifyGeneratedGame(project, resources, restored, mouseInstance);
                VerifyGeneratedGraphs(project, provider, keyboard, mouse);
                game.Children.Add(instance);
                Assert.False(game.Template.CanAddChild(keyboard));
                Assert.True(game.Template.CanAddChild(mouse));
                foreach (var baseType in new[] { CoreComponent.EntityComponent(), CoreComponent.SceneComponent(), CoreComponent.LogicComponent() })
                {
                    var parent = provider.CreateInstance(project, baseType);
                    var childFilter = new FilterHelper { ExactMatch = true };
                    parent.Template.ChildrenFilter(childFilter);
                    Assert.False(childFilter.Filter(keyboard.FullName));
                    Assert.False(childFilter.Filter(mouse.FullName));
                    Assert.True(parent.Template.CanAddChild(keyboard));
                    parent.Children.Add(provider.CreateInstance(project, keyboard));
                    Assert.False(parent.Template.CanAddChild(keyboard));
                    Assert.True(parent.Template.CanAddChild(mouse));
                    if (baseType.FullName == CoreComponent.LogicComponent().FullName)
                        Assert.False(parent.Template.CanAddChild(CoreComponent.EntityComponent()));
                }
            }
            finally
            {
                initializer.Uninitializer();
            }
        }

        private static void VerifyGeneratedGraphs(Project project, IComponentProvider provider, Component keyboard, Component mouse)
        {
            Component Owner(string name, Component parent)
            {
                var owner = new Component { ClassName = name, Namespace = "InputGraph", BaseInheritedComponent = parent };
                var key = provider.CreateInstance(project, keyboard);
                var button = provider.CreateInstance(project, mouse);
                key.Properties.Single(p => p.Name == "ID").Value = "keyboard";
                button.Properties.Single(p => p.Name == "ID").Value = "mouse";
                owner.Children.AddRange(new[] { key, button });
                owner.EventGraph.Nodes.AddRange(new[]
                {
                    new EventGraphNode { Key = "keyboard", SignalAliases = new() { [$"KeyPressed:{typeof(KeyboardInputEvent).FullName}"] = "Jump" } },
                    new EventGraphNode { Key = "mouse", SignalAliases = new() { [$"ButtonPressed:{typeof(MouseInputEvent).FullName}"] = "Fire" } }
                });
                owner.EventGraph.Inputs.AddRange(new[]
                {
                    new EventGraphPort { Name = "ConfiguredKey", EventType = typeof(KeyboardInputEvent).FullName },
                    new EventGraphPort { Name = "ConfiguredMouse", EventType = typeof(MouseInputEvent).FullName }
                });
                owner.EventGraph.Connections.AddRange(new[]
                {
                    new EventConnection { Source = "keyboard", Signal = "KeyPressed", EventType = typeof(KeyboardInputEvent).FullName, Handler = "OnKey" },
                    new EventConnection { Source = "keyboard", Signal = "KeyPressed", SourceAlias = "Alternate", EventType = typeof(KeyboardInputEvent).FullName, Handler = "OnAlternateKey" },
                    new EventConnection { Source = "keyboard", Signal = "KeyPressed", SourceAlias = "", EventType = typeof(KeyboardInputEvent).FullName, Handler = "OnEveryKey" },
                    new EventConnection { Source = "keyboard", Signal = "KeyHeld", EventType = typeof(KeyboardInputEvent).FullName, Handler = "OnAnyKey" },
                    new EventConnection { Source = "mouse", Signal = "ButtonPressed", EventType = typeof(MouseInputEvent).FullName, Handler = "OnButton" },
                    new EventConnection { Source = "mouse", Signal = "ButtonPressed", SourceAlias = "Alternate", EventType = typeof(MouseInputEvent).FullName, Handler = "OnAlternateButton" },
                    new EventConnection { Source = "mouse", Signal = "ButtonPressed", SourceAlias = "", EventType = typeof(MouseInputEvent).FullName, Handler = "OnEveryButton" },
                    new EventConnection { Source = "mouse", Signal = "ButtonHeld", EventType = typeof(MouseInputEvent).FullName, Handler = "OnAnyButton" },
                    new EventConnection
                    {
                        Source = "mouse", Signal = "ButtonHeld", EventType = typeof(MouseInputEvent).FullName, Input = "ConfiguredKey",
                        PayloadValues = new() { ["Key"] = JsonSerializer.SerializeToElement(KeyboardKey.B) }
                    },
                    new EventConnection
                    {
                        Source = "keyboard", Signal = "KeyHeld", EventType = typeof(KeyboardInputEvent).FullName, Input = "ConfiguredMouse",
                        PayloadValues = new() { ["Button"] = JsonSerializer.SerializeToElement(MouseButton.Right) }
                    }
                });
                return owner;
            }

            var entity = new TestEntityCode(Owner("GraphEntity", CoreComponent.EntityComponent())).Output();
            var scene = new TestSceneCode(Owner("GraphScene", CoreComponent.SceneComponent())).Output();
            var logic = new TestLogicCode(Owner("GraphLogic", CoreComponent.LogicComponent())).Output();
            var handlers = string.Join(Environment.NewLine, new[] { "GraphEntity", "GraphScene", "GraphLogic" }.Select(name => $$"""
                namespace InputGraph
                {
                    public partial class {{name}}
                    {
                        public int KeyMatches, AlternateKeys, EveryKey, AnyKeys, ButtonMatches, AlternateButtons, EveryButton, AnyButtons;
                        public int ConfiguredKeys, ConfiguredButtons;
                        partial void Handle_ConfiguredKey(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputEvent e)
                        {
                            if (e.Key == global::TypeOEngine.Typedeaf.Desktop.Engine.Hardwares.KeyboardKey.B) ConfiguredKeys++;
                        }
                        partial void Handle_ConfiguredMouse(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputEvent e)
                        {
                            if (e.Button == global::OpenTK.Windowing.GraphicsLibraryFramework.MouseButton.Right) ConfiguredButtons++;
                        }
                        partial void OnKey(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputEvent e) { KeyMatches++; }
                        partial void OnAlternateKey(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputEvent e) { AlternateKeys++; }
                        partial void OnEveryKey(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputEvent e) { EveryKey++; }
                        partial void OnAnyKey(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputEvent e) { AnyKeys++; }
                        partial void OnButton(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputEvent e) { ButtonMatches++; }
                        partial void OnAlternateButton(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputEvent e) { AlternateButtons++; }
                        partial void OnEveryButton(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputEvent e) { EveryButton++; }
                        partial void OnAnyButton(global::TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputEvent e) { AnyButtons++; }
                    }
                }
                """));
            var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
                .Concat(new[] { typeof(TypeO).Assembly.Location, typeof(KeyboardInputService).Assembly.Location, typeof(MouseButton).Assembly.Location });
            var compilation = CSharpCompilation.Create("InputGraph" + Guid.NewGuid().ToString("N"),
                new[] { entity.User, entity.Generated, scene.User, scene.Generated, logic.User, logic.Generated, handlers }
                    .Select(source => CSharpSyntaxTree.ParseText(source)),
                paths.Distinct().Select(path => MetadataReference.CreateFromFile(path)),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using var output = new MemoryStream();
            var result = compilation.Emit(output);
            Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

            var assembly = Assembly.Load(output.ToArray());
            GraphGame.SceneType = assembly.GetType("InputGraph.GraphScene", true);
            GraphGame.EntityType = assembly.GetType("InputGraph.GraphEntity", true);
            GraphGame.LogicType = assembly.GetType("InputGraph.GraphLogic", true);
            var runtime = (TypeO)TypeO.Create<GraphGame>("input graph")
                .AddHardware<IKeyboardHardware, FakeKeyboardHardware>()
                .AddHardware<IMouseHardware, FakeMouseHardware>()
                .AddService<KeyboardInputService>().AddService<MouseInputService>();
            runtime.Start();
            foreach (var instance in ((GraphGame)runtime.Context.Game).Instances)
            {
                var type = instance.GetType();
                Assert.Equal(1, type.GetField("KeyMatches").GetValue(instance));
                Assert.Equal(1, type.GetField("AlternateKeys").GetValue(instance));
                Assert.Equal(2, type.GetField("EveryKey").GetValue(instance));
                Assert.Equal(2, type.GetField("AnyKeys").GetValue(instance));
                Assert.Equal(1, type.GetField("ButtonMatches").GetValue(instance));
                Assert.Equal(1, type.GetField("AlternateButtons").GetValue(instance));
                Assert.Equal(2, type.GetField("EveryButton").GetValue(instance));
                Assert.Equal(2, type.GetField("AnyButtons").GetValue(instance));
                Assert.Equal(2, type.GetField("ConfiguredKeys").GetValue(instance));
                Assert.Equal(2, type.GetField("ConfiguredButtons").GetValue(instance));
            }
        }

        public sealed class GraphGame : Game
        {
            public static Type SceneType, EntityType, LogicType;
            [TypeOInject] private KeyboardInputService Keyboard { get; set; }
            [TypeOInject] private MouseInputService Mouse { get; set; }
            public List<object> Instances { get; } = new();

            protected override void Initialize()
            {
                base.Initialize();
                Keyboard.SetKeyAlias("Jump", KeyboardKey.Space);
                Keyboard.SetKeyAlias("Alternate", KeyboardKey.A);
                Mouse.SetKeyAlias("Fire", MouseButton.Left);
                Mouse.SetKeyAlias("Alternate", MouseButton.Right);
                var scene = Scenes.CreateScene(SceneType);
                Instances.Add(scene);
                Instances.Add(scene.Entities.Create(EntityType, "entity"));
                Instances.Add(scene.Logics.Create(LogicType, "logic"));
                foreach (var key in new[] { KeyboardKey.Space, KeyboardKey.A })
                {
                    Keyboard.KeyPressed.Emit(new KeyboardInputEvent(key));
                    Keyboard.KeyHeld.Emit(new KeyboardInputEvent(key));
                }
                foreach (var button in new[] { MouseButton.Left, MouseButton.Right })
                {
                    Mouse.ButtonPressed.Emit(new MouseInputEvent(button));
                    Mouse.ButtonHeld.Emit(new MouseInputEvent(button));
                }
                Exit();
            }

            protected override void Cleanup() { }
            public override void Update(double dt) { }
            public override void Draw() { }
        }

        private sealed class TestEntityCode(Component component) : TypeDCore.Code.Entity.EntityCode(component)
        {
            public (string User, string Generated) Output()
            {
                Writer.TargetFile = TypeDFile;
                InitTypeDClass();
                Writer.TargetFile = BaseFile;
                InitClass();
                Generate();
                return (BaseFile.Output.ToString(), TypeDFile.Output.ToString());
            }
        }

        private sealed class TestSceneCode(Component component) : TypeDCore.Code.Scene.SceneCode(component)
        {
            public (string User, string Generated) Output()
            {
                Writer.TargetFile = TypeDFile;
                InitTypeDClass();
                Writer.TargetFile = BaseFile;
                InitClass();
                Generate();
                return (BaseFile.Output.ToString(), TypeDFile.Output.ToString());
            }
        }

        private sealed class TestLogicCode(Component component) : TypeDCore.Code.Logic.LogicCode(component)
        {
            public (string User, string Generated) Output()
            {
                Writer.TargetFile = TypeDFile;
                InitTypeDClass();
                Writer.TargetFile = BaseFile;
                InitClass();
                Generate();
                return (BaseFile.Output.ToString(), TypeDFile.Output.ToString());
            }
        }

        private static void VerifyGeneratedGame(Project project, IResourceModel resources, Component keyboard, Component mouse)
            {
                var game = new Component
                {
                    ClassName = "GeneratedGame",
                    Namespace = "Example",
                    BaseInheritedComponent = CoreComponent.GameComponent(),
                    Children = new List<Component> { keyboard, mouse }
                };
                var code = new TestGameCode(game);
                typeof(Codalyzer).GetProperty(nameof(Codalyzer.Project)).SetValue(code, project);
                typeof(Codalyzer).GetProperty(nameof(Codalyzer.Resources)).SetValue(code, resources);
                code.GenerateGame();
                Assert.Contains("private TypeOEngine.Typedeaf.Desktop.Engine.Services.KeyboardInputService KeyboardInputService { get; set; }", code.Output);
                Assert.Contains("private TypeOEngine.Typedeaf.Desktop.Engine.Services.MouseInputService MouseInputService { get; set; }", code.Output);
                Assert.Contains("KeyboardInputService.SetKeyAlias(", code.Output);
                Assert.Contains("MouseInputService.SetKeyAlias(", code.Output);
                Assert.DoesNotContain("__typeDServiceContext", code.Output);
                Assert.DoesNotContain(".GetService<", code.Output);
                var userCode = """
                    namespace Example
                    {
                        public partial class GeneratedGame
                        {
                            protected void InternalInitialize() { Exit(); }
                            protected void InternalCleanup() { base.Cleanup(); }
                        }
                    }
                    """;
                var frameworkPaths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))
                    .Split(Path.PathSeparator);
                var modulePaths = new[]
                {
                    typeof(TypeO).Assembly.Location,
                    typeof(KeyboardInputService).Assembly.Location,
                    typeof(MouseButton).Assembly.Location
                };
                var references = frameworkPaths.Concat(modulePaths).Distinct()
                    .Select(path => MetadataReference.CreateFromFile(path));
                var compilation = CSharpCompilation.Create("GeneratedInputGame",
                    new[] { CSharpSyntaxTree.ParseText(code.Output), CSharpSyntaxTree.ParseText(userCode) },
                    references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                using var assemblyBytes = new MemoryStream();
                var result = compilation.Emit(assemblyBytes);
                Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

                var gameType = Assembly.Load(assemblyBytes.ToArray()).GetType("Example.GeneratedGame", true);
                var runtime = (TypeO)typeof(TypeO).GetMethod(nameof(TypeO.Create)).MakeGenericMethod(gameType)
                    .Invoke(null, new object[] { "input-test" });
                runtime.AddHardware<IKeyboardHardware, FakeKeyboardHardware>()
                    .AddHardware<IMouseHardware, FakeMouseHardware>()
                    .AddService<KeyboardInputService>()
                    .AddService<MouseInputService>();
                ((FakeKeyboardHardware)runtime.Context.Hardwares[typeof(IKeyboardHardware)]).Down.Add(KeyboardKey.Space);
                ((FakeMouseHardware)runtime.Context.Hardwares[typeof(IMouseHardware)]).Down.Add(MouseButton.Right);
                runtime.Start();
                Assert.True(runtime.Context.GetService<KeyboardInputService>().IsDown("Jump"));
                Assert.True(runtime.Context.GetService<MouseInputService>().IsDown("Fire"));
            }

            private sealed class TestGameCode(Component component) : TypeDCore.Code.Game.GameCode(component)
            {
                public string Output => TypeDFile.Output.ToString();
                public void GenerateGame()
                {
                    TypeDFile.AutoGeneratedFile = false;
                    Writer.TargetFile = TypeDFile;
                    InitTypeDClass();
                    Generate();
                }
            }
        private sealed class TestResources : IResourceModel
        {
            private readonly List<object> _values = new();
            private readonly Dictionary<string, object> _keyed = new();
            public void Init(IResourceModel resources) { }
            public void Add(List<object> values) => _values.AddRange(values);
            public void Add(object value) => _values.Add(value);
            public void Add(string key, object value) => _keyed[key] = value;
            public void Add(List<Tuple<string, object>> values) { foreach (var value in values) Add(value.Item1, value.Item2); }
            public void Remove(string key) => _keyed.Remove(key);
            public T Get<T>(string key) where T : class => _keyed.TryGetValue(key, out var value) ? value as T : null;
            public T Get<T>() where T : class => _values.OfType<T>().FirstOrDefault();
        }
    }
}
