using System.Collections.Generic;
using nac.ViewModelBase;

namespace Tests.HeadlessTesting.models
{
    /**
     * A plain node for the ADD-04 TreeView tests.  TreeView<T> builds its roots
     * from a model field holding IEnumerable<T> and asks childrenSelector for a
     * node's children the first time it is expanded (lazy).
     */
    public class TreeNode
    {
        public string Name { get; set; }

        public List<TreeNode> Children { get; } = new List<TreeNode>();
    }

    /**
     * Holds the tree roots for TreeView tests.  The field must exist on the
     * DataContext -- TreeView throws if the model field is invalid.
     */
    public class TreeModel : ViewModelBase
    {
        public List<TreeNode> Items
        {
            get => GetValue(() => Items);
            set => SetValue(() => Items, value);
        }
    }
}