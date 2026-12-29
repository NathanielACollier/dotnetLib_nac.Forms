using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace nac.Forms
{
    public partial class Form
    {
        /*
         * RadioGroup: a set of radio buttons bound to ONE model field.
         * The radio whose Value equals the model value starts checked; picking
         * a radio writes its Value back to the model.  Avalonia's GroupName
         * keeps exactly one radio checked per group.
         *
         * RadioButton is the stateless single-radio variant.
         */
        public Form RadioGroup<T>(string modelFieldName,
            IEnumerable<(string Text, T Value)> options,
            string groupName = null,
            model.Style style = null)
        {
            if (options == null)
            {
                throw new Exception($"{nameof(options)} is required for {nameof(RadioGroup)}.");
            }

            var panel = new StackPanel { Orientation = Orientation.Vertical };
            lib.styleUtil.style(this, panel, style);

            string resolvedGroupName = string.IsNullOrWhiteSpace(groupName) ? modelFieldName : groupName;

            // the current model value decides which radio starts checked
            var currentResult = getModelValue(modelFieldName);
            object currentVal = currentResult.invalid ? null : currentResult.Value;

            foreach (var (displayText, value) in options)
            {
                var radioButton = new RadioButton
                {
                    Content = displayText,
                    GroupName = resolvedGroupName,
                };

                if (currentVal is T typedCurrent && EqualityComparer<T>.Default.Equals(typedCurrent, value))
                {
                    // set before subscribing so the initial state is not written back
                    radioButton.IsChecked = true;
                }

                radioButton.GetObservable(Avalonia.Controls.RadioButton.IsCheckedProperty)
                    .Subscribe(new Avalonia.Reactive.AnonymousObserver<bool?>(isChecked =>
                    {
                        if (isChecked == true)
                        {
                            setModelValue(modelFieldName, value);
                        }
                    }));

                panel.Children.Add(radioButton);
            }

            AddRowToHost(panel);
            return this;
        }


        public Form RadioButton(string text,
            bool isChecked,
            Action<bool> onToggled,
            model.Style style = null)
        {
            var radioButton = new RadioButton
            {
                Content = text,
                IsChecked = isChecked,
            };
            lib.styleUtil.style(this, radioButton, style);

            radioButton.GetObservable(Avalonia.Controls.RadioButton.IsCheckedProperty)
                .Subscribe(new Avalonia.Reactive.AnonymousObserver<bool?>(v => onToggled?.Invoke(v ?? false)));

            AddRowToHost(radioButton);
            return this;
        }
    }
}