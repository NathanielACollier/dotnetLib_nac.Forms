using System;
using System.Collections.Generic;
using Avalonia.Media;
using nac.utilities;

namespace nac.Forms.model;

public class Style
{
    public Optional<Avalonia.Media.Color> foregroundColor { get; set; } = new Optional<Color>();
    public Optional<Avalonia.Media.Color> backgroundColor { get; set; } = new Optional<Color>();
    public Optional<int> height { get; set; } = new Optional<int>();

    public Optional<int> width { get; set; } = new Optional<int>();

    /*
     Percent-based sizing.  Avalonia's Control.Width/Height are pixels only, so a
     percent can't live on the control itself -- it is carried to the parent
     Grid-based container (see lib/PercentSizing.cs) which turns it into a
     proportional (star) GridLength on its row/column definition.
       + widthPercent  is consumed by HorizontalGroup's columns
       + heightPercent is consumed by VerticalGroup's rows and the host grid's rows
     "width: 25%" / "height: 25%" in a CSS style string set these too.
     */
    public Optional<int> widthPercent { get; set; } = new Optional<int>();

    public Optional<int> heightPercent { get; set; } = new Optional<int>();

    public Optional<string> isVisibleModelName { get; set; } = new Optional<string>();
    public Optional<string> isHiddenModelName { get; set; } = new Optional<string>();


    public Action<Form> contextMenu { get; set; }

    public Optional<IEnumerable<model.MenuItem>> contextMenuItems { get; set; } = new Optional<IEnumerable<MenuItem>>();

    public Action<Form> Tooltip { get; set; }
    public Optional<string> TooltipText { get; set; } = new Optional<string>();

    /*
     File drag & drop: when set, the styled control (or container) accepts
     dropped files/folders and the callback receives their local paths.
     See lib/styleUtil.cs SetupFileDrop and Form.AllowDropFiles.
     */
    public Action<IReadOnlyList<string>> OnDropFiles { get; set; }


    public Optional<Avalonia.Media.FontWeight> fontWeight { get; set; } = new Optional<FontWeight>();
    public Optional<int> fontSize { get; set; } = new Optional<int>();
    
    public static implicit operator Style(string cssText)
    {
        return lib.styleUtil.fromCSS(cssText);
    }
}