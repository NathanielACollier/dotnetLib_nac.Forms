using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using Tests.HeadlessTesting.models;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-07: StatusBarFor binds the status TextBlock to a model field one-way;
     * SetStatusBar is the imperative feed (through the model when a bound field
     * exists, otherwise a plain row).  Rendered headless -- no Display().
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessStatusBar"
     */
    [TestClass]
    public class HeadlessStatusBarTests
    {
        [TestMethod]
        public void StatusBarFor_BindsModelField_OneWay()
        {
            var model = new StatusModel { Status = "Ready" };
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.StatusBarFor("Status"), dataContext: model);

            Assert.AreEqual("Ready", headless.On(v => v.Find<TextBlock>()?.Text));

            headless.Run(() => model.Status = "Syncing...");
            headless.Pump();

            Assert.AreEqual("Syncing...", headless.On(v => v.Find<TextBlock>()?.Text),
                "a model change must push through to the status bar");
        }

        [TestMethod]
        public void SetStatusBar_Imperative_CreatesAndUpdateRow()
        {
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.SetStatusBar("Initial"));

            Assert.AreEqual("Initial", headless.On(v => v.Find<TextBlock>()?.Text));

            headless.Run(() => headless.Form.SetStatusBar("Updated"));
            headless.Pump();

            Assert.AreEqual("Updated", headless.On(v => v.Find<TextBlock>()?.Text),
                "SetStatusBar must update the row it created");
        }

        [TestMethod]
        public void SetStatusBar_WithBoundField_GoesThroughModel()
        {
            var model = new StatusModel();
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.StatusBarFor("Status"), dataContext: model);

            headless.Run(() => headless.Form.SetStatusBar("via model"));
            headless.Pump();

            Assert.AreEqual("via model", model.Status,
                "SetStatusBar must push through the bound model field");
            Assert.AreEqual("via model", headless.On(v => v.Find<TextBlock>()?.Text),
                "the bound bar must reflect the model value");
        }
    }
}