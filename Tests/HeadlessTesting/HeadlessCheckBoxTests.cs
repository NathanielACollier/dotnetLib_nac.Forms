using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using Tests.HeadlessTesting.models;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-01: CheckBoxFor binds a bool model field two-way to a CheckBox, and
     * the stateless CheckBox(text, onToggled) reports every toggle.  Rendered
     * headless through the real Form -- no Display() (headless contamination
     * rule, docs/AGENTS_nacFormsHeadlessTestSetup.md §6).
     *
     * RUN FILTERED:
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessCheckBox"
     */
    [TestClass]
    public class HeadlessCheckBoxTests
    {
        [TestMethod]
        public void CheckBoxFor_AddsCheckBox_InitialStateFromModel()
        {
            var model = new FlagModel(); // Flag defaults to false
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.CheckBoxFor("Flag", "My Flag"), dataContext: model);

            var (found, isChecked, content) = headless.On(v =>
            {
                var cb = v.Find<CheckBox>();
                return (found: cb != null, isChecked: cb?.IsChecked, content: cb?.Content?.ToString());
            });

            Assert.IsTrue(found, "CheckBoxFor must add a CheckBox to the form");
            Assert.AreEqual("My Flag", content, "the CheckBox must carry its text");
            Assert.AreEqual(false, isChecked, "a plain bool model starts unchecked");
        }

        [TestMethod]
        public void CheckBoxFor_ModelChange_PushesToCheckBox()
        {
            var model = new FlagModel { Flag = true };
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.CheckBoxFor("Flag", "My Flag"), dataContext: model);

            // the model was already true when the form bound -> checkbox reflects it
            Assert.AreEqual(true, headless.On(v => v.Find<CheckBox>()?.IsChecked));

            // a later model change pushes through to the control
            headless.Run(() => model.Flag = false);
            headless.Pump();

            Assert.AreEqual(false, headless.On(v => v.Find<CheckBox>()?.IsChecked));
        }

        [TestMethod]
        public void CheckBoxFor_Toggle_WritesBackToModel()
        {
            var model = new FlagModel();
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.CheckBoxFor("Flag", "My Flag"), dataContext: model);

            var checkBox = headless.On(v => v.Find<CheckBox>());
            Assert.IsNotNull(checkBox);

            headless.Run(() => checkBox.IsChecked = true);
            headless.Pump();

            Assert.AreEqual(true, model.Flag, "toggling the CheckBox must write back to the model");
        }

        [TestMethod]
        public void CheckBox_Stateless_ReportsToggleWithoutModel()
        {
            using var headless = HeadlessForm.Create();
            bool? lastToggled = null;

            headless.Build(f => f.CheckBox("Stateless", isChecked => lastToggled = isChecked));

            var checkBox = headless.On(v => v.Find<CheckBox>());
            Assert.IsNotNull(checkBox, "the stateless CheckBox must be added");

            headless.Run(() => checkBox.IsChecked = true);
            headless.Pump();

            Assert.AreEqual(true, lastToggled, "the onToggled callback must report the new state");
        }
    }
}