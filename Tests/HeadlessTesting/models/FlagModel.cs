using nac.ViewModelBase;

namespace Tests.HeadlessTesting.models
{
    /**
     * A plain bool model field for the ADD-01 CheckBox tests.  CheckBoxFor
     * binds a plain bool (CheckBox.IsChecked's null/indeterminate is never
     * written back), so the DataContext property is a non-nullable bool.
     */
    public class FlagModel : ViewModelBase
    {
        public bool Flag
        {
            get => GetValue(() => Flag);
            set => SetValue(() => Flag, value);
        }
    }
}