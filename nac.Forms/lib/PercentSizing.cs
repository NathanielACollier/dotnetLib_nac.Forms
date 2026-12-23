using Avalonia;
using Avalonia.Controls;

namespace nac.Forms.lib
{
    /**
     * Carries percent-based sizing from a styled control to the parent
     * Grid-based container that places it.
     *
     * WHY THIS EXISTS
     *  Avalonia's Control.Width/Height are pixels only -- there is no
     *  percentage on a control.  Proportional sizing lives on a Grid's
     *  Row/ColumnDefinitions via GridLength star units:
     *  new GridLength(25, GridUnitType.Star) is the XAML "25*" -- a share of
     *  the available space (4 siblings at 25 each => 25% of the width each).
     *
     *  So when a Style says widthPercent/heightPercent (either as
     *  new Style { widthPercent = 25 } or "width: 25%" in a CSS style
     *  string), styleUtil can't put it on the control -- it marks the
     *  control here, and the containers that build grids turn the mark into
     *  a star-sized row/column:
     *    + widthPercent  -> HorizontalGroup's ColumnDefinitions
     *    + heightPercent -> VerticalGroup's RowDefinitions and the host grid's rows
     *
     *  0 (the default) means "no percent requested".  Percent values are
     *  proportional shares among siblings (like star units), not strict CSS
     *  percentages when mixed with fixed-size siblings.
     */
    public static class PercentSizing
    {
        public static readonly AttachedProperty<int> WidthPercentProperty =
            AvaloniaProperty.RegisterAttached<Control, int>("WidthPercent", typeof(Control), 0);

        public static readonly AttachedProperty<int> HeightPercentProperty =
            AvaloniaProperty.RegisterAttached<Control, int>("HeightPercent", typeof(Control), 0);

        public static void SetWidthPercent(Control ctrl, int percent) =>
            ctrl.SetValue(WidthPercentProperty, percent);

        public static int GetWidthPercent(Control ctrl) =>
            ctrl.GetValue(WidthPercentProperty);

        public static void SetHeightPercent(Control ctrl, int percent) =>
            ctrl.SetValue(HeightPercentProperty, percent);

        public static int GetHeightPercent(Control ctrl) =>
            ctrl.GetValue(HeightPercentProperty);
    }
}