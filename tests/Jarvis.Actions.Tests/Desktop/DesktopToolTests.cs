using Jarvis.Actions.Desktop;
using Jarvis.Actions.Tests.Fakes;
using Jarvis.Core.Vision;

namespace Jarvis.Actions.Tests.Desktop;

public sealed class DesktopToolTests
{
    private static readonly DesktopWindow WhatsApp = TestWindows.Of("WhatsApp", "WhatsApp.Root", "WhatsApp");
    private static readonly DesktopWindow KeePass = TestWindows.Of("KeePassXC", "KeePassXC", "Claves.kdbx - KeePassXC");

    private readonly FakeDesktop desktop = new(WhatsApp, KeePass);
    private readonly DesktopGuard guard = TestDesktopOptions.Guard("KeePass");

    public DesktopToolTests()
    {
        desktop.Elements.AddRange(
        [
            new UiElement(1, "field", "Buscar un chat", null, UiStates.None),
            new UiElement(2, "field", "Escribe un mensaje", null, UiStates.None),
            new UiElement(3, "button", "Enviar", null, UiStates.None),
            new UiElement(4, "list item", "Ana", null, UiStates.None),
            new UiElement(5, "field", "Contraseña", null, UiStates.Password),
        ]);
    }

    [Fact]
    public async Task Reads_the_app_the_user_named()
    {
        var result = await ToolRunner.RunAsync(new ReadAppTool(desktop, guard), """{"app":"whatsapp"}""");

        Assert.Equal(["read WhatsApp"], desktop.Actions);
        Assert.Contains("[4] list item \"Ana\"", result);
    }

    [Fact]
    public async Task Does_not_read_a_protected_app()
    {
        var result = await ToolRunner.RunAsync(new ReadAppTool(desktop, guard), """{"app":"keepass"}""");

        Assert.Empty(desktop.Actions);
        Assert.Contains("protected", result);
    }

    [Fact]
    public async Task Says_so_when_no_window_matches()
    {
        var result = await ToolRunner.RunAsync(new ReadAppTool(desktop, guard), """{"app":"photoshop"}""");

        Assert.Contains("No open window matches 'photoshop'", result);
    }

    [Fact]
    public async Task Clicks_everyday_elements_without_asking()
    {
        var confirmation = new ScriptedConfirmation(true);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new ClickElementTool(desktop), """{"id":4,"kind":"double_click"}""", confirmation);

        Assert.Empty(confirmation.Questions);
        Assert.Equal("click 4 DoubleClick", desktop.Actions[^1]);
    }

    [Theory]
    [InlineData(true, "click 3 Click")]
    [InlineData(false, "read WhatsApp")]
    public async Task Asks_before_clicking_a_sensitive_button(bool confirmed, string lastAction)
    {
        var confirmation = new ScriptedConfirmation(confirmed);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new ClickElementTool(desktop), """{"id":3}""", confirmation);

        Assert.Equal(["¿Pulso «Enviar» en WhatsApp?"], confirmation.Questions);
        Assert.Equal(lastAction, desktop.Actions[^1]);
    }

    [Fact]
    public async Task Element_numbers_need_a_read_first()
    {
        var result = await ToolRunner.RunAsync(new ClickElementTool(desktop), """{"id":3}""");

        Assert.Empty(desktop.Actions);
        Assert.Contains("There is no element 3", result);
    }

    [Fact]
    public async Task Searches_without_asking()
    {
        var confirmation = new ScriptedConfirmation(true);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new TypeTextTool(desktop), """{"text":"Ana","id":1,"pressEnter":true}""", confirmation);

        Assert.Empty(confirmation.Questions);
        Assert.Equal("type 1 Ana enter", desktop.Actions[^1]);
    }

    [Theory]
    [InlineData(true, "type 2 Hola enter")]
    [InlineData(false, "read WhatsApp")]
    public async Task Asks_before_sending_a_message(bool confirmed, string lastAction)
    {
        var confirmation = new ScriptedConfirmation(confirmed);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new TypeTextTool(desktop), """{"text":"Hola","id":2,"pressEnter":true}""", confirmation);

        Assert.Equal(["¿Escribo «Hola» y lo envío en WhatsApp?"], confirmation.Questions);
        Assert.Equal(lastAction, desktop.Actions[^1]);
    }

    [Fact]
    public async Task Typing_without_enter_needs_no_confirmation()
    {
        var confirmation = new ScriptedConfirmation(false);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new TypeTextTool(desktop), """{"text":"Hola","id":2,"replaceExisting":true}""", confirmation);

        Assert.Equal("type 2 Hola replacing", desktop.Actions[^1]);
    }

    [Fact]
    public async Task Never_types_into_a_password_field()
    {
        await ReadWhatsAppAsync();

        var result = await ToolRunner.RunAsync(new TypeTextTool(desktop), """{"text":"secreto","id":5}""");

        Assert.Equal("read WhatsApp", desktop.Actions[^1]);
        Assert.Contains("never types passwords", result);
    }

    [Fact]
    public async Task Asks_before_pressing_enter_outside_a_search_field()
    {
        var confirmation = new ScriptedConfirmation(true);
        await ReadWhatsAppAsync();
        desktop.Focused = desktop.Element(2);

        await ToolRunner.RunAsync(new PressKeysTool(desktop), """{"keys":"enter"}""", confirmation);

        Assert.Equal(["¿Pulso enter en WhatsApp?"], confirmation.Questions);
        Assert.Equal("press ENTER", desktop.Actions[^1]);
    }

    [Fact]
    public async Task Presses_shortcuts_without_asking()
    {
        var confirmation = new ScriptedConfirmation(false);
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new PressKeysTool(desktop), """{"keys":"ctrl+f"}""", confirmation);

        Assert.Empty(confirmation.Questions);
        Assert.Equal("press CONTROL+KEY_F", desktop.Actions[^1]);
    }

    [Fact]
    public async Task Keys_need_an_app_to_control()
    {
        var result = await ToolRunner.RunAsync(new PressKeysTool(desktop), """{"keys":"ctrl+f"}""");

        Assert.Empty(desktop.Actions);
        Assert.Contains("Read the app first", result);
    }

    [Fact]
    public async Task Scrolls_a_bounded_number_of_steps()
    {
        await ReadWhatsAppAsync();

        await ToolRunner.RunAsync(new ScrollTool(desktop), """{"direction":"up","times":500}""");

        Assert.Equal("scroll  Up 30", desktop.Actions[^1]);
    }

    [Fact]
    public async Task Answers_questions_about_a_screenshot_of_the_app()
    {
        var vision = new FakeVision("Suena Lofi Girl.");

        var result = await ToolRunner.RunAsync(new LookAtScreenTool(desktop, guard, vision), """{"question":"¿Qué suena?","app":"whatsapp"}""");

        Assert.Equal(["capture WhatsApp"], desktop.Actions);
        Assert.Equal(["3 bytes: ¿Qué suena?"], vision.Questions);
        Assert.Equal([ImageKind.Screenshot], vision.Kinds);
        Assert.Contains("Suena Lofi Girl.", result);
    }

    [Fact]
    public async Task Does_not_look_at_a_protected_app()
    {
        var vision = new FakeVision("secret");

        var result = await ToolRunner.RunAsync(new LookAtScreenTool(desktop, guard, vision), """{"question":"¿Qué pone?","app":"keepass"}""");

        Assert.Empty(desktop.Actions);
        Assert.Empty(vision.Questions);
        Assert.Contains("protected", result);
    }

    [Fact]
    public async Task Lists_the_open_windows_and_marks_the_protected_ones()
    {
        var result = await ToolRunner.RunAsync(new ListWindowsTool(desktop, guard), "{}");

        Assert.Equal("Open windows: WhatsApp: \"WhatsApp\"; KeePassXC: \"Claves.kdbx - KeePassXC\" (protected)", result);
    }

    private Task ReadWhatsAppAsync() => ToolRunner.RunAsync(new ReadAppTool(desktop, guard), """{"app":"whatsapp"}""");
}
