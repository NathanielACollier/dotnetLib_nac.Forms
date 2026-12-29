using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-08: SetDarkMode/IsDarkMode express and reflect a dark/light
     * preference.
     *
     * WHY THIS TEST ONLY ASSERTS IsDarkMode
     *  SetDarkMode also asks the current Application for the matching theme
     *  variant (Application.RequestedThemeVariant).  That request cannot be
     *  observed in the headless test session: nac.Forms' App.xaml loads
     *  Avalonia.Themes.Simple, which ships no dark/light variants, so the
     *  headless app reports RequestedThemeVariant == Default no matter what is
     *  requested -- verified by setting the property directly, with the same
     *  result.  The visual effect therefore requires a variant-aware theme
     *  (e.g. Avalonia's Fluent theme) added app-side; see
     *  docs/AGENTS_nacFormsAdditions.md (ADD-08).  IsDarkMode is the part of
     *  the API that is verifiable headless.
     *
     * _darkMode is static, so this test leaves it in a sane (light) state.
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessTheme"
     */
    [TestClass]
    public class HeadlessThemeTests
    {
        [TestMethod]
        public void SetDarkMode_TrueThenFalse_ReflectsInIsDarkMode()
        {
            using var headless = HeadlessForm.Create();
            headless.Build(f => f.Text("theme probe"));

            headless.Run(() => Form.SetDarkMode(true));
            Assert.IsTrue(Form.IsDarkMode, "SetDarkMode(true) must set IsDarkMode");

            headless.Run(() => Form.SetDarkMode(false));
            Assert.IsFalse(Form.IsDarkMode, "SetDarkMode(false) must clear IsDarkMode");
        }
    }
}