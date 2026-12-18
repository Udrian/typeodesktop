using OpenTK.Windowing.GraphicsLibraryFramework;
using TypeODesktopTest.Mock;
using TypeOEngine.Typedeaf.Core;
using TypeOEngine.Typedeaf.Core.Attributes;
using TypeOEngine.Typedeaf.Core.Engine;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares;
using TypeOEngine.Typedeaf.Desktop.Engine.Hardwares.Interfaces;
using TypeOEngine.Typedeaf.Desktop.Engine.Services;

namespace TypeODesktopTest;

public class InputEventTests
{
    [Fact]
    public void PhysicalEventsCoverTransitionsHeldAndAliasMatches()
    {
        var runtime = (TypeO)TypeO.Create<InputEventGame>("input events")
            .AddHardware<IKeyboardHardware, FakeKeyboardHardware>()
            .AddHardware<IMouseHardware, FakeMouseHardware>()
            .AddService<KeyboardInputService>()
            .AddService<MouseInputService>();
        runtime.Start();
        var game = (InputEventGame)runtime.Context.Game;

        Assert.Equal(new[] { KeyboardKey.Space, KeyboardKey.A }, game.KeysPressed);
        Assert.Equal(new[] { KeyboardKey.A, KeyboardKey.Space }, game.KeysReleased);
        Assert.Equal(3, game.KeysHeld.Count);
        Assert.Equal(new[] { MouseButton.Left, MouseButton.Right }, game.ButtonsPressed);
        Assert.Equal(new[] { MouseButton.Right, MouseButton.Left }, game.ButtonsReleased);
        Assert.Equal(3, game.ButtonsHeld.Count);
        Assert.Equal((1, 2, 1), (game.AliasKeyPressed, game.AliasKeyHeld, game.AliasKeyReleased));
        Assert.Equal((1, 2, 1), (game.AliasButtonPressed, game.AliasButtonHeld, game.AliasButtonReleased));
        Assert.False(game.UnknownKeyboardAliasMatched);
        Assert.False(game.UnknownMouseAliasMatched);
    }

    public class InputEventGame : Game
    {
        [TypeOInject] private KeyboardInputService Keyboard { get; set; }
        [TypeOInject] private MouseInputService Mouse { get; set; }
        [TypeOInject] private IKeyboardHardware KeyboardHardware { get; set; }
        [TypeOInject] private IMouseHardware MouseHardware { get; set; }
        public List<KeyboardKey> KeysPressed { get; } = new();
        public List<KeyboardKey> KeysHeld { get; } = new();
        public List<KeyboardKey> KeysReleased { get; } = new();
        public List<MouseButton> ButtonsPressed { get; } = new();
        public List<MouseButton> ButtonsHeld { get; } = new();
        public List<MouseButton> ButtonsReleased { get; } = new();
        public int AliasKeyPressed, AliasKeyHeld, AliasKeyReleased;
        public int AliasButtonPressed, AliasButtonHeld, AliasButtonReleased;
        public bool UnknownKeyboardAliasMatched, UnknownMouseAliasMatched;
        private int _frame;

        protected override void Initialize()
        {
            base.Initialize();
            Keyboard.SetKeyAlias("Jump", KeyboardKey.Space);
            Mouse.SetKeyAlias("Fire", MouseButton.Left);
            UnknownKeyboardAliasMatched = Keyboard.MatchesKeyAlias("Missing", KeyboardKey.Space);
            UnknownMouseAliasMatched = Mouse.MatchesKeyAlias("Missing", MouseButton.Left);
            Events.SubscribeTo(Keyboard.KeyPressed, e => { KeysPressed.Add(e.Key); if (Keyboard.MatchesKeyAlias("Jump", e.Key)) AliasKeyPressed++; });
            Events.SubscribeTo(Keyboard.KeyHeld, e => { KeysHeld.Add(e.Key); if (Keyboard.MatchesKeyAlias("Jump", e.Key)) AliasKeyHeld++; });
            Events.SubscribeTo(Keyboard.KeyReleased, e => { KeysReleased.Add(e.Key); if (Keyboard.MatchesKeyAlias("Jump", e.Key)) AliasKeyReleased++; });
            Events.SubscribeTo(Mouse.ButtonPressed, e => { ButtonsPressed.Add(e.Button); if (Mouse.MatchesKeyAlias("Fire", e.Button)) AliasButtonPressed++; });
            Events.SubscribeTo(Mouse.ButtonHeld, e => { ButtonsHeld.Add(e.Button); if (Mouse.MatchesKeyAlias("Fire", e.Button)) AliasButtonHeld++; });
            Events.SubscribeTo(Mouse.ButtonReleased, e => { ButtonsReleased.Add(e.Button); if (Mouse.MatchesKeyAlias("Fire", e.Button)) AliasButtonReleased++; });
            ((FakeKeyboardHardware)KeyboardHardware).Down.UnionWith(new[] { KeyboardKey.Space, KeyboardKey.A });
            ((FakeMouseHardware)MouseHardware).Down.UnionWith(new object[] { MouseButton.Left, MouseButton.Right });
        }

        public override void Update(double dt)
        {
            var keyboard = (FakeKeyboardHardware)KeyboardHardware;
            var mouse = (FakeMouseHardware)MouseHardware;
            keyboard.OldDown.Clear();
            keyboard.OldDown.UnionWith(keyboard.Down);
            mouse.OldDown.Clear();
            mouse.OldDown.UnionWith(mouse.Down);
            if (_frame++ == 0)
            {
                keyboard.Down.Remove(KeyboardKey.A);
                mouse.Down.Remove(MouseButton.Right);
            }
            else if (_frame == 2)
            {
                keyboard.Down.Clear();
                mouse.Down.Clear();
            }
            else
                Exit();
        }

        public override void Draw() { }
        protected override void Cleanup() { }
    }
}
