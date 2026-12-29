using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using nac.Forms.model;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-03: file drag & drop wiring.  AllowDropFiles enables drops on the
     * whole host; Style.OnDropFiles enables them on an individual control.
     * Both route through styleUtil.SetupFileDrop, which sets the control's
     * AllowDrop and subscribes DragOver/Drop.  A real drop payload can't be
     * synthesized headless, so these assert the wiring is in place (AllowDrop
     * is set exactly when SetupFileDrop ran).
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessDragDrop"
     */
    [TestClass]
    public class HeadlessDragDropTests
    {
        [TestMethod]
        public void AllowDropFiles_SetsAllowDropOnHost()
        {
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.AllowDropFiles(paths => Task.CompletedTask));

            var allowDrop = headless.On(v => DragDrop.GetAllowDrop(v.Root));
            Assert.IsTrue(allowDrop,
                "AllowDropFiles must enable AllowDrop on the host grid");
        }

        [TestMethod]
        public void StyleOnDropFiles_SetsAllowDropOnControl()
        {
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.Text("Drop files here",
                style: new Style { OnDropFiles = paths => { } }));

            var allowDrop = headless.On(v =>
            {
                var tb = v.Find<TextBlock>();
                Assert.IsNotNull(tb);
                return DragDrop.GetAllowDrop(tb);
            });

            Assert.IsTrue(allowDrop,
                "Style.OnDropFiles must wire file drop on the styled control");
        }
    }
}