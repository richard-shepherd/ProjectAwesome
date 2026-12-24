using System.Numerics;
using ProjectAwesome.Core;
using Xunit;

public class BodyPoseTests
{
    [Fact]
    public void Raised_right_hand_is_up_and_right_as_in_a_mirror()
    {
        // Facing the camera, a person's right hand is on the left of its picture. Reaching out brings it nearer.
        var pose = new BodyPose();
        pose.SetFromMediaPipe((int)BodyPart.RightWrist, new Vector2(0.2f, 0.1f), new Vector3(-0.6f, -0.7f, -0.4f), 0.9f);
        var hand = pose[BodyPart.RightWrist];
        Assert.Equal(0.8f, hand.Picture.X, 5);
        Assert.Equal(0.9f, hand.Picture.Y, 5);
        // The room has right, up and towards the front wall as positive.
        Assert.Equal(new Vector3(0.6f, 0.7f, 0.4f), hand.Metres);
        Assert.Equal(0.9f, hand.Confidence);
    }

    [Fact]
    public void Parts_are_in_the_trackers_order()
    {
        Assert.Equal(BodyPose.PartCount, Enum.GetValues<BodyPart>().Length);
        Assert.Equal(11, (int)BodyPart.LeftShoulder);
        Assert.Equal(16, (int)BodyPart.RightWrist);
        Assert.Equal(23, (int)BodyPart.LeftHip);
        Assert.Equal(32, (int)BodyPart.RightFoot);
    }
}
