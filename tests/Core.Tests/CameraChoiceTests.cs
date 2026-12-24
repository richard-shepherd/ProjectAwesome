using ProjectAwesome.Core;
using Xunit;

public class CameraChoiceTests
{
    [Theory]
    [InlineData(new[] { "Integrated Webcam", "1080P FHD USB Webcam" }, "1080p fhd", 1)]
    [InlineData(new[] { "Integrated Webcam", "Some other camera" }, "1080P FHD USB Webcam", 1)]
    [InlineData(new[] { "Integrated Webcam" }, "1080P FHD USB Webcam", 0)]
    [InlineData(new[] { "Integrated Webcam", "USB Webcam" }, null, 1)]
    [InlineData(new[] { "Integrated Webcam", "USB Webcam" }, "Integrated", 0)]
    [InlineData(new string[0], "1080P FHD USB Webcam", -1)]
    public void Prefers_the_wanted_camera_then_an_external_one(string[] cameras, string? wanted, int expected) =>
        Assert.Equal(expected, CameraChoice.Choose(cameras, wanted));
}
