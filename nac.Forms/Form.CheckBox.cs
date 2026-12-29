using System;
using Avalonia;
using Avalonia.Controls;

namespace nac.Forms
{
    public partial class Form
    {
        /*
         * CheckBox: a boolean toggle.
         *
         * + CheckBoxFor(modelFieldName) binds a bool model field two-way.
         *   CheckBox.IsChecked is bool? (null means indeterminate) -- the model
         *   holds a plain bool and indeterminate is never written back.
         * + CheckBox(text, onToggled) is the stateless variant: the caller keeps
         *   the state and the callback reports every toggle.
         */
        public Form CheckBoxFor(string modelFieldName,
            string text = null,
            model.Style style = null)
        {
            var checkBox = new CheckBox();
            lib.styleUtil.style(this, checkBox, style);

            AddBinding<bool?>(modelFieldName: modelFieldName,
                control: checkBox,
                property: Avalonia.Controls.CheckBox.IsCheckedProperty,
                isTwoWayDataBinding: true,
                convertFromModelToUI: (val) => val is bool b ? b : null,
                convertFromUIToModel: (uiValue) => uiValue);

            setModelIfNull(modelFieldName, false);

            if (!string.IsNullOrWhiteSpace(text))
            {
                checkBox.Content = text;
            }

            AddRowToHost(checkBox);
            return this;
        }


        public Form CheckBox(string text,
            Action<bool> onToggled,
            model.Style style = null)
        {
            var checkBox = new CheckBox();
            lib.styleUtil.style(this, checkBox, style);

            if (!string.IsNullOrWhiteSpace(text))
            {
                checkBox.Content = text;
            }

            checkBox.GetObservable(Avalonia.Controls.CheckBox.IsCheckedProperty)
                .Subscribe(new Avalonia.Reactive.AnonymousObserver<bool?>(isChecked =>
                {
                    onToggled?.Invoke(isChecked ?? false);
                }));

            AddRowToHost(checkBox);
            return this;
        }
    }
}