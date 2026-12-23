// FastMath.cs — IEEE 754 bit-manipulation fast log/exp for per-sample hot paths.
// Same corrected functions as Pedal Comp v1.4 (see PedalComp §5). Kept here as a local copy rather than referenced
// from Pedal Comp because each managed machine is its own deployable unit and
// shares no runtime assemblies (per the v1 design decision to copy DSP rather
// than extract).
//
// Up to v1.3 the polynomials were not exact at the ends of their range: LinToDb
// jumped by 1.76 dB just below every power of two (every 6 dB of level), and
// DbToLin stepped by 0.048 dB at every integer boundary. The gain follows
// LinToDb(envelope) directly, so each jump could be heard as a tick. These
// cubics are exact at both ends, so the results are continuous.

using System;

namespace PedalMComp
{
    internal static class FastMath
    {
        // 20 * Log10(lin) — within about 0.01 dB, continuous across powers of two.
        // Returns -120 dB for inputs at or below 1e-9 (silence floor).
        public static float LinToDb(float lin)
        {
            if (lin <= 1e-9f) return -120f;
            int   bits = BitConverter.SingleToInt32Bits(lin);
            float exp  = (bits >> 23) - 127f;
            float mant = BitConverter.Int32BitsToSingle((bits & 0x007FFFFF) | 0x3F800000) - 1f;
            // log2(1+m) on [0,1): p(0)=0, p(1)=1
            float log2 = exp + mant * (1.420865f + mant * (-0.577251f + mant * 0.156386f));
            return log2 * 6.02059f;     // log2 → dB: × (20 / log₂10)
        }

        // Pow(10, db / 20) — within about 0.002 dB for db in [-120, +24],
        // continuous at integer boundaries.
        // Out-of-range inputs are clamped via the exponent saturation.
        public static float DbToLin(float db)
        {
            float x  = db * 0.16609640f;   // db × log₂(10) / 20
            float xi = MathF.Floor(x);
            float xf = x - xi;
            // 2^xf on [0,1): p(0)=1, p(1)=2
            float p  = 1f + xf * (0.695928f + xf * (0.224946f + xf * 0.079125f));
            int   e  = Math.Clamp((int)xi + 127, 1, 254);
            return BitConverter.Int32BitsToSingle(e << 23) * p;
        }
    }
}
