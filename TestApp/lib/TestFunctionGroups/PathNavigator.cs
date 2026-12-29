using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using nac.Forms;

namespace TestApp.lib.TestFunctionGroups
{
    public class PathNavigator
    {
        private static nac.Logging.Logger log = new();

        /*
         A small in-memory "folder tree" we can point the demo at.
         key    = the committed path so far
         value  = the list of child segment names under that key
         */
        private static Dictionary<string, List<string>> BuildFakeTree(string separator)
        {
            string j = separator;
            return new Dictionary<string, List<string>>(StringComparer.Ordinal)
            {
                { string.Empty,                        new List<string> { "Root" } },
                { "Root",                               new List<string> { "Projects", "Shared", "Temp" } },
                { "Root" + j + "Projects",              new List<string> { "Forms", "Website", "Tools" } },
                { "Root" + j + "Projects" + j + "Forms",new List<string> { "Controls", "Builders" } },
                { "Root" + j + "Shared",                new List<string> { "Docs", "Media" } },
                { "Root" + j + "Temp",                  new List<string> { "cache" } },
            };
        }

        /*
         Generic-ish populator: given the committed path + the partial text, return the matching children.
         Pretends an async lookup.
         */
        private static Func<string, string, Task<IEnumerable<string>>> MakePopulator(Dictionary<string, List<string>> tree)
        {
            return async (committedPath, partialText) =>
            {
                // pretend we're hitting a server somewhere
                await Task.Delay(150);

                var key = committedPath ?? string.Empty;
                if (!tree.TryGetValue(key, out var children))
                {
                    return Enumerable.Empty<string>();
                }

                IEnumerable<string> result = children;
                if (!string.IsNullOrWhiteSpace(partialText))
                {
                    result = result.Where(n => n.StartsWith(partialText, StringComparison.OrdinalIgnoreCase));
                }

                return result;
            };
        }


        public static void PathNavigator_DefaultBackslash(Form f)
        {
            f.Model["myTreePath"] = "";
            var separator = "\\";
            var tree = BuildFakeTree(separator);
            var populator = MakePopulator(tree);

            f.PathNavigatorFor("myTreePath",
                    populateSubFolders: populator,
                    pathSeparator: separator,
                    onPathChanged: async (newPath) => { log.Debug($"New path is: {newPath}"); })
                .HorizontalGroup(hg =>
                {
                    hg.Text("Committed path: ")
                        .TextFor("myTreePath");
                })
                .ObjectViewer(tree);
        }


        public static void PathNavigator_CustomSeparator(Form f)
        {
            // same control, but the segments are separated by "::" (e.g. namespaced / virtual paths)
            f.Model["nsPath"] = "";
            var separator = "::";
            var tree = BuildFakeTree(separator);
            var populator = MakePopulator(tree);

            f.PathNavigatorFor("nsPath",
                    populateSubFolders: populator,
                    pathSeparator: separator,
                    initialPath: "Root::Shared",
                    onPathChanged: async (newPath) => { log.Debug($"New path is: {newPath}"); })
                .HorizontalGroup(hg =>
                {
                    hg.Text("Committed path: ")
                        .TextFor("nsPath");
                });
        }


        public static void LocalDiskTraversal(Form f)
        {
            // Walk the real local filesystem instead of a fake tree, cross-platform.
            //
            //   + DirectoryInfo(...).Root.FullName -> the platform root ("C:\" on Windows,
            //                                "/" on Linux/macOS).
            //   + Path.DirectorySeparatorChar       -> this OS's separator ("\\" on Windows,
            //                                "/" elsewhere).
            //   + Path.GetFileName()                -> turn a full child path back into just its
            //                                name (OS-agnostic).
            //   + Directory.GetDirectories()        -> immediate child folders of a path on any OS.
            //
            // The control's committed path holds just the segments it has chosen, joined by the
            // separator ("", "Windows", "Windows\System32", ...).  We re-attach the root to get
            // the real directory on disk: "" means "at the root".
            //
            // The folders are shown as a TreeView: the roots are the top folders under root, and
            // a node's children are enumerated lazily -- Directory.GetDirectories runs the first
            // time that node is expanded, never for the whole disk up front.  The same
            // enumeration (EnumerateFolderNodes) backs the navigator's populator, so the two can
            // never disagree about what is inside a folder.

            string separator = System.IO.Path.DirectorySeparatorChar.ToString();
            string root = new System.IO.DirectoryInfo(System.IO.Directory.GetCurrentDirectory())
                .Root.FullName;

            f.Model["localFolderPath"] = "";

            // The tree's roots: the immediate child folders of root.
            f.Model["localFolderTree"] = EnumerateFolderNodes(root);

            // Given (committedPath, partialText) return the matching immediate child-folder names.
            Func<string, string, Task<IEnumerable<string>>> populateSubFolders =
                (committedPath, partialText) =>
            {
                // Map the control's relative committed path back to an absolute directory on disk.
                string directory = string.IsNullOrEmpty(committedPath)
                    ? root
                    : System.IO.Path.Combine(root, committedPath);

                // Directory.GetDirectories returns full paths; Path.GetFileName gives just
                // the segment name, so it is identical on Windows and Unix.
                IEnumerable<string> children = EnumerateFolderNodes(directory)
                    .Select(node => node.Name);

                if (!string.IsNullOrWhiteSpace(partialText))
                {
                    children = children
                        .Where(name =>
                            name.StartsWith(partialText, StringComparison.OrdinalIgnoreCase));
                }

                return Task.FromResult(children);
            };

            f.PathNavigatorFor("localFolderPath",
                    populateSubFolders: populateSubFolders,
                    pathSeparator: separator,
                    initialPath: "",
                    onPathChanged: (newPath) =>
                    {
                        // Re-attach the root so the log shows the real absolute path.
                        string abs = string.IsNullOrEmpty(newPath) ? root : System.IO.Path.Combine(root, newPath);
                        log.Debug($"LocalDiskTraversal new path: {abs}");
                        return Task.CompletedTask;
                    })
                .HorizontalGroup(hg =>
                {
                    hg.Text("Browsing (segments): ")
                        .TextFor("localFolderPath");
                })
                .HorizontalGroup(hg =>
                {
                    hg.Text("Root: ")
                        .Text(root);
                })
                .Text("Folder tree (a node's children load the first time you expand it):")
                .TreeView<FolderNode>("localFolderTree",
                    labelSelector: node => node.Name,
                    childrenSelector: node => EnumerateFolderNodes(node.FullPath),
                    onSelectionChanged: node => log.Debug($"LocalDiskTraversal selected folder: {node.FullPath}"));
        }


        /*
         A node of the folder tree: the name shown in the tree plus the real
         directory on disk it points at (its children are enumerated from
         FullPath the first time the node is expanded).
        */
        private class FolderNode
        {
            public string Name { get; set; }
            public string FullPath { get; set; }
        }

        /*
         The immediate child folders of [directory] as tree nodes -- the single
         enumeration both the navigator's populator and the TreeView's lazy
         childrenSelector go through.  $-prefixed system folders ($Recycle.Bin
         etc.) are hidden; a folder we can't read (permissions, transient)
         yields an empty list instead of throwing.
        */
        private static List<FolderNode> EnumerateFolderNodes(string directory)
        {
            try
            {
                return System.IO.Directory
                    .GetDirectories(directory)
                    .Select(full => new FolderNode
                    {
                        Name = System.IO.Path.GetFileName(full),
                        FullPath = full
                    })
                    .Where(node => !node.Name.StartsWith("$"))
                    .ToList();
            }
            catch
            {
                // A folder we can't read (permissions, transient) shouldn't crash the control.
                return new List<FolderNode>();
            }
        }
    }
}
