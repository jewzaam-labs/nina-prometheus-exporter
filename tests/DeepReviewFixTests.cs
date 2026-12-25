using Moq;
using NINA.Image.ImageData;
using NINA.Plugin.PrometheusExporter.Stream;
using NINA.Profile.Interfaces;
using NINA.WPF.Base.Interfaces.Mediator;
using System.Globalization;
using Xunit;

namespace NINA.Plugin.PrometheusExporter.Tests;

public class DeepReviewFixTests
{
    [Theory]
    [InlineData(false, "running on 127.0.0.1:9876", 1.0)]
    [InlineData(true, "running on 127.0.0.1:9876", 0.0)]
    [InlineData(false, "starting", 0.0)]
    [InlineData(false, "failed: address in use", 0.0)]
    [InlineData(false, "stopped", 0.0)]
    public void UpValue_IsOneOnlyWhenSubscribedAndListening(bool subscribeFailed, string status, double expected)
    {
        Assert.Equal(expected, PrometheusExporterPlugin.UpValue(subscribeFailed, status));
    }

    [Fact]
    public void BuildExposureLabels_UsesInvariantCulture()
    {
        var profile = new Mock<IProfileService>();
        profile.Setup(p => p.ActiveProfile.Name).Returns("test");
        var metrics = new ImageMetrics(new MetricFactory(profile.Object), new Mock<IImageSaveMediator>().Object);
        var args = new ImageSavedEventArgs
        {
            Filter = "L",
            MetaData = new ImageMetaData
            {
                Image = new ImageParameter { ExposureTime = 1.5, Binning = "1x1" },
                Camera = new CameraParameter { Gain = -1, Offset = 50 }
            }
        };
        var old = CultureInfo.CurrentCulture;
        try
        {
            // sv-SE uses a comma decimal separator and U+2212 as the minus sign.
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            var labels = metrics.BuildExposureLabels(args);
            Assert.Equal("1.50", labels[2]);
            Assert.Equal("-1", labels[4]);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }
}
