using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace nac.Forms.repos;

/*
 * Watches a ListBox (the control behind Form.List) and reports the data indices of
 * the items currently realized and visible, as the user scrolls. This is the ListBox
 * counterpart to DataGridVisibleRowsObserverRepo / TableViewVisibleRowsObserverRepo,
 * and exists so an on-demand item provider (e.g. a PDF thumbnail strip) can render
 * only the items actually in view instead of the whole collection.
 *
 * WHY the container events (not just LayoutUpdated) drive this:
 *   A virtualizing ListBox realizes/recycles its item containers (ListBoxItem) as the
 *   user scrolls.  LayoutUpdated alone is unreliable here -- it can fire before the
 *   new containers are realized (so the range read is stale), or not fire at all
 *   during a fast scroll.  ContainerPrepared / ContainerIndexChanged fire exactly
 *   when the virtualizing panel realizes or re-points a container, which is the
 *   moment "what is visible" actually changes.  We still listen to LayoutUpdated for
 *   window-resize (viewport size changes without a container change), and we Post the
 *   callback so it runs after the current layout/render pass has realized the new
 *   containers rather than mid-layout.
 */
public class ListVisibleRowsObserverRepo
{
    private static nac.Logging.Logger log = new();

    public ListBox ListBox { get; set; }

    // Fires with the data indices of the visible items, in no particular order.
    public Action<List<int>> OnVisibleItemsChanged { get; set; }

    private bool _pendingFire;
    private List<int>? _lastReported;

    public ListVisibleRowsObserverRepo(Avalonia.Controls.ListBox listBox,
        Action<List<int>> onVisibleItemsChanged)
    {
        this.ListBox = listBox;
        this.OnVisibleItemsChanged = onVisibleItemsChanged;
    }

    public void Setup()
    {
        this.SetupHandlingOnVisibleItemsChanged();
    }

    private void SetupHandlingOnVisibleItemsChanged()
    {
        // The container events are the reliable "what is visible changed" signal for
        // a virtualizing ListBox.  They can fire before the ListBox is attached, so
        // subscribe up front.
        this.ListBox.ContainerPrepared += (_s, _args) => ScheduleFire("ContainerPrepared");
        this.ListBox.ContainerIndexChanged += (_s, _args) => ScheduleFire("ContainerIndexChanged");

        // have to wait for the ListBox to be attached to the visual tree
        this.ListBox.AttachedToVisualTree += (_s, _args) =>
        {
            // Need this UIThread.Post because sometimes the scrollviewer still
            // isn't available right after AttachedToVisualTree.
            Dispatcher.UIThread.Post(() =>
            {
                SetupAfterScrollViewerAvailable();

                // The initial layout may already have happened by the time we get
                // here, so fire once to report the initially-visible range.
                ScheduleFire("AttachedToVisualTree");
            }, DispatcherPriority.Loaded);
        };
    }

    private void SetupAfterScrollViewerAvailable()
    {
        // window resize / viewport changes that don't move a container
        this.ListBox.LayoutUpdated += (_s, _args) => ScheduleFire("LayoutUpdated");

        /*
         The container events (ContainerPrepared / ContainerIndexChanged) and
         LayoutUpdated are NOT a reliable "the viewport moved" signal for a
         virtualizing ListBox: a mouse-wheel (or scrollbar) scroll moves the
         ScrollViewer's Offset without necessarily realizing/recycling a
         container on the very pass that fires them, so the callback can be
         skipped entirely -- which is exactly the "scroll into the middle and
         nothing renders" symptom.  ScrollViewer.ScrollChanged fires every time
         the scroll position, extent, or viewport changes (mouse wheel,
         scrollbar drag, keyboard), so it is the dependable trigger.  Coalesce
         through ScheduleFire so a burst of wheel ticks still yields one callback
         after the layout has settled.
         */
        var scrollViewer = FindScrollViewer();
        if (scrollViewer != null)
        {
            scrollViewer.ScrollChanged += (_s, _args) => ScheduleFire("ScrollChanged");
        }
        else
        {
            log.Warn("[VisibleRowsObserver] could not find a ScrollViewer for the ListBox -- ScrollChanged not wired");
        }
    }

    /*
     * ListBox.Scroll is a ScrollViewer once the control template is applied, but
     * that can be after AttachedToVisualTree.  Fall back to walking up the visual
     * tree and retry, so the ScrollChanged subscription does not depend on
     * template-application timing.
     */
    private Avalonia.Controls.ScrollViewer? FindScrollViewer()
    {
        if (this.ListBox.Scroll is Avalonia.Controls.ScrollViewer sv)
        {
            return sv;
        }

        return this.ListBox.GetVisualAncestors()
            .OfType<Avalonia.Controls.ScrollViewer>()
            .FirstOrDefault();
    }

    /*
     Coalesce the many container/layout events of a single scroll into one callback
     on the next dispatcher pass, after the current layout/render has realized the
     new containers (so the range we read is the settled one, not a mid-layout
     snapshot).
     */
    private void ScheduleFire(string source)
    {
        if (_pendingFire)
        {
            return;
        }

        _pendingFire = true;
        Dispatcher.UIThread.Post(() =>
        {
            _pendingFire = false;
            log.Info($"[VisibleRowsObserver] ScheduleFire({source}) -> firing");
            FireOnVisibleItemsChanged();
        }, DispatcherPriority.Background);
    }

    /*
     * Compute the data indices whose containers intersect the ScrollViewer's
     * current viewport.  A container's offset within the scrollable extent is
     * (its pixel position - the scroll offset); its pixel position within the
     * virtualizing panel can be read from the panel itself (Children are laid
     * out at absolute positions), or from Bounds relative to the ScrollContent.
     *
     * For each realized ListBoxItem we compare its Bounds.TransformToVisual
     * rectangle (in ScrollContent coordinates) + scroll offset against
     * [offset, offset+viewport].  Anything overlapping is reported.
     */
    private List<int> ComputeIndicesInView(double offset, double viewport, double extent)
    {
        var indices = new List<int>();
        if (this.ListBox.ItemsPanel == null)
        {
            return indices;
        }

        // Children of the panel are realized containers laid out at absolute
        // positions within the scrollable content.
        var panelChildren = GetPanelChildren();
        if (panelChildren == null)
        {
            return indices;
        }

        foreach (var child in panelChildren.OfType<Control>())
        {
            int index = this.ListBox.IndexFromContainer(child);
            if (index < 0)
            {
                continue;
            }

            var bounds = child.Bounds;
            if (bounds.Width <= 0 && bounds.Height <= 0)
            {
                continue; // not laid out yet
            }

            // Container position within the scrollable content: Bounds of the
            // container is relative to the panel; for a VirtualizingStackPanel
            // inside a ScrollContentPresenter the two coincide.  Subtract the
            // scroll offset to get a viewport-relative position, then check
            // overlap with [0, viewport].
            bool isHorizontal = IsPanelHorizontal();

            double left, right;
            if (IsPanelHorizontal())
            {
                left = bounds.X - offset;
                right = left + bounds.Width;
            }
            else
            {
                left = bounds.Y - offset;
                right = left + bounds.Height;
            }

            if (right < 0 || left > viewport)
            {
                continue; // scrolled out of the viewport
            }

            indices.Add(index);
        }

        return indices;
    }

    private bool IsPanelHorizontal()
    {
        return (this.ListBox.ItemsPanelRoot as Avalonia.Controls.VirtualizingStackPanel)?.Orientation
            == Avalonia.Layout.Orientation.Horizontal;
    }

    private IEnumerable<Control>? GetPanelChildren()
    {
        if (this.ListBox.ItemsPanelRoot is Avalonia.Controls.Panel panel)
        {
            return panel.Children;
        }

        return null;
    }

    private void FireOnVisibleItemsChanged()
    {
        // The ScrollViewer's viewport is what the user is actually looking at.
        // Realized containers alone are NOT enough: the ListBox keeps the selected
        // item's container realized even when it is scrolled far out of view, so
        // using the realized set would always include the selection (e.g. page 0)
        // and stretch the "visible range" across the whole document.
        var scrollViewer = FindScrollViewer();
        if (scrollViewer != null)
        {
            bool isHorizontal = IsPanelHorizontal();

            double offset = isHorizontal ? scrollViewer.Offset.X : scrollViewer.Offset.Y;
            double extent = isHorizontal ? scrollViewer.Extent.Width : scrollViewer.Extent.Height;
            double viewport = isHorizontal ? scrollViewer.Viewport.Width : scrollViewer.Viewport.Height;

            if (viewport > 0 && extent > 0)
            {
                var viewportIndices = ComputeIndicesInView(offset, viewport, extent);
                if (viewportIndices.Count > 0)
                {
                    ReportIndices(viewportIndices, "viewport");
                    return;
                }
            }
            // fall through to the realized-container path if the viewport math
            // can't produce anything (e.g. zero-size layout)
        }

        // The realized, visible ListBoxItems are exactly what the user is looking at.
        var visibleItems = this.ListBox.GetVisualDescendants()
            .OfType<ListBoxItem>()
            .Where(item => item.IsVisible)
            .ToList();

        if (visibleItems.Count == 0)
        {
            log.Info("[VisibleRowsObserver] fire: no visible items realized (nothing to report)");
            return; // nothing realized/visible yet (e.g. before the first layout)
        }

        // Map each realized container back to its data index so the caller can
        // work with page/item numbers rather than UI containers.
        var visibleIndices = new List<int>();
        foreach (var item in visibleItems)
        {
            int index = this.ListBox.IndexFromContainer(item);
            if (index >= 0)
            {
                visibleIndices.Add(index);
            }
        }

        if (visibleIndices.Count == 0)
        {
            log.Info("[VisibleRowsObserver] fire: visible items present but no valid indices");
            return;
        }

        ReportIndices(visibleIndices, "realized");
    }

    /*
     * Report the indices to the caller -- but only if the set actually changed.
     * LayoutUpdated/ScrollChanged can keep firing with the scroll position
     * stationary; without this dedupe every fire would re-trigger the consumer's
     * (already-rendered-skipping) work for nothing.
     */
    private void ReportIndices(List<int> indices, string source)
    {
        if (_lastReported != null
            && _lastReported.Count == indices.Count
            && !_lastReported.Except(indices).Any()
            && !indices.Except(_lastReported).Any())
        {
            return; // same range as the last fire -- nothing for the consumer to do
        }

        _lastReported = indices.ToList();

        log.Info($"[VisibleRowsObserver] fire: reporting visibleIndices=[{string.Join(",", indices)}] ({source})");
        this.OnVisibleItemsChanged.Invoke(indices);
    }
}
