using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using nac.Forms.lib.Extensions;
using nac.Forms.model;
using FontWeight = nac.CSSParsing.model.Styling.FontWeight;

namespace nac.Forms.lib
{
    public static class styleUtil
    {

        public static void style(nac.Forms.Form form, Control ctrl, Style style)
        {
            styleGeneric(form, ctrl, style);
            if (ctrl is Avalonia.Controls.Primitives.TemplatedControl tControl)
            {
                styleTemplated(tControl, style);
            }else if (ctrl is TextBlock textCtrl)
            {
                styleTextBlock(textCtrl, style);
            }else if (ctrl is Panel panel)
            {
                // the containers (HorizontalGroup/VerticalGroup's Grid,
                // HorizontalStack's StackPanel, VerticalDock's DockPanel) are
                // plain panels -- without this branch a Style's background-color
                // would be silently dropped on them
                stylePanel(panel, style);
            }
        }

        private static void styleTextBlock(TextBlock textCtrl, Style style)
        {
            if (style?.foregroundColor.IsSet == true)
            {
                textCtrl.Foreground = new SolidColorBrush(style.foregroundColor.Value);
            }

            if (style?.backgroundColor.IsSet == true)
            {
                textCtrl.Background = new SolidColorBrush(style.backgroundColor.Value);
            }

            if (style?.fontWeight.IsSet == true)
            {
                textCtrl.FontWeight = style.fontWeight.Value;
            }

            if (style?.fontSize.IsSet == true)
            {
                textCtrl.FontSize = style.fontSize.Value;
            }
        }

        private static void styleTemplated(Avalonia.Controls.Primitives.TemplatedControl ctrl, Style style)
        {
            if (style?.foregroundColor.IsSet == true)
            {
                ctrl.Foreground = new SolidColorBrush(style.foregroundColor.Value);
            }

            if (style?.backgroundColor.IsSet == true)
            {
                ctrl.Background = new SolidColorBrush(style.backgroundColor.Value);
            }

            if (style?.fontWeight.IsSet == true)
            {
                ctrl.FontWeight = style.fontWeight.Value;
            }

            if (style?.fontSize.IsSet == true)
            {
                ctrl.FontSize = style.fontSize.Value;
            }
        }

        /**
         * Panels (Grid/StackPanel/DockPanel -- the containers behind
         * HorizontalGroup, VerticalGroup, HorizontalStack, VerticalDock) have a
         * Background but NO Foreground/text properties (Avalonia's Control base
         * declares neither -- only TemplatedControl, TextBlock and Panel do), so
         * only the background of a Style applies to them.  Text inside a group is
         * styled on the Text/Button controls themselves.
         */
        private static void stylePanel(Panel panel, Style style)
        {
            if (style?.backgroundColor.IsSet == true)
            {
                panel.Background = new SolidColorBrush(style.backgroundColor.Value);
            }
        }

        private static void styleGeneric(nac.Forms.Form form, Control ctrl, Style style)
        {
            if (style?.height.IsSet == true)
            {
                ctrl.Height = Convert.ToDouble(style.height.Value);
            }

            if (style?.width.IsSet == true)
            {
                ctrl.Width = Convert.ToDouble(style.width.Value);
            }

            /*
             Percent sizing can't live on the control (Control.Width/Height are
             pixels only) -- mark the control so the parent Grid-based container
             can make its row/column a proportional (star) share instead.
             See lib/PercentSizing.cs.
             */
            if (style?.heightPercent.IsSet == true)
            {
                PercentSizing.SetHeightPercent(ctrl, style.heightPercent.Value);
            }

            if (style?.widthPercent.IsSet == true)
            {
                PercentSizing.SetWidthPercent(ctrl, style.widthPercent.Value);
            }

            if (style?.isVisibleModelName.IsSet == true)
            {
                form.AddVisibilityTrigger(ctrl, isVisibleModelName: style.isVisibleModelName.Value, trueResultMeansVisible: true);
            }

            if (style?.isHiddenModelName.IsSet == true)
            {
                form.AddVisibilityTrigger(ctrl, isVisibleModelName: style.isHiddenModelName.Value, trueResultMeansVisible: false);
            }

            if (style?.contextMenu != null)
            {
                setupContextMenu(form: form, control: ctrl, contentOfPopup: style.contextMenu);
            }

            if (style?.contextMenuItems.IsSet == true)
            {
                setupContextMenu(form: form, control: ctrl, menuItems: style.contextMenuItems.Value);
            }

            if( style?.TooltipText.IsSet == true)
            {
                // It has a pretty strange API see this: https://github.com/AvaloniaUI/Avalonia/issues/5188
                Avalonia.Controls.ToolTip.SetTip(ctrl, style.TooltipText.Value);
            }

            if( style?.Tooltip != null)
            {
                var tooltipCtrl = form.getBoundControlFromPopulateForm(style.Tooltip);
                // again the same pretty strange API that is called an 'Attached Property'
                Avalonia.Controls.ToolTip.SetTip(ctrl, tooltipCtrl);
            }

            if (style?.OnDropFiles != null)
            {
                SetupFileDrop(ctrl, paths =>
                {
                    style.OnDropFiles(paths);
                    return Task.CompletedTask;
                });
            }
        }

        private static void setupContextMenu(Form form, Control control, Action<Form> contentOfPopup)
        {
            // create a popup and populate it
            var contextMenu = new Avalonia.Controls.ContextMenu();
            contextMenu.Template = new FuncControlTemplate((templatedControl, scope) =>
            {
                var ctrl = form.getBoundControlFromPopulateForm(contentOfPopup);
                return ctrl;
            });

            contextMenu.Placement = PlacementMode.Bottom;
            contextMenu.PlacementTarget = control;

            // add the popup to the form
            control.ContextMenu = contextMenu;
        }


        private static void setupContextMenu(Form form, Control control, IEnumerable<model.MenuItem> menuItems)
        {
            // create a popup and populate it
            var contextMenu = new Avalonia.Controls.ContextMenu();

            contextMenu.Items.Set(
                menuItems.Select(i => lib.AvaloniaModelHelpers.convertModelToAvaloniaMenuItem(i))
                );
            
            contextMenu.Placement = PlacementMode.Bottom;
            contextMenu.PlacementTarget = control;

            // add the popup to the form
            control.ContextMenu = contextMenu;
        }
        
        
        /**
         * Wires a control (or container) to accept dropped files/folders.
         *
         * Avalonia 12 drag & drop: DragEventArgs carries an IDataTransfer; dropped
         * files arrive in the DataFormat.File format as IStorageItems whose
         * Path.LocalPath is the file on disk (DataTransferExtensions.TryGetFiles).
         */
        internal static void SetupFileDrop(Control control, Func<IReadOnlyList<string>, Task> onDropFiles)
        {
            DragDrop.SetAllowDrop(control, true);

            void DragOver(object _sender, DragEventArgs args)
            {
                // without setting effects here the platform cancels the drop
                args.DragEffects = DragDropEffects.Copy;
            }

            async void Drop(object _sender, DragEventArgs args)
            {
                var paths = ExtractDroppedFilePaths(args);

                if (paths.Count > 0)
                {
                    await onDropFiles(paths);
                }
            }

            control.AddHandler(DragDrop.DragOverEvent, new EventHandler<DragEventArgs>(DragOver));
            control.AddHandler(DragDrop.DropEvent, new EventHandler<DragEventArgs>(Drop));
        }

        private static List<string> ExtractDroppedFilePaths(DragEventArgs args)
        {
            var paths = new List<string>();

            if (args?.DataTransfer == null)
            {
                return paths;
            }

            var files = args.DataTransfer.TryGetFiles();

            if (files != null)
            {
                foreach (var file in files)
                {
                    var localPath = file.Path?.LocalPath;

                    if (!string.IsNullOrEmpty(localPath))
                    {
                        paths.Add(localPath);
                    }
                }
            }

            return paths;
        }


        public static Style fromCSS(string cssText)
        {
            var style = new Style();
            // process the css, and convert it into Style properties somewhere

            var cssStyle = nac.CSSParsing.StyleParsingHelper.ParseSingleCSSRule(cssText);

            // go through all the rules css supports
            if(cssStyle.fontColor.IsSet)
            {
                style.foregroundColor = Avalonia.Media.Color.Parse(cssStyle.fontColor.Value);
            }

            if (cssStyle.backgroundColor.IsSet)
            {
                style.backgroundColor = Avalonia.Media.Color.Parse(cssStyle.backgroundColor.Value);
            }

            if(cssStyle.height.IsSet)
            {
                if (IsPercent(cssStyle.height.Value))
                {
                    // "height: 25%" -- a proportional share, not pixels
                    style.heightPercent = cssStyle.height.Value.ValueI;
                }
                else
                {
                    style.height = cssStyle.height.Value.ValueI;
                }
            }

            if (cssStyle.width.IsSet)
            {
                if (IsPercent(cssStyle.width.Value))
                {
                    // "width: 25%" -- a proportional share, not pixels
                    style.widthPercent = cssStyle.width.Value.ValueI;
                }
                else
                {
                    style.width = cssStyle.width.Value.ValueI;
                }
            }

            if (cssStyle.fontWeight.IsSet)
            {
                style.fontWeight = cssStyle.fontWeight.Value switch
                {
                    FontWeight.bold => Avalonia.Media.FontWeight.Bold,
                    _ => Avalonia.Media.FontWeight.Normal
                };
            }

            if (cssStyle.fontSize.IsSet)
            {
                // assume size is in font points
                int pixelSize = convertPointsToPixels(cssStyle.fontSize.Value);
                style.fontSize = pixelSize;
            }

            return style;
        }



        private static bool IsPercent(nac.CSSParsing.model.Styling.NumberWithUOM value)
        {
            return string.Equals(value.UOM, "%", StringComparison.OrdinalIgnoreCase);
        }


        private static int convertPointsToPixels(int points)
        {
            decimal pixels = ((decimal)points * 96.0M) / 72.0M;

            return (int)pixels;
        }
        
    }
}