using System;
using ProjectDW.Presentation;
using UnityEditor;

namespace ProjectDW.Editor
{
    public static class HealthDamageTrailTests
    {
        [MenuItem("ProjectDW/Run Health Damage Trail Tests")]
        public static string RunAll()
        {
            int passed=0;
            void Check(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); passed++; }
            bool Near(double a,double b) => Math.Abs(a-b)<.000001;
            var trail=new HealthDamageTrail(); trail.SetHealth(60,100);
            Check(Near(trail.CurrentFraction,.6) && !trail.HasTrail,"first display has no phantom damage");
            trail.SetHealth(100,100); trail.SetHealth(60,100);
            Check(Near(trail.CurrentFraction,.6) && Near(trail.TrailingFraction,1),"real health changes immediately; only lost segment remains");
            trail.Advance(.05); Check(Near(trail.TrailingFraction,1),"initial damage is briefly held");
            trail.SetHealth(60,100); trail.Advance(.05);
            Check(Near(trail.TrailingFraction,1),"unrelated refresh does not restart the hold");
            trail.Advance(.01); Check(trail.TrailingFraction<1 && trail.TrailingFraction>.6,"trail begins smoothly after hold");
            double previous=trail.TrailingFraction;
            for(int i=0;i<180;i++)
            {
                trail.Advance(1d/60);
                Check(trail.TrailingFraction<=previous && trail.TrailingFraction>=trail.CurrentFraction,"trail shrinks monotonically without overshoot");
                previous=trail.TrailingFraction;
            }
            Check(!trail.HasTrail && Near(trail.TrailingFraction,.6),"trail settles exactly at current health");
            trail.SetHealth(30,100); trail.Advance(.2); previous=trail.TrailingFraction;
            trail.SetHealth(10,100);
            Check(Near(trail.TrailingFraction,previous),"another hit does not jump the trailing end backward");
            trail.Advance(.01);
            Check(trail.TrailingFraction<previous,"another hit keeps moving instead of adding a new hold");
            trail.SetHealth(25,100);
            Check(Near(trail.TrailingFraction,.25) && !trail.HasTrail,"healing clears stale damage");
            trail.SetHealth(0,100); trail.Advance(4);
            Check(!trail.HasTrail && Near(trail.CurrentFraction,0),"lethal damage settles without a negative fraction");
            trail.Clear(); trail.SetHealth(40,100);
            Check(!trail.HasTrail && Near(trail.TrailingFraction,.4),"new encounter/painter does not inherit a trail");
            trail.SetHealth(10,100); previous=trail.TrailingFraction;
            trail.Advance(0); trail.Advance(-1); trail.Advance(double.NaN); trail.Advance(double.PositiveInfinity);
            Check(Near(trail.TrailingFraction,previous),"paused/invalid deltas do not advance the trail");
            var low=new HealthDamageTrail(); var high=new HealthDamageTrail();
            low.SetHealth(100,100); high.SetHealth(100,100); low.SetHealth(60,100); high.SetHealth(60,100);
            for(int i=0;i<12;i++) low.Advance(1d/30);
            for(int i=0;i<48;i++) high.Advance(1d/120);
            Check(Near(low.TrailingFraction,high.TrailingFraction),"same elapsed time matches at 30 and 120 updates per second");
            trail.Clear(); trail.SetHealth(3,0);
            Check(Near(trail.CurrentFraction,0) && !trail.HasTrail,"zero maximum is safe");
            trail.SetHealth(120,100); Check(Near(trail.CurrentFraction,1),"overheal stays within the health range");
            return $"PASS: {passed} health trail assertions; hold, smooth convergence, retargeting, healing, pause, reset and frame-rate independence.";
        }
    }
}
