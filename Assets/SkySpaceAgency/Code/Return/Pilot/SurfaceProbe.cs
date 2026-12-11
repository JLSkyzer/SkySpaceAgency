using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>How far the surface height can be trusted. Ordered: None &lt; Low &lt; Medium &lt; High.</summary>
    public enum SurfaceConfidence { None = 0, Low = 1, Medium = 2, High = 3 }

    /// <summary>Where the surface height came from.</summary>
    public enum SurfaceSource { None, Rays, Scenery, Surface, Ground }

    /// <summary>
    /// One downward ray of the footprint. <see cref="OffsetX"/> / <see cref="OffsetZ"/> are the lateral offset in metres
    /// from the vessel axis; <see cref="HitHeight"/> is the distance in metres from the vessel reference down to the
    /// hit (positive = below), NaN or infinite = no hit. <see cref="IsOwn"/> marks a hit on one of our own parts.
    /// </summary>
    public readonly struct RaySample
    {
        public readonly double OffsetX;
        public readonly double OffsetZ;
        public readonly double HitHeight;
        public readonly bool IsOwn;
        public readonly string Label;

        public RaySample(double offsetX, double offsetZ, double hitHeight, bool isOwn = false, string label = null)
        {
            OffsetX = offsetX;
            OffsetZ = offsetZ;
            HitHeight = hitHeight;
            IsOwn = isOwn;
            Label = label ?? "";
        }

        public static RaySample Hit(double offsetX, double offsetZ, double hitHeight, string label = null)
            => new RaySample(offsetX, offsetZ, hitHeight, false, label);

        public static RaySample Miss(double offsetX, double offsetZ)
            => new RaySample(offsetX, offsetZ, double.NaN, false, "");

        public static RaySample Own(double offsetX, double offsetZ, double hitHeight, string label = null)
            => new RaySample(offsetX, offsetZ, hitHeight, true, label);
    }

    /// <summary>
    /// The game's own height readings above the vessel (metres, same convention as a ray hit), each NaN when
    /// unavailable: <c>AltitudeFromScenery</c>, <c>AltitudeFromSurface</c> and the existing ground reading.
    /// </summary>
    public sealed class SurfaceReadings
    {
        public readonly double Scenery;
        public readonly double Surface;
        public readonly double Ground;

        public SurfaceReadings(double scenery = double.NaN, double surface = double.NaN, double ground = double.NaN)
        {
            Scenery = scenery;
            Surface = surface;
            Ground = ground;
        }

        public static readonly SurfaceReadings None = new SurfaceReadings();
    }

    /// <summary>
    /// Thresholds of the probe. A zero or invalid value (including <c>default</c>) falls back to the default.
    /// </summary>
    public readonly struct SurfaceProbeParams
    {
        public const double DefaultFootprintRadius = 4.0;
        public const int DefaultMinValidRays = 3;
        public const double DefaultDisagreementTolerance = 5.0;
        public const double DefaultDeckStep = 1.0;

        public readonly double FootprintRadius;
        public readonly int MinValidRays;
        public readonly double DisagreementTolerance;
        public readonly double DeckStep;

        public SurfaceProbeParams(double footprintRadius = DefaultFootprintRadius, int minValidRays = DefaultMinValidRays,
            double disagreementTolerance = DefaultDisagreementTolerance, double deckStep = DefaultDeckStep)
        {
            FootprintRadius = footprintRadius;
            MinValidRays = minValidRays;
            DisagreementTolerance = disagreementTolerance;
            DeckStep = deckStep;
        }

        public static SurfaceProbeParams Default => new SurfaceProbeParams();

        internal double Radius => SurfaceProbe.IsFinite(FootprintRadius) && FootprintRadius > 0 ? FootprintRadius : DefaultFootprintRadius;
        internal int MinRays => MinValidRays >= 1 ? MinValidRays : DefaultMinValidRays;
        internal double Tolerance => SurfaceProbe.IsFinite(DisagreementTolerance) && DisagreementTolerance > 0 ? DisagreementTolerance : DefaultDisagreementTolerance;
        internal double Step => SurfaceProbe.IsFinite(DeckStep) && DeckStep > 0 ? DeckStep : DefaultDeckStep;
    }

    /// <summary>What the probe decided. <see cref="Height"/> is NaN (and <see cref="HasSurface"/> false) when nothing could be read.</summary>
    public sealed class SurfaceResult
    {
        /// <summary>Metres from the vessel reference down to the surface to flare to; NaN when unknown.</summary>
        public double Height { get; }
        public bool HasSurface => SurfaceProbe.IsFinite(Height);
        public SurfaceSource Source { get; }
        public SurfaceConfidence Confidence { get; }
        /// <summary>True when the rays alone gave the answer; false when it came from the game's readings.</summary>
        public bool FromRays => Source == SurfaceSource.Rays;
        /// <summary>True when the game reading it was compared with differs from the rays by more than the tolerance.</summary>
        public bool Disagrees { get; }
        /// <summary>Absolute difference between the rays and the game reading, NaN when none was compared.</summary>
        public double Disagreement { get; }
        /// <summary>Hits differ by more than the deck step across the footprint (deck edge, building, uneven ground).</summary>
        public bool DeckLike { get; }
        /// <summary>Highest minus lowest valid hit (0 with fewer than two valid rays).</summary>
        public double Spread { get; }
        /// <summary>Height of the highest valid ray hit, NaN with none (kept even when a game reading was used).</summary>
        public double RayTopHeight { get; }
        /// <summary>Label of the highest valid ray hit ("" when none or unlabeled).</summary>
        public string TopLabel { get; }
        public int ValidRays { get; }
        public int OwnRays { get; }
        public int MissedRays { get; }
        /// <summary>Rays outside the footprint, with a bad offset, or with a negative hit height.</summary>
        public int IgnoredRays { get; }
        /// <summary>One short English line for the log.</summary>
        public string Reason { get; }

        internal SurfaceResult(double height, SurfaceSource source, SurfaceConfidence confidence, bool disagrees,
            double disagreement, bool deckLike, double spread, double rayTop, string topLabel,
            int valid, int own, int missed, int ignored, string reason)
        {
            Height = height;
            Source = source;
            Confidence = confidence;
            Disagrees = disagrees;
            Disagreement = disagreement;
            DeckLike = deckLike;
            Spread = spread;
            RayTopHeight = rayTop;
            TopLabel = topLabel ?? "";
            ValidRays = valid;
            OwnRays = own;
            MissedRays = missed;
            IgnoredRays = ignored;
            Reason = reason ?? "";
        }

        public override string ToString() => Reason;
    }

    /// <summary>
    /// Turns several downward readings into the one surface the vessel flares to (user's demand, 2026-12-11: the
    /// ground, a building or a barge below, never a coordinate altitude). Pure; never throws; NaN and infinite
    /// readings are ignored.
    /// <para>
    /// Rule: own hits, misses, rays outside the footprint and nonsense (negative) hits are ignored; the surface is
    /// the HIGHEST valid hit (smallest distance), because it is what a leg touches first (a barge deck beside open sea
    /// wins over the sea). With fewer valid rays than <see cref="SurfaceProbeParams.MinValidRays"/> the game's
    /// readings stand in, in the order scenery, surface, ground; if none exists and at least one ray is valid, those
    /// sparse rays are used at Low confidence.
    /// </para>
    /// </summary>
    public static class SurfaceProbe
    {
        const double EdgeEpsilon = 1e-9;

        internal static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        public static SurfaceResult Evaluate(IReadOnlyList<RaySample> rays, SurfaceReadings readings, SurfaceProbeParams settings)
        {
            double radius = settings.Radius;
            int minRays = settings.MinRays;
            double tolerance = settings.Tolerance;
            double step = settings.Step;

            int valid = 0, own = 0, missed = 0, ignored = 0;
            double top = double.NaN, bottom = double.NaN;
            string topLabel = "";

            if (rays != null)
            {
                for (int i = 0; i < rays.Count; i++)
                {
                    RaySample r = rays[i];
                    if (!IsFinite(r.OffsetX) || !IsFinite(r.OffsetZ)) { ignored++; continue; }
                    double lateral = Math.Sqrt(r.OffsetX * r.OffsetX + r.OffsetZ * r.OffsetZ);
                    if (lateral > radius + EdgeEpsilon) { ignored++; continue; }
                    if (r.IsOwn) { own++; continue; }
                    if (!IsFinite(r.HitHeight)) { missed++; continue; }
                    if (r.HitHeight < 0) { ignored++; continue; }
                    valid++;
                    if (double.IsNaN(top) || r.HitHeight < top) { top = r.HitHeight; topLabel = r.Label ?? ""; }
                    if (double.IsNaN(bottom) || r.HitHeight > bottom) bottom = r.HitHeight;
                }
            }

            double spread = valid >= 2 ? bottom - top : 0;
            bool deckLike = valid >= 2 && spread > step;

            // The game's readings, in the fallback order.
            SurfaceReadings g = readings ?? SurfaceReadings.None;
            double gameHeight = double.NaN;
            SurfaceSource gameSource = SurfaceSource.None;
            if (IsFinite(g.Scenery)) { gameHeight = g.Scenery; gameSource = SurfaceSource.Scenery; }
            else if (IsFinite(g.Surface)) { gameHeight = g.Surface; gameSource = SurfaceSource.Surface; }
            else if (IsFinite(g.Ground)) { gameHeight = g.Ground; gameSource = SurfaceSource.Ground; }

            // The reading the rays are compared with: scenery, else surface (the ground reading is relief only, a
            // deck would always "disagree" with it).
            double compareTo = IsFinite(g.Scenery) ? g.Scenery : IsFinite(g.Surface) ? g.Surface : double.NaN;
            string compareName = IsFinite(g.Scenery) ? "scenery" : "surface";

            var text = new StringBuilder();
            text.Append("rays: ").Append(valid).Append(" valid");
            text.Append(" (").Append(own).Append(" own, ").Append(missed).Append(" no hit");
            if (ignored > 0) text.Append(", ").Append(ignored).Append(" ignored");
            text.Append(')');

            if (valid >= minRays)
            {
                double disagreement = double.NaN;
                bool disagrees = false;
                if (IsFinite(compareTo))
                {
                    disagreement = Math.Abs(top - compareTo);
                    disagrees = disagreement > tolerance;
                }

                int level = (int)SurfaceConfidence.High;
                if (deckLike) level--;
                if (disagrees) level--;
                if (level < (int)SurfaceConfidence.Low) level = (int)SurfaceConfidence.Low;

                text.Append("; flare to the highest hit ").Append(F(top)).Append(" m");
                if (topLabel.Length > 0) text.Append(" ('").Append(topLabel).Append("')");
                if (deckLike) text.Append("; hits differ by ").Append(F(spread)).Append(" m across the footprint (deck-like)");
                if (disagrees)
                    text.Append("; game ").Append(compareName).Append(" reading ").Append(F(compareTo)).Append(" m differs by ")
                        .Append(F(disagreement)).Append(" m (tolerance ").Append(F(tolerance)).Append(" m)");

                return new SurfaceResult(top, SurfaceSource.Rays, (SurfaceConfidence)level, disagrees, disagreement,
                    deckLike, spread, top, topLabel, valid, own, missed, ignored, text.ToString());
            }

            // Too few valid rays.
            text.Append("; too few valid rays (").Append(valid).Append(" < ").Append(minRays).Append(')');

            if (gameSource != SurfaceSource.None)
            {
                double disagreement = double.NaN;
                bool disagrees = false;
                if (valid > 0)
                {
                    disagreement = Math.Abs(top - gameHeight);
                    disagrees = disagreement > tolerance;
                }

                SurfaceConfidence confidence = gameSource == SurfaceSource.Ground ? SurfaceConfidence.Low : SurfaceConfidence.Medium;
                if (disagrees) confidence = SurfaceConfidence.Low;

                text.Append(": using the game ").Append(gameSource.ToString().ToLowerInvariant()).Append(" reading ")
                    .Append(F(gameHeight)).Append(" m");
                if (disagrees)
                    text.Append("; the sparse rays see ").Append(F(top)).Append(" m, ").Append(F(disagreement))
                        .Append(" m off (tolerance ").Append(F(tolerance)).Append(" m)");

                return new SurfaceResult(gameHeight, gameSource, confidence, disagrees, disagreement,
                    deckLike, spread, top, topLabel, valid, own, missed, ignored, text.ToString());
            }

            if (valid > 0)
            {
                text.Append(": no game reading, using the sparse rays, highest hit ").Append(F(top)).Append(" m");
                return new SurfaceResult(top, SurfaceSource.Rays, SurfaceConfidence.Low, false, double.NaN,
                    deckLike, spread, top, topLabel, valid, own, missed, ignored, text.ToString());
            }

            text.Append(": no game reading either, no surface");
            return new SurfaceResult(double.NaN, SurfaceSource.None, SurfaceConfidence.None, false, double.NaN,
                false, 0, double.NaN, "", valid, own, missed, ignored, text.ToString());
        }

        public static SurfaceResult Evaluate(IReadOnlyList<RaySample> rays, SurfaceReadings readings)
            => Evaluate(rays, readings, SurfaceProbeParams.Default);
    }
}
