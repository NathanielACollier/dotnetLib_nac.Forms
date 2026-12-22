using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using nac.ViewModelBase;
using Tests.HeadlessTesting;

namespace Tests
{
    /**
     * A ListBox (via Form.List) whose items are reported back through the
     * onVisibleItemsChanged callback as the user scrolls.  The ListBox
     * VIRTUALIZES, so only the realized/visible items exist in the visual tree;
     * the observer (ListVisibleRowsObserverRepo) maps those realized containers
     * back to their data indices and fires onVisibleItemsChanged.
     *
     * WHAT IT PROVES
     *  1. Before scrolling, the callback reports the leading visible indices
     *     (e.g. 0,1,2,...) -- not the whole collection.
     *  2. Scrolling into the middle changes the reported range to the items now
     *     in view (the leading ones drop off, the middle ones appear).
     *
     * ISOLATION: like the other headless tests, run this class alone
     * (dotnet test --filter "FullyQualifiedName~HeadlessListVisibleItemsTests")
     * so the desktop UsePlatformDetect() path hasn't run first in the process.
     * See docs/AGENTS_nacFormsHeadlessTestSetup.md §6/§6b.
     */
    [TestClass]
    public class HeadlessListVisibleItemsTests
    {
        // The list item.  A nac.ViewModelBase so the row's Form.TextFor("Label")
        // has an INotifyPropertyChanged DataContext to bind to (nac.Forms
        // insists on it for bound rows).
        class ListItem : ViewModelBase
        {
            public string Label
            {
                get => GetValue(() => Label);
                set => SetValue(() => Label, value);
            }
        }

        class ListModel : ViewModelBase
        {
            public ObservableCollection<ListItem> Items
            {
                get => GetValue(() => Items);
                set => SetValue(() => Items, value);
            }
        }

        [TestMethod]
        public void List_OnVisibleItemsChanged_ReportsLeadingRange_ThenChangesOnScroll()
        {
            const int itemCount = 50;

            var model = new ListModel
            {
                // seed by assignment (a settable ViewModelBase prop's getter is null
                // until set -- don't .Add on an unset getter).
                Items = new ObservableCollection<ListItem>(
                    Enumerable.Range(0, itemCount)
                        .Select(i => new ListItem { Label = $"Item {i}" })),
            };

            // Captured every time the observer fires with the visible indices.
            var lastVisibleIndices = new System.Collections.Generic.List<int>();

            using var headless = HeadlessForm.Create();

            // A window short enough that the ListBox virtualizes -- only the
            // visible items are realized.
            //
            // This uses a BOUND item template (TextFor "Label"), the realistic
            // case.  A virtualizing panel re-invokes the template with a null item
            // while it recycles containers on scroll; the List template now guards
            // against that (returns an empty placeholder), so scrolling no longer
            // throws "DataContext is not INotifyPropertyChanged".  This test both
            // exercises the observer AND proves the null-item guard holds under
            // scroll/recycle.
            headless.Build(
                f =>
                {
                    f.List<ListItem>("Items",
                        row =>
                        {
                            row.TextFor("Label");
                        },
                        onVisibleItemsChanged: (visibleIndices) =>
                        {
                            lastVisibleIndices.Clear();
                            lastVisibleIndices.AddRange(visibleIndices);
                        });
                },
                dataContext: model,
                width: 300,
                height: 150
            );

            // ---- before scrolling: the callback reports the LEADING visible
            //      indices, not the whole collection --------------------------
            Assert.IsTrue(lastVisibleIndices.Count > 0,
                "the observer should have fired with the initially-visible indices");
            Assert.AreEqual(0, lastVisibleIndices.Min(),
                "before scrolling, the leading visible index should be 0");
            Assert.IsTrue(lastVisibleIndices.Count < itemCount,
                "the reported visible range should be a subset of the collection " +
                "(the ListBox virtualizes), not all " + itemCount + " items");

            // ---- scroll into the middle; the reported range should change ----
            int middleIndex = itemCount / 2;
            headless.ScrollList(middleIndex);

            Assert.IsTrue(lastVisibleIndices.Count > 0,
                "the observer should fire again after scrolling");
            Assert.IsTrue(lastVisibleIndices.Contains(middleIndex),
                $"after scrolling to index {middleIndex}, the visible range should " +
                "include that index");
            Assert.IsFalse(lastVisibleIndices.Contains(0),
                "after scrolling to the middle, the leading index 0 should have " +
                "dropped out of view");
        }

        /**
         * The user's actual symptom: scrolling with the MOUSE WHEEL into the
         * middle of the list produced NO new render requests -- only a click
         * (which calls ScrollIntoView) made them appear.  The observer must react
         * to a wheel scroll, i.e. a change to the ScrollViewer.Offset, exactly as
         * it reacts to ScrollIntoView.  This drives the offset directly (what a
         * wheel moves) and asserts the callback fires with the new range.
         */
        [TestMethod]
        public void List_OnVisibleItemsChanged_FiresOnWheelScroll_NotJustScrollIntoView()
        {
            const int itemCount = 50;

            var model = new ListModel
            {
                Items = new ObservableCollection<ListItem>(
                    Enumerable.Range(0, itemCount)
                        .Select(i => new ListItem { Label = $"Item {i}" })),
            };

            var lastVisibleIndices = new System.Collections.Generic.List<int>();

            using var headless = HeadlessForm.Create();

            headless.Build(
                f =>
                {
                    f.List<ListItem>("Items",
                        row =>
                        {
                            row.TextFor("Label");
                        },
                        onVisibleItemsChanged: (visibleIndices) =>
                        {
                            lastVisibleIndices.Clear();
                            lastVisibleIndices.AddRange(visibleIndices);
                        });
                },
                dataContext: model,
                width: 300,
                height: 150
            );

            int beforeCount = lastVisibleIndices.Count;
            Assert.IsTrue(beforeCount > 0,
                "the observer should have fired with the initially-visible indices");

            // ---- wheel-scroll into the middle (drive the ScrollViewer.Offset,
            //      which is what a real mouse wheel moves) ----------------------
            // Each row is ~24px tall in a 150px window; scroll far enough that a
            // middle index realizes and the leading ones drop out.
            headless.WheelScrollList(deltaX: 0, deltaY: 400);

            Assert.IsTrue(lastVisibleIndices.Count > 0,
                "the observer must fire again after a WHEEL scroll, not only after " +
                "a click/ScrollIntoView -- this is the reported bug");
            Assert.IsFalse(lastVisibleIndices.Contains(0),
                "after a wheel scroll into the middle, the leading index 0 should " +
                "have dropped out of view");
        }
    }
}
