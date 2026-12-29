namespace nac.Forms
{
    public partial class Form
    {
        /*
         * Dark/light theme switch.
         *
         * NOTE: nac.Forms' App.xaml currently loads Avalonia.Themes.Simple's
         * SimpleTheme, which does not ship a dark variant -- flipping
         * RequestedThemeVariant has no visual effect until the app uses a
         * variant-aware theme (e.g. Avalonia's Fluent theme, which can be
         * added app-side via the NewForm(beforeAppBuilderInit) hook or
         * _Extend_AccessApp).  This API exists so the switch is available and
         * forward-compatible; see docs/AGENTS_nacFormsAdditions.md (ADD-08).
         */
        private static bool? _darkMode;   // null = no preference expressed yet

        public static bool IsDarkMode => _darkMode ?? false;


        public static void SetDarkMode(bool dark)
        {
            _darkMode = dark;
            ApplyThemeVariant();
        }


        // applies the pending preference to an app (default: the current one)
        internal static void ApplyThemeVariant(Avalonia.Application app = null)
        {
            if (!_darkMode.HasValue)
            {
                return; // no preference was ever expressed
            }

            app ??= Avalonia.Application.Current;

            if (app != null)
            {
                app.RequestedThemeVariant = _darkMode.Value
                    ? Avalonia.Styling.ThemeVariant.Dark
                    : Avalonia.Styling.ThemeVariant.Light;
            }
        }
    }
}
