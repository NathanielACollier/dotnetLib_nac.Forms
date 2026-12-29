using Avalonia.Controls;

namespace nac.Forms
{
    public partial class Form
    {
        /*
         * Status bar: a text row for transient app state (sync status, speed,
         * ETA, error messages).  Two ways to feed it:
         *   + StatusBarFor(modelFieldName) -- bind it to a model field so any
         *     code (or the domain layer via InvokeAsync) updates the model and
         *     the bar follows
         *   + SetStatusBar(text)           -- imperative; goes through the model
         *     when a bound field exists, otherwise creates/updates a plain row
         */
        private TextBlock statusBarControl;
        private string statusBarModelFieldName;

        public Form StatusBarFor(string modelFieldName,
            model.Style style = null)
        {
            statusBarModelFieldName = modelFieldName;

            var bar = new TextBlock();
            lib.styleUtil.style(this, bar, style);

            AddBinding<string>(modelFieldName, bar, TextBlock.TextProperty);

            AddRowToHost(bar);
            statusBarControl = bar;

            return this;
        }


        public Form SetStatusBar(string text)
        {
            if (statusBarModelFieldName != null)
            {
                // bound bar: push through the model so every listener sees it too
                setModelValue(statusBarModelFieldName, text);
                return this;
            }

            if (statusBarControl == null)
            {
                statusBarControl = new TextBlock();
                lib.styleUtil.style(this, statusBarControl, null);
                AddRowToHost(statusBarControl);
            }

            statusBarControl.Text = text;
            return this;
        }
    }
}
