using System.Numerics;

namespace ProjectAwesome.Core
{
    /// <summary>The points the pose tracker finds, in its own order. Left and right are the person's own.</summary>
    public enum BodyPart
    {
        Nose, LeftEyeInner, LeftEye, LeftEyeOuter, RightEyeInner, RightEye, RightEyeOuter, LeftEar, RightEar, MouthLeft, MouthRight,
        LeftShoulder, RightShoulder, LeftElbow, RightElbow, LeftWrist, RightWrist, LeftPinky, RightPinky, LeftIndex, RightIndex, LeftThumb, RightThumb,
        LeftHip, RightHip, LeftKnee, RightKnee, LeftAnkle, RightAnkle, LeftHeel, RightHeel, LeftFoot, RightFoot
    }

    public struct BodyPoint
    {
        /// <summary>Place in the camera's picture, mirrored: 0,0 is bottom left and 1,1 is top right, as in a mirror.</summary>
        public Vector2 Picture;
        /// <summary>Metres from the middle of the hips, on the room's axes, for a person facing the camera at the front.</summary>
        public Vector3 Metres;
        /// <summary>How sure the tracker is that the point can be seen, 0 to 1.</summary>
        public float Confidence;
    }

    /// <summary>Where a person's body is at one moment, as the tracker gave it.</summary>
    public sealed class BodyPose
    {
        public const int PartCount = 33;

        /// <summary>The lines of a simple stick figure.</summary>
        public static readonly (BodyPart from, BodyPart to)[] Bones =
        {
            (BodyPart.LeftShoulder, BodyPart.RightShoulder), (BodyPart.LeftHip, BodyPart.RightHip),
            (BodyPart.LeftShoulder, BodyPart.LeftHip), (BodyPart.RightShoulder, BodyPart.RightHip),
            (BodyPart.LeftShoulder, BodyPart.LeftElbow), (BodyPart.LeftElbow, BodyPart.LeftWrist), (BodyPart.LeftWrist, BodyPart.LeftIndex),
            (BodyPart.RightShoulder, BodyPart.RightElbow), (BodyPart.RightElbow, BodyPart.RightWrist), (BodyPart.RightWrist, BodyPart.RightIndex),
            (BodyPart.LeftHip, BodyPart.LeftKnee), (BodyPart.LeftKnee, BodyPart.LeftAnkle), (BodyPart.LeftAnkle, BodyPart.LeftFoot),
            (BodyPart.RightHip, BodyPart.RightKnee), (BodyPart.RightKnee, BodyPart.RightAnkle), (BodyPart.RightAnkle, BodyPart.RightFoot),
            (BodyPart.LeftEar, BodyPart.Nose), (BodyPart.Nose, BodyPart.RightEar)
        };

        public readonly BodyPoint[] Points = new BodyPoint[PartCount];
        /// <summary>False when nobody could be found. The points are then left over from before.</summary>
        public bool Found;
        /// <summary>When the picture reached us, in seconds.</summary>
        public double Time;
        /// <summary>The picture's width divided by its height.</summary>
        public float Aspect = 1;

        public BodyPoint this[BodyPart part] => Points[(int)part];

        /// <summary>
        /// Takes a point as MediaPipe gives it. In its picture 0,0 is top left, unmirrored. Its metres run to the
        /// camera's right, down, and away from the camera. The person faces the camera, so all three are reversed here.
        /// </summary>
        public void SetFromMediaPipe(int part, Vector2 picture, Vector3 metres, float confidence)
        {
            Points[part] = new BodyPoint { Picture = Vector2.One - picture, Metres = -metres, Confidence = confidence };
        }

        public void CopyFrom(BodyPose other)
        {
            Found = other.Found;
            Time = other.Time;
            Aspect = other.Aspect;
            other.Points.CopyTo(Points, 0);
        }
    }
}
