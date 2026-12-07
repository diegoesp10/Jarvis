using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Settings;

internal sealed record OpenSettingsArguments([Description("The page of Windows Settings to open.")] SettingsPage Page);

internal sealed class OpenSettingsTool(IShellLauncher shell) : AssistantTool<OpenSettingsArguments>
{
    public override string Name => "open_settings";

    public override string Description =>
        "Opens a page of Windows Settings, such as display, sound, Bluetooth, Wi-Fi, apps, startup apps, power, storage or Windows Update.";

    protected override Task<string> ExecuteAsync(OpenSettingsArguments args, ToolContext context, CancellationToken ct)
    {
        shell.Open(UriOf(args.Page));
        return Task.FromResult($"Opened the {args.Page} page of Windows Settings.");
    }

    public static string UriOf(SettingsPage page) => "ms-settings:" + page switch
    {
        SettingsPage.Display => "display",
        SettingsPage.Sound => "sound",
        SettingsPage.Bluetooth => "bluetooth",
        SettingsPage.Network => "network-status",
        SettingsPage.Wifi => "network-wifi",
        SettingsPage.Apps => "appsfeatures",
        SettingsPage.DefaultApps => "defaultapps",
        SettingsPage.StartupApps => "startupapps",
        SettingsPage.Notifications => "notifications",
        SettingsPage.Power => "powersleep",
        SettingsPage.Storage => "storagesense",
        SettingsPage.WindowsUpdate => "windowsupdate",
        SettingsPage.Privacy => "privacy",
        SettingsPage.Personalization => "personalization",
        SettingsPage.Background => "personalization-background",
        SettingsPage.Mouse => "mousetouchpad",
        SettingsPage.Keyboard => "typing",
        SettingsPage.DateTime => "dateandtime",
        SettingsPage.Language => "regionlanguage",
        SettingsPage.Accounts => "yourinfo",
        SettingsPage.Taskbar => "taskbar",
        SettingsPage.About => "about",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };
}
