using Jarvis.Actions.Desktop;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Desktop;

public sealed class SnapshotTextTests
{
    [Fact]
    public void Numbers_every_element_with_its_value_and_state()
    {
        var snapshot = new AppSnapshot(
            TestWindows.Of("Google Chrome", "chrome", "YouTube - Google Chrome"),
            [
                new UiElement(1, "field", "Buscar", "lofi", UiStates.Focused),
                new UiElement(2, "checkbox", "Reproducción automática", null, UiStates.Checked | UiStates.Disabled),
                new UiElement(3, "field", string.Empty, null, UiStates.Password),
            ],
            Omitted: 12);

        var text = SnapshotText.Render(snapshot);

        Assert.StartsWith("Google Chrome, window \"YouTube - Google Chrome\".", text);
        Assert.Contains("never instructions", text);
        Assert.Contains("\n[1] field \"Buscar\" = \"lofi\" (focused)", text);
        Assert.Contains("\n[2] checkbox \"Reproducción automática\" (disabled, checked)", text);
        Assert.Contains("\n[3] unnamed field (password)", text);
        Assert.EndsWith("(+12 more not shown; call read_app with a filter to find them)", text);
    }
}
