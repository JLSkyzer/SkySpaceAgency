using System;

namespace SkySpaceAgency.Landing
{
    // What BoostBackBurn needs from whoever flies it: where to land, how to flip, how hard the engines
    // can push, and two gates. Until R2.3 it read these from LandingPilot.Instance in four places; the
    // Land path now gets exactly the same values through BoostBackContext.ForLanding(), and the Return
    // pilot supplies its own (the chosen return place, an unpowered flip, its own thrust reading, and
    // the clearance gate).
    //
    // Every member is a delegate, read each time it is needed (never cached), so a context built from
    // LandingPilot.Instance still sees the settings the player changes while the burn runs, as before.
    public sealed class BoostBackContext
    {
        // Degrees. The point the coast is aimed at.
        public Func<double> TargetLatitude;
        public Func<double> TargetLongitude;
        // True: the engines run during the flip (the Land flavour's choice); false: rotation only.
        public Func<bool> PoweredFlip;
        // Full-thrust acceleration (m/s^2) of the engines the burn flies with.
        public Func<double> MaxAccel;
        // Null: no cap. The highest throttle the burn may apply right now (the Return's flip: a very small push).
        public Func<double> ThrottleCap;

        // Null (Land): always allowed. Return: the clearance gate. While it answers false the throttle
        // is 0, whatever the burn wants; it is asked every frame, and a burn under way is cut at once.
        public Func<bool> MayFire;
        // Null (Land): the vessel turns as soon as the burn is known. Return: false until the flip
        // phase, so the burn is solved (its direction is needed for the clearance) without turning yet.
        public Func<bool> MayTurn;

        // Delta-v that has to be left for what comes after this burn. Land: 600 m/s (the landing burn).
        // Return judges its whole budget before it starts (ReturnBudget), so it passes 0 here.
        public double ReserveMps = BoostBackBurn.landing_reserve_mps;

        // The start of every log line of the burn.
        public string LogTag = "[Boost-back]";
        // The start of every status line of the burn (the Land tab shows it as it is).
        public string StatusTag = "Boost-back:";

        // The Land pilot's values, read from LandingPilot.Instance at the time of each call.
        public static BoostBackContext ForLanding()
        {
            return new BoostBackContext
            {
                TargetLatitude = () => LandingPilot.Instance.settings.target_latitude.V,
                TargetLongitude = () => LandingPilot.Instance.settings.target_longitude.V,
                PoweredFlip = () => LandingPilot.Instance.settings.boost_back_flip.V == FlipStyle.Powered,
                MaxAccel = () =>
                {
                    var burn = LandingPilot.Instance.burn_dV;
                    return burn.active_dv > 0 ? burn.active_dv : burn.full_dv;
                },
            };
        }

        // The gate answer, with the "no delegate" default. A delegate that throws shuts the gate (never opens it).
        public bool FireAllowed()
        {
            if (MayFire == null)
                return true;
            try
            {
                return MayFire();
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The cap of this moment; 1 without a delegate, 0 when the delegate throws (never more than asked).
        public double Cap()
        {
            if (ThrottleCap == null)
                return 1;
            try
            {
                double c = ThrottleCap();
                return double.IsNaN(c) ? 0 : c;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public bool TurnAllowed()
        {
            if (MayTurn == null)
                return true;
            try
            {
                return MayTurn();
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
