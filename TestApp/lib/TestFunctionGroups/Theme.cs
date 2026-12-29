using System;
using nac.Forms;

namespace TestApp.lib.TestFunctionGroups;

public class Theme
{
    private static nac.Logging.Logger log = new();

    /*
     * ADD-08: dark/light theme toggle via the CheckBox control.
     *
     * + The stateless CheckBox(text, onToggled) reports every toggle --
     *   including the initial value when the form is built (Avalonia's
     *   GetObservable fires immediately on subscription), which keeps the
     *   checkbox and Form.IsDarkMode in sync.
     * + The status label shows the toggled state so the switch is observable
     *   in the TestApp even though nac.Forms' App.xaml currently loads
     *   Avalonia.Themes.Simple, which ships no dark variant (flipping the
     *   theme has no visual effect until the app uses a variant-aware theme,
     *   e.g. Avalonia's Fluent theme -- see nac.Forms/Form.Theme.cs).
     */

    public static void DarkMode_CheckboxToggle(Form f)
    {
        f.Model["DarkModeStatus"] = Form.IsDarkMode ? "on" : "off";

        f.Text("Dark Mode (Form.SetDarkMode / Form.IsDarkMode)")
            .CheckBox("Dark Mode", onToggled: isDark =>
            {
                Form.SetDarkMode(isDark);
                f.Model["DarkModeStatus"] = isDark ? "on" : "off";
                log.Info($"Dark mode toggled: {isDark}");
            })
            .Text("IsDarkMode: ")
            .TextFor("DarkModeStatus");
    }
}