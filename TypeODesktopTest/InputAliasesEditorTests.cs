using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using TypeD.Models.Data;
using TypeD.ViewModel;
using TypeDDesktop;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;
using MouseButton = OpenTK.Windowing.GraphicsLibraryFramework.MouseButton;

namespace TypeODesktopTest
{
    public static class InputEditorTestApp
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    public class InputAliasesEditorTests
    {
        [Theory]
        [InlineData(true, "A", (int)KeyboardKey.A)]
        [InlineData(false, "Right", (int)MouseButton.Right)]
        public async Task Editor_AddsEditsValidatesAndRemovesAliases(bool keyboard, string keyName, int keyValue)
        {
            using var ui = HeadlessUnitTestSession.StartNew(typeof(InputEditorTestApp));
            await ui.Dispatch(() =>
            {
                var service = keyboard ? typeof(KeyboardInputService) : typeof(MouseInputService);
                var component = new Component { ClassName = service.Name, Namespace = service.Namespace };
                var property = new Property { Name = "Aliases", Type = typeof(List<InputAlias>), Value = new List<InputAlias>() };
                PropertyEditorSession session = null;
                var node = new PropertyNode(component, property, (_, value) =>
                {
                    property.Value = value;
                    typeof(PropertyEditorSession).GetMethod("RaiseChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(session, null);
                });
                var template = new InputAliasesTemplate();
                session = new PropertyEditorSession(component, property, node, template);
                var editor = (UserControl)template.CreateEditor(session);
                var panel = (StackPanel)((ScrollViewer)editor.Content).Content;
                var error = (TextBlock)panel.Children[0];
                var rows = (StackPanel)panel.Children[1];
                var add = (Button)panel.Children[2];

                add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                var first = (StackPanel)rows.Children[0];
                var name = (TextBox)first.Children[0];
                name.Text = "Jump";
                name.RaiseEvent(new FocusChangedEventArgs(InputElement.LostFocusEvent));
                ((ComboBox)first.Children[1]).SelectedItem = keyName;
                Dispatcher.UIThread.RunJobs();
                var alias = Assert.Single((List<InputAlias>)property.Value);
                Assert.Equal("Jump", alias.Name);
                Assert.Equal(keyValue, alias.Key);

                add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                var second = (StackPanel)rows.Children[1];
                var duplicate = (TextBox)second.Children[0];
                duplicate.Text = "Jump";
                duplicate.RaiseEvent(new FocusChangedEventArgs(InputElement.LostFocusEvent));
                Assert.Contains("unique", error.Text);
                Assert.NotEqual("Jump", ((List<InputAlias>)property.Value)[1].Name);
                ((Button)second.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                Assert.Single((List<InputAlias>)property.Value);
            }, CancellationToken.None);
        }
    }
}
