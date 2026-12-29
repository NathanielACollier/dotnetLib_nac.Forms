using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace nac.Forms
{
    public partial class Form
    {
        /*
         * Host-level file drag & drop: the whole form accepts dropped
         * files/folders and the callback receives their local paths.
         *
         * For per-control drops use Style.OnDropFiles instead (see
         * lib/styleUtil.cs) -- that wiring lives on the control itself, so a
         * drop over that control is handled there.  Don't set both on the same
         * form: the style callback and this callback would both fire.
         */
        public Form AllowDropFiles(Func<IReadOnlyList<string>, Task> onDropFiles,
            model.Style style = null)
        {
            if (onDropFiles == null)
            {
                throw new Exception($"{nameof(onDropFiles)} is required for {nameof(AllowDropFiles)}.");
            }

            lib.styleUtil.style(this, Host, style);

            lib.styleUtil.SetupFileDrop(Host, async paths =>
            {
                if (paths.Count > 0)
                {
                    await onDropFiles(paths);
                }
            });

            return this;
        }
    }
}
