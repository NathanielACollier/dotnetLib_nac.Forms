using System.Linq;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using nac.Forms.model;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-02 (verification): the existing VerticalGroup/HorizontalGroup already
     * cover a resizable split layout -- isSplit:true inserts a GridSplitter
     * between the panes, and a child's Style.heightPercent/widthPercent turns
     * its row/column into a proportional (star) share.  No new code; this test
     * proves the combination the .NET migration relies on.
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessSplitLayout"
     */
    [TestClass]
    public class HeadlessSplitLayoutTests
    {
        [TestMethod]
        public void VerticalGroupIsSplit_AddsSplitterBetweenPercentRows()
        {
            using var headless = HeadlessForm.Create();

            headless.Build(f =>
            {
                f.VerticalGroup(v =>
                {
                    v.Text("Pane 1", style: new Style { heightPercent = 50 });
                    v.Text("Pane 2", style: new Style { heightPercent = 50 });
                }, isSplit: true);
            }, width: 600, height: 600);

            var result = headless.On(v =>
            {
                var group = v.ChildrenOfType<Grid>().First();
                var splitters = group.GetVisualDescendants().OfType<GridSplitter>().Count();
                var rows = group.RowDefinitions
                    .Select(r => (unit: r.Height.GridUnitType, value: r.Height.Value)).ToList();
                return (splitters, rows);
            });

            Assert.AreEqual(1, result.splitters,
                "isSplit must add one GridSplitter between the two panes");
            Assert.AreEqual(3, result.rows.Count, "2 pane rows + 1 splitter row");
            Assert.AreEqual(GridUnitType.Star, result.rows[0].unit, "pane 1 row must be star-sized");
            Assert.AreEqual(50, result.rows[0].value, "pane 1 row must be a 50* share");
            Assert.AreEqual(5, result.rows[1].value, "the splitter row is a fixed 5px");
            Assert.AreEqual(GridUnitType.Star, result.rows[2].unit, "pane 2 row must be star-sized");
            Assert.AreEqual(50, result.rows[2].value, "pane 2 row must be a 50* share");
        }

        [TestMethod]
        public void HorizontalGroupIsSplit_AddsSplitterColumns()
        {
            using var headless = HeadlessForm.Create();

            headless.Build(f =>
            {
                f.HorizontalGroup(h =>
                {
                    h.Text("Left", style: new Style { widthPercent = 50 });
                    h.Text("Right", style: new Style { widthPercent = 50 });
                }, isSplit: true);
            }, width: 600, height: 400);

            var result = headless.On(v =>
            {
                var group = v.ChildrenOfType<Grid>().First();
                var splitters = group.GetVisualDescendants().OfType<GridSplitter>().Count();
                var cols = group.ColumnDefinitions
                    .Select(c => (unit: c.Width.GridUnitType, value: c.Width.Value)).ToList();
                return (splitters, cols);
            });

            Assert.AreEqual(1, result.splitters,
                "isSplit must add one GridSplitter between the two panes");
            Assert.AreEqual(3, result.cols.Count, "2 pane columns + 1 splitter column");
            Assert.AreEqual(GridUnitType.Star, result.cols[0].unit, "left column must be star-sized");
            Assert.AreEqual(50, result.cols[0].value, "left column must be a 50* share");
            Assert.AreEqual(5, result.cols[1].value, "the splitter column is a fixed 5px");
            Assert.AreEqual(GridUnitType.Star, result.cols[2].unit, "right column must be star-sized");
            Assert.AreEqual(50, result.cols[2].value, "right column must be a 50* share");
        }
    }
}