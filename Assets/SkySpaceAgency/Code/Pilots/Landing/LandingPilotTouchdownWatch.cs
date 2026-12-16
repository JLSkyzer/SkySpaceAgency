using System;
using System.Globalization;
using KSP.Sim;
using KTools;
using SkySpaceAgency.Landing.Braking;
using UnityEngine;

namespace SkySpaceAgency.Landing
{
    // What the vessel does in the last 50 m and the 6 s after touchdown, twice a second: how far it leans off the vertical,
    // how fast it sideslips and spins. A booster that landed 3 m from its target then fell over, and the log had none of it.
    public partial class LandingPilot
    {
        public const double touchdown_watch_period_s = 0.5, touchdown_watch_after_s = 6;
        double watch_next_UT, watch_until_UT = double.NaN;

        void TickTouchdownWatch()
        {
            if (current_vessel?.VesselVehicle == null)
                return;
            bool final = isRunning && mode == Mode.TouchDown && FinalDescent.IsFinal(altitude);
            double now = GeneralTools.Current_UT;
            bool after = !double.IsNaN(watch_until_UT) && now < watch_until_UT;
            if ((!final && !after) || now < watch_next_UT)
                return;
            watch_next_UT = now + touchdown_watch_period_s;
            LogTouchdownWatch(after ? "after landing" : "final descent");
        }

        void LogTouchdownWatch(string stage)
        {
            try
            {
                Vector up = current_vessel.VesselVehicle.Up;
                Vector velocity = current_vessel.VesselVehicle.SurfaceVelocity;
                velocity.Reframe(up.coordinateSystem);
                double horizontal = Math.Sqrt(velocity.vector.x * velocity.vector.x + velocity.vector.z * velocity.vector.z);
                Rotation rotation = Rotation.Reframed(current_vessel.GetRotation(), up.coordinateSystem);
                Vector3d nose = (rotation.localRotation * Vector3.up).normalized;
                double lean = Vector3d.Angle(nose, up.vector.normalized);
                double spin = current_vessel.GetAngularSpeed().vector.magnitude * 180 / Math.PI;
                logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                    "[Landing] touchdown watch ({0}): height {1:0.0} m, sideways {2:0.00} m/s, down {3:0.00} m/s, leaning {4:0.0}° off the vertical, spinning {5:0.0}°/s, throttle {7:0} %, landed {6}",
                    stage, altitude, horizontal, -velocity.vector.y, lean, spin, current_vessel.VesselComponent.LandedOrSplashed,
                    current_vessel.GetThrottle() * 100));
            }
            catch (Exception e)
            {
                logger.LogWarning("[Landing] touchdown watch failed: " + e.Message);
                watch_until_UT = double.NaN;
            }
        }
    }
}
