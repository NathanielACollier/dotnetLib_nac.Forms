using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using Tests.HeadlessTesting.models;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-04: TreeView builds its roots from a model field holding
     * IEnumerable<T>, populates a node's children lazily the first time it is
     * expanded, and fires onSelectionChanged with the node's item.  Rendered
     * headless -- no Display().
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessTreeView"
     */
    [TestClass]
    public class HeadlessTreeViewTests
    {
        [TestMethod]
        public void TreeView_BuildsRootsFromModel()
        {
            var model = new TreeModel
            {
                Items = new List<TreeNode>
                {
                    new TreeNode { Name = "Root 1" },
                    new TreeNode { Name = "Root 2" },
                }
            };
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.TreeView<TreeNode>("Items", item => item.Name),
                dataContext: model);

            // read the TreeView's logical items (not the visual tree) so the
            // assertion does not depend on virtualization
            var headers = headless.On(v =>
            {
                var tree = v.Find<TreeView>();
                return tree.Items.OfType<TreeViewItem>()
                    .Select(n => n.Header?.ToString()).ToList();
            });

            Assert.AreEqual(2, headers.Count, "both roots must be added");
            CollectionAssert.AreEqual(new[] { "Root 1", "Root 2" }, headers,
                "roots must carry the labelSelector's text, in order");
        }

        [TestMethod]
        public void TreeView_ChildrenAreLazy_PopulatedOnExpand()
        {
            var root = new TreeNode { Name = "Root" };
            root.Children.Add(new TreeNode { Name = "Child 1" });
            root.Children.Add(new TreeNode { Name = "Child 2" });
            var model = new TreeModel { Items = new List<TreeNode> { root } };

            using var headless = HeadlessForm.Create();

            headless.Build(f => f.TreeView<TreeNode>("Items",
                item => item.Name, item => item.Children), dataContext: model);

            var before = headless.On(v =>
            {
                var node = v.Find<TreeViewItem>();
                // read the placeholder's Tag on the UI thread (Avalonia controls
                // verify thread access on property gets)
                var placeholderTag = node?.Items.Count == 1
                    ? (node.Items[0] as TreeViewItem)?.Tag
                    : null;
                return (node: node, header: node?.Header?.ToString(), childCount: node?.Items.Count ?? -1, placeholderTag: placeholderTag);
            });

            Assert.IsNotNull(before.node, "the root node must be rendered");
            Assert.AreEqual("Root", before.header);
            /*
             * Before expansion the node holds exactly one item: the placeholder
             * that keeps the themes' expand chevron visible (a childless
             * node's chevron is hidden, and Avalonia only honors the expand
             * gestures on nodes that have items -- see Form.TreeView).  The
             * real children must not be there yet.
             */
            Assert.AreEqual(1, before.childCount,
                "the node must hold only the expand-enabling placeholder before expansion");
            Assert.IsNull(before.placeholderTag,
                "the placeholder is not a real child -- children must stay lazy until expanded");

            headless.Run(() => before.node.IsExpanded = true);
            headless.Pump();

            var after = headless.On(v =>
            {
                var node = v.Find<TreeViewItem>();
                var first = node.Items.Count > 0 ? (node.Items[0] as TreeViewItem) : null;
                return (childCount: node.Items.Count, firstHeader: first?.Header?.ToString());
            });

            Assert.AreEqual(2, after.childCount,
                "expanding the node must populate its children");
            Assert.AreEqual("Child 1", after.firstHeader,
                "children must carry the labelSelector's text");
        }

        [TestMethod]
        public void TreeView_ExpandNodeWithNoChildren_PlaceholderIsGone()
        {
            // A node whose childrenSelector yields nothing (an empty folder):
            // expanding it must leave the node childless -- the placeholder is
            // removed, so the theme hides the chevron again and the node reads
            // as a leaf.
            var root = new TreeNode { Name = "Root" };   // no children
            var model = new TreeModel { Items = new List<TreeNode> { root } };

            using var headless = HeadlessForm.Create();

            headless.Build(f => f.TreeView<TreeNode>("Items",
                item => item.Name, item => item.Children), dataContext: model);

            var node = headless.On(v => v.Find<TreeViewItem>());
            Assert.IsNotNull(node, "the root node must be rendered");
            Assert.AreEqual(1, node.Items.Count,
                "before expansion the node holds only the placeholder");

            headless.Run(() => node.IsExpanded = true);
            headless.Pump();

            var after = headless.On(v => v.Find<TreeViewItem>());
            Assert.AreEqual(0, after.Items.Count,
                "expanding a childless node must remove the placeholder and add no children");
        }

        [TestMethod]
        public void TreeView_Selection_FiresCallback()
        {
            var root = new TreeNode { Name = "Root" };
            var model = new TreeModel { Items = new List<TreeNode> { root } };
            TreeNode selected = null;

            using var headless = HeadlessForm.Create();

            headless.Build(f => f.TreeView<TreeNode>("Items", item => item.Name,
                onSelectionChanged: item => selected = item), dataContext: model);

            var rootNode = headless.On(v => v.Find<TreeViewItem>());
            Assert.IsNotNull(rootNode);

            headless.Run(() => rootNode.IsSelected = true);
            headless.Pump();

            Assert.IsNotNull(selected, "selecting a node must fire onSelectionChanged");
            Assert.AreEqual("Root", selected.Name,
                "the callback must receive the selected node's item");
        }
    }
}