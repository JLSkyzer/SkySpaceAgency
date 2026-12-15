using System;
using UnityEngine;

namespace SkySpaceAgency.Landing
{
    // A large turn, given to the SAS as a direction that moves toward the goal instead of the goal itself: it speeds up,
    // cruises and brakes at rates a long booster can follow. Seen in game: pointed straight at the goal, the SAS reached
    // 28°/s, did not brake, and swung 144° past it. Pure.
    public sealed class SlewProfile
    {
        // Under what a booster showed it can do (about 4°/s² with RCS and reaction wheels).
        public const double accel_dps2 = 2.5, max_rate_dps = 15;
        // How far ahead of the nose the direction may run: a slower vessel is waited for.
        public const double max_lead_deg = 12;
        const double max_step_s = 0.5;

        Vector3d aim;
        double last_s = double.NaN;

        public double rate_dps { get; private set; }

        public void Reset()
        {
            last_s = double.NaN;
            rate_dps = 0;
        }

        // The direction to point at now. nose, goal: unit vectors in the same frame.
        public Vector3d Next(Vector3d nose, Vector3d goal, double now_s)
        {
            if (double.IsNaN(last_s))
            {
                aim = nose;
                rate_dps = 0;
                last_s = now_s;
            }
            double dt = Math.Max(0, Math.Min(max_step_s, now_s - last_s));
            last_s = now_s;
            double left = Vector3d.Angle(aim, goal);
            rate_dps = Math.Min(Math.Min(max_rate_dps, rate_dps + accel_dps2 * dt), Math.Sqrt(2 * accel_dps2 * left));
            aim = Toward(aim, goal, rate_dps * dt);
            if (Vector3d.Angle(nose, aim) > max_lead_deg)
            {
                aim = Toward(nose, aim, max_lead_deg);
                // Held back: no speed is saved up for later beyond what the vessel is doing.
                if (dt > 0)
                    rate_dps = Math.Min(rate_dps, Math.Max(0, left - Vector3d.Angle(aim, goal)) / dt);
            }
            return aim;
        }

        // `from` turned toward `to` by at most max_deg.
        public static Vector3d Toward(Vector3d from, Vector3d to, double max_deg)
        {
            double angle = Vector3d.Angle(from, to);
            if (angle <= max_deg)
                return to.normalized;
            Vector3d start = from.normalized;
            Vector3d side = to - start * Vector3d.Dot(to, start);
            if (side.magnitude < 1e-6)
            {
                // Straight behind: any way round.
                Vector3d any = Math.Abs(start.y) < 0.9 ? new Vector3d(0, 1, 0) : new Vector3d(1, 0, 0);
                side = any - start * Vector3d.Dot(any, start);
            }
            double radians = max_deg * Math.PI / 180;
            return start * Math.Cos(radians) + side.normalized * Math.Sin(radians);
        }
    }
}
