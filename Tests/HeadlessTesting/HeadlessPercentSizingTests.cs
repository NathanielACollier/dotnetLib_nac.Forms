using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using nac.Forms.model;

namespace Tests.HeadlessTesting
{
    /**
     * End-to-end proof of percent sizing: 4 VerticalGroups side-by-side in a
     * HorizontalGroup, each styled "width: 25%" (CSS string) / widthPercent
     * (object initializer).  Each must become a 25* star column and render at
     * ~25% of the group's width.
     *
     * RUN FILTERED (headless contamination rule, see
     * docs/AGENTS_nacFormsHeadlessTestSetup.md §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessPercentSizing"
     */
    [TestClass]
    public class HeadlessPercentSizingTests
    {
        [TestMethod]
        public void FourVerticalGroupsEach25PercentWidth_RenderAsQuarters()
        {
            using var headless = HeadlessForm.Create();
            headless.Build(f =>
            {
                f.HorizontalGroup(h =>
                {
                    h.VerticalGroup(v => v.Text("Column 1"), style: "width: 25%");
                    h.VerticalGroup(v => v.Text("Column 2"), style: new Style { widthPercent = 25 });
                    h.VerticalGroup(v => v.Text("Column 3"), style: "width: 25%");
                    h.VerticalGroup(v => v.Text("Column 4"), style: "width: 25%");
                });
            }, width: 800, height: 600);

            // The HorizontalGroup's grid is the host's only top-level child.
            // Its 4 columns must each be a 25* star share, and after the
            // layout pass each rendered column must be ~25% of the group.
            var result = headless.On(v =>
            {
                var group = v.ChildrenOfType<Grid>().First();
                var columns = group.ColumnDefinitions
                    .Select(c => (unit: c.Width.GridUnitType, value: c.Width.Value))
                    .ToList();
                var renderedWidths = group.GetVisualChildren()
                    .OfType<Grid>()
                    .Select(g => g.Bounds.Width)
                    .ToList();
                return (columns, renderedWidths, groupWidth: group.Bounds.Width);
            });

            Assert.AreEqual(4, result.columns.Count, "expected 4 columns");
            foreach (var col in result.columns)
            {
                Assert.AreEqual(GridUnitType.Star, col.unit, "each column must be star-sized");
                Assert.AreEqual(25, col.value, "each column must be a 25* share");
            }

            Assert.AreEqual(4, result.renderedWidths.Count, "expected 4 rendered columns");
            foreach (var width in result.renderedWidths)
            {
                Assert.IsTrue(
                    Math.Abs(width - result.groupWidth * 0.25) < 4,
                    $"expected each column ~{result.groupWidth * 0.25}px (25% of {result.groupWidth}) but got {width}");
            }
        }

        [TestMethod]
        public void FourStackedGroupsEach25PercentHeight_RenderAsQuarters()
        {
            // the same mechanism vertically: 4 VerticalGroups stacked directly
            // on the form, each "height: 25%" -> 25* star host rows
            using var headless = HeadlessForm.Create();
            headless.Build(f =>
            {
                f.VerticalGroup(v => v.Text("Row 1"), style: "height: 25%");
                f.VerticalGroup(v => v.Text("Row 2"), style: new Style { heightPercent = 25 });
                f.VerticalGroup(v => v.Text("Row 3"), style: "height: 25%");
                f.VerticalGroup(v => v.Text("Row 4"), style: "height: 25%");
            }, width: 800, height: 800);

            var result = headless.On(v =>
            {
                var rows = v.Root.RowDefinitions
                    .Select(r => (unit: r.Height.GridUnitType, value: r.Height.Value))
                    .ToList();
                var renderedHeights = v.Children()
                    .OfType<Grid>()
                    .Select(g => g.Bounds.Height)
                    .ToList();
                return (rows, renderedHeights, hostHeight: v.Root.Bounds.Height);
            });

            Assert.AreEqual(4, result.rows.Count, "expected 4 host rows");
            foreach (var row in result.rows)
            {
                Assert.AreEqual(GridUnitType.Star, row.unit, "each row must be star-sized");
                Assert.AreEqual(25, row.value, "each row must be a 25* share");
            }

            Assert.AreEqual(4, result.renderedHeights.Count, "expected 4 rendered rows");
            foreach (var height in result.renderedHeights)
            {
                Assert.IsTrue(
                    Math.Abs(height - result.hostHeight * 0.25) < 4,
                    $"expected each row ~{result.hostHeight * 0.25}px (25% of {result.hostHeight}) but got {height}");
            }
        }
    }
}