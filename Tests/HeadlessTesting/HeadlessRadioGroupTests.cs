using System.Linq;
using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms;
using Tests.HeadlessTesting.models;

namespace Tests.HeadlessTesting
{
    /**
     * ADD-05: RadioGroup binds a set of radio buttons to ONE model field -- the
     * option whose Value equals the current model value starts checked, and
     * picking a radio writes its Value back.  RadioButton is the stateless
     * single-radio variant.  Rendered headless -- no Display().
     *
     * RUN FILTERED (headless contamination rule §6):
     *   dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~HeadlessRadioGroup"
     */
    [TestClass]
    public class HeadlessRadioGroupTests
    {
        [TestMethod]
        public void RadioGroup_OptionMatchingModel_StartsChecked()
        {
            var model = new RadioModel { Selection = "B" };
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.RadioGroup("Selection",
                new[] { ("A", "A"), ("B", "B"), ("C", "C") }), dataContext: model);

            var radios = headless.On(v => v.Descendants().OfType<RadioButton>()
                .Select(r => (content: r.Content?.ToString(), isChecked: r.IsChecked)).ToList());

            Assert.AreEqual(3, radios.Count, "all three options must be rendered");
            Assert.AreEqual(1, radios.Count(r => r.isChecked == true),
                "exactly one radio (the one matching the model) must be checked");
            Assert.AreEqual("B", radios.First(r => r.isChecked == true).content,
                "the checked radio must be the one whose Value equals the model value");
        }

        [TestMethod]
        public void RadioGroup_PickOption_WritesValueToModel()
        {
            var model = new RadioModel { Selection = "A" };
            using var headless = HeadlessForm.Create();

            headless.Build(f => f.RadioGroup("Selection",
                new[] { ("A", "A"), ("B", "B") }), dataContext: model);

            // pick "B" on the UI thread; the group writes its Value back
            headless.On(v =>
            {
                var b = v.Descendants().OfType<RadioButton>()
                    .First(r => (r.Content as string) == "B");
                b.IsChecked = true;
            });
            headless.Pump();

            Assert.AreEqual("B", model.Selection,
                "picking a radio must write its Value back to the model field");
        }

        [TestMethod]
        public void RadioButton_Stateless_ReportsToggle()
        {
            using var headless = HeadlessForm.Create();
            bool? last = null;

            headless.Build(f => f.RadioButton("Solo", false, isChecked => last = isChecked));

            var radio = headless.On(v => v.Find<RadioButton>());
            Assert.IsNotNull(radio, "the stateless RadioButton must be added");

            headless.Run(() => radio.IsChecked = true);
            headless.Pump();

            Assert.AreEqual(true, last, "the onToggled callback must report the new state");
        }
    }
}