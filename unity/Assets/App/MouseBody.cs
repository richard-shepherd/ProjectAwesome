using ProjectAwesome.Core;
using UnityEngine;

namespace ProjectAwesome.App
{
    /// <summary>Stands in for a tracked person: the mouse is a hand, and the wheel is how far apart the hands are.</summary>
    public sealed class MouseBody : IBodySource
    {
        private readonly RoomView _view;
        private Vector3 _pointing = Vector3.forward;
        private float _spread = 0.35f;

        public MouseBody(RoomView view) { _view = view; }

        /// <summary>Whether the mouse is shaping the effect just now. Looking around with the right button does not count.</summary>
        public static bool InUse => Application.isFocused && !Input.GetMouseButton(1) &&
            (Input.GetMouseButton(0) || Input.mouseScrollDelta.y != 0 || Input.GetAxisRaw("Mouse X") != 0 || Input.GetAxisRaw("Mouse Y") != 0);

        public BodyInput Read(float dt)
        {
            _spread = Mathf.Clamp01(_spread + Input.mouseScrollDelta.y * 0.05f);
            if (Application.isFocused && _view.TryPointing(Input.mousePosition, out var d)) _pointing = d;
            return new BodyInput { Pointing = _pointing.ToCore(), Spread = _spread, Holding = Input.GetMouseButton(0),
                Right = new HandPoint { Pointing = _pointing.ToCore(), Sure = 1, Brush = _pointing.ToCore(), Reach = 1 } };
        }
    }
}
