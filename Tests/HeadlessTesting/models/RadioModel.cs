using nac.ViewModelBase;

namespace Tests.HeadlessTesting.models
{
    /**
     * A single string field for the ADD-05 RadioGroup tests.  RadioGroup binds
     * a set of radio buttons to ONE model field; picking a radio writes its
     * Value back to this field.
     */
    public class RadioModel : ViewModelBase
    {
        public string Selection
        {
            get => GetValue(() => Selection);
            set => SetValue(() => Selection, value);
        }
    }
}