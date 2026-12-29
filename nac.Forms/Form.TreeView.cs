using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;

namespace nac.Forms
{
    public partial class Form
    {
        /*
         * Fluent TreeView over a model field holding IEnumerable<T>.
         *
         * + roots are built from the model value at call time
         * + children are lazy: when childrenSelector is given, each node asks
         *   for its children the first time it is expanded (FFS folder trees
         *   can be huge -- never materialize them up front).  Each lazy node is
         *   seeded with a placeholder item: both Avalonia themes hide the
         *   chevron of a childless node (:empty), and Avalonia only honors the
         *   expand gestures on nodes that have items -- without the placeholder
         *   a lazy node could never be expanded in the first place.  The first
         *   expansion swaps the placeholder for the real children (enumeration
         *   is synchronous, so the placeholder is never seen).
         * + selection: onSelectionChanged fires with the node's item whenever
         *   that node becomes selected
         *
         * The in-code TreeViewItem construction follows the precedent in
         * lib/ObjectPropertiesView/TreeViewObjectPropertiesBuilder.cs.
         */
        public Form TreeView<T>(string itemsModelFieldName,
            Func<T, string> labelSelector,
            Func<T, IEnumerable<T>> childrenSelector = null,
            Action<T> onSelectionChanged = null,
            model.Style style = null)
        {
            if (labelSelector == null)
            {
                throw new Exception($"{nameof(labelSelector)} is required for {nameof(TreeView)}.");
            }

            var tree = new Avalonia.Controls.TreeView();
            lib.styleUtil.style(this, tree, style);

            var modelResult = getModelValue(itemsModelFieldName);

            if (modelResult.invalid)
            {
                throw new Exception($"Model field [{itemsModelFieldName}] specified for {nameof(TreeView)} is invalid.");
            }

            if (modelResult.Value is IEnumerable<T> rootItems)
            {
                foreach (var item in rootItems)
                {
                    tree.Items.Add(CreateNode(item));
                }
            }
            else if (modelResult.Value != null)
            {
                throw new Exception(
                    $"Model field [{itemsModelFieldName}] must hold an IEnumerable<{typeof(T).Name}> for {nameof(TreeView)}, " +
                    $"but it holds {modelResult.Value.GetType().Name}.");
            }
            // a null/missing model field simply starts with an empty tree

            AddRowToHost(tree);
            return this;


            Avalonia.Controls.TreeViewItem CreateNode(T item)
            {
                var node = new Avalonia.Controls.TreeViewItem
                {
                    Header = labelSelector(item),
                    Tag = item, // keep the item so selection can hand it back
                };

                if (onSelectionChanged != null)
                {
                    node.GetObservable(Avalonia.Controls.TreeViewItem.IsSelectedProperty)
                        .Subscribe(new Avalonia.Reactive.AnonymousObserver<bool>(isSelected =>
                        {
                            if (isSelected)
                            {
                                onSelectionChanged(item);
                            }
                        }));
                }

                if (childrenSelector != null)
                {
                    bool childrenPopulated = false;

                    /*
                     Keep the node expandable: both Avalonia themes hide the
                     expand chevron of a childless node (:empty pseudo-class),
                     and Avalonia only honors the expand gestures (chevron
                     click, double-tap, keyboard) on nodes that have items.
                     The placeholder is swapped for the real children on the
                     first expansion (see the note at the top of this file).
                    */
                    var placeholder = new Avalonia.Controls.TreeViewItem { Header = "..." };
                    node.Items.Add(placeholder);

                    node.GetObservable(Avalonia.Controls.TreeViewItem.IsExpandedProperty)
                        .Subscribe(new Avalonia.Reactive.AnonymousObserver<bool>(isExpanded =>
                        {
                            if (isExpanded && !childrenPopulated)
                            {
                                childrenPopulated = true;

                                node.Items.Remove(placeholder);

                                foreach (var child in childrenSelector(item) ?? Enumerable.Empty<T>())
                                {
                                    node.Items.Add(CreateNode(child));
                                }
                            }
                        }));
                }

                return node;
            }
        }
    }
}