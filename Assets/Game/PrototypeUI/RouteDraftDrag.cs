using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class RouteDraftDrag
    {
        public static GridPosition StepToward(
            GridPosition current,
            GridPosition target)
        {
            var delta_x = target.X - current.X;
            var delta_y = target.Y - current.Y;

            if (Mathf.Abs(delta_x) >= Mathf.Abs(delta_y)
                && delta_x != 0)
            {
                return new GridPosition(
                    current.X + System.Math.Sign(delta_x),
                    current.Y);
            }

            if (delta_y != 0)
            {
                return new GridPosition(
                    current.X,
                    current.Y + System.Math.Sign(delta_y));
            }

            return current;
        }
    }
}
