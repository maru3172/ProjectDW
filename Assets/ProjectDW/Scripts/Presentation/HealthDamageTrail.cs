using System;

namespace ProjectDW.Presentation
{
    // Presentation only: current health stays authoritative; only the lost segment trails.
    public sealed class HealthDamageTrail
    {
        public const double HoldSeconds = .10;
        public const double SmoothSeconds = .18;
        const double SnapThreshold = .0005;
        bool initialized;
        double holdRemaining, velocity;
        public double CurrentFraction { get; private set; }
        public double TrailingFraction { get; private set; }
        public bool HasTrail => TrailingFraction > CurrentFraction;

        public void Clear()
        {
            initialized=false; CurrentFraction=TrailingFraction=0;
            holdRemaining=velocity=0;
        }

        public void SetHealth(int health,int maximum)
        {
            double fraction=maximum>0 ? Math.Max(0,Math.Min(1,health/(double)maximum)) : 0;
            if(!initialized || fraction>CurrentFraction)
            {
                initialized=true; CurrentFraction=TrailingFraction=fraction;
                holdRemaining=velocity=0;
                return;
            }
            if(fraction>=CurrentFraction) return;
            // Retarget an active trail without jumping its end or restarting its velocity/hold.
            if(!HasTrail) { holdRemaining=HoldSeconds; velocity=0; }
            CurrentFraction=fraction;
        }

        public bool Advance(double seconds)
        {
            if(!HasTrail || seconds<=0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return false;
            double held=Math.Min(holdRemaining,seconds);
            holdRemaining-=held; seconds-=held;
            if(seconds<=0) return false;
            double previous=TrailingFraction;
            // Exact critically damped motion is stable across frame rates and large time steps.
            double omega=2/SmoothSeconds;
            double offset=TrailingFraction-CurrentFraction;
            double step=(velocity+omega*offset)*seconds;
            double decay=Math.Exp(-omega*seconds);
            velocity=(velocity-omega*step)*decay;
            TrailingFraction=Math.Min(previous,Math.Max(CurrentFraction,CurrentFraction+(offset+step)*decay));
            if(TrailingFraction-CurrentFraction<=SnapThreshold)
            { TrailingFraction=CurrentFraction; velocity=0; }
            return TrailingFraction!=previous;
        }
    }
}
