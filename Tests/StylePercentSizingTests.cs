using Microsoft.VisualStudio.TestTools.UnitTesting;
using nac.Forms.lib;

namespace Tests
{
    /**
     * Percent-based Style sizing: "width: 25%" / "height: 25%" in a CSS style
     * string must land on Style.widthPercent / Style.heightPercent (NOT the
     * pixel width/height), so the Grid-based containers can turn them into
     * proportional (star) rows/columns.  Pixel values keep their old path.
     */
    [TestClass]
    public class StylePercentSizingTests
    {
        [TestMethod]
        public void FromCss_PercentWidth_GoesToWidthPercent()
        {
            var style = styleUtil.fromCSS("width: 25%");

            Assert.IsTrue(style.widthPercent.IsSet);
            Assert.AreEqual(25, style.widthPercent.Value);
            Assert.IsFalse(style.width.IsSet, "a percent width must not set the pixel width");
        }

        [TestMethod]
        public void FromCss_PercentHeight_GoesToHeightPercent()
        {
            var style = styleUtil.fromCSS("height: 25%");

            Assert.IsTrue(style.heightPercent.IsSet);
            Assert.AreEqual(25, style.heightPercent.Value);
            Assert.IsFalse(style.height.IsSet, "a percent height must not set the pixel height");
        }

        [TestMethod]
        public void FromCss_PixelWidth_StaysPixelWidth()
        {
            var style = styleUtil.fromCSS("width: 100px");

            Assert.IsTrue(style.width.IsSet);
            Assert.AreEqual(100, style.width.Value);
            Assert.IsFalse(style.widthPercent.IsSet);
        }

        [TestMethod]
        public void FromCss_UnitlessWidth_StaysPixelWidth()
        {
            // legacy behavior: "width: 100" (no unit) is pixels
            var style = styleUtil.fromCSS("width: 100");

            Assert.IsTrue(style.width.IsSet);
            Assert.AreEqual(100, style.width.Value);
            Assert.IsFalse(style.widthPercent.IsSet);
        }

        [TestMethod]
        public void FromCss_MixedPercentAndPixel_BothRouted()
        {
            var style = styleUtil.fromCSS("width: 25%; height: 200px");

            Assert.IsTrue(style.widthPercent.IsSet);
            Assert.AreEqual(25, style.widthPercent.Value);
            Assert.IsTrue(style.height.IsSet);
            Assert.AreEqual(200, style.height.Value);
            Assert.IsFalse(style.heightPercent.IsSet);
        }
    }
}