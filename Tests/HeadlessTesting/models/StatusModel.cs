using nac.ViewModelBase;

namespace Tests.HeadlessTesting.models
{
    /**
     * A string field for the ADD-07 StatusBar tests.  StatusBarFor binds the
     * status TextBlock to this field one-way so domain code can update it.
     */
    public class StatusModel : ViewModelBase
    {
        public string Status
        {
            get => GetValue(() => Status);
            set => SetValue(() => Status, value);
        }
    }
}