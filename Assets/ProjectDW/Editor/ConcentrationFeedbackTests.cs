using System;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using UnityEditor;
using UnityEngine;

namespace ProjectDW.Editor
{
    public static class ConcentrationFeedbackTests
    {
        [MenuItem("ProjectDW/Run Concentration Feedback Tests")]
        public static string RunAll()
        {
            int checks=0;
            void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);checks++;}
            ReactionFeedbackProfile Profile(Pigment a,double share,Pigment b)=>new ReactionFeedbackProfile(CombatModel.EvaluateReaction(a,share,b,100-share));
            foreach(var recipe in CombatModel.Recipes)
            {
                var balanced=Profile(recipe.First,50,recipe.Second);
                foreach(int share in new[]{1,10,25,50,75,90,99})
                {
                    var reaction=CombatModel.EvaluateReaction(recipe.First,share,recipe.Second,100-share);
                    var profile=new ReactionFeedbackProfile(reaction);
                    Check(Math.Abs(profile.BaseShare-share/100f)<.0001,"visual pigment share matches the consumed recipe ratio");
                    Check(reaction.Fullness==1,"full-gauge chain normalization is preserved");
                    Check(profile.Scale>=.45f && profile.Scale<=1.95f && !float.IsNaN(profile.Scale),"burst size stays bounded and finite");
                    Check(profile.Life>=.3f && profile.Life<=.8f && profile.Sound>0 && profile.Sound<=1,"events remain brief with bounded audio");
                    Check(profile.Droplets>=12 && profile.Droplets<=38,"paint amount remains within the event mesh budget");
                    if(share!=50)
                    {
                        Check(profile.Scale>balanced.Scale && profile.Density>balanced.Density && profile.Depth>balanced.Depth,"concentrated pigment reads larger, thicker and deeper than a dispersed blend");
                        Check(profile.Recoil>=balanced.Recoil,"concentrated effects retain at least the balanced blend hurt strength");
                    }
                    foreach(var color in new[]{recipe.First,recipe.Second})
                    {
                        var pure=Profile(color,50,color);
                        Check(pure.Pure && pure.Scale>profile.Scale && pure.Density>profile.Density && pure.Droplets>profile.Droplets,"a single saturated pigment is visibly more concentrated than any mixed ratio");
                    }
                }
            }
            var red=CombatModel.EvaluateReaction(Pigment.Red,90,Pigment.Blue,10);
            var blue=CombatModel.EvaluateReaction(Pigment.Red,10,Pigment.Blue,90);
            Check(red.Damage>blue.Damage,"red-rich blends retain their actual damage advantage");
            Check(blue.GuardPenetration>red.GuardPenetration,"blue-rich blends retain their actual penetration advantage");
            var white=CombatModel.EvaluateReaction(Pigment.Red,10,Pigment.White,90);
            var faintWhite=CombatModel.EvaluateReaction(Pigment.Red,90,Pigment.White,10);
            Check(white.Healing>faintWhite.Healing,"white share changes real healing");
            var yellow=CombatModel.EvaluateReaction(Pigment.Yellow,90,Pigment.White,10);
            var faintYellow=CombatModel.EvaluateReaction(Pigment.Yellow,10,Pigment.White,90);
            Check(yellow.Shield>faintYellow.Shield,"yellow share changes real shielding");
            Check(ReactionFeedbackProfile.SupportScale(2,false)<ReactionFeedbackProfile.SupportScale(16,false),"larger delivered support amounts create larger support splashes");
            Check(CombatModel.EvaluateReaction(Pigment.Red,40,Pigment.Blue,40)==null,"the visual feature does not trigger effects below a full gauge");
            var model=new CombatModel();Check(model.SetParty(new[]{3,0,6,9}) && model.StartBattle(),"prepare yellow delivery into red and blue");
            float Distance(Color a,Color b)=>Vector3.Distance(new Vector3(a.r,a.g,a.b),new Vector3(b.r,b.g,b.b));
            Check(Distance(Palette.MixPigments(Pigment.Red,.5f,Pigment.Yellow),Palette.PigmentColor(Pigment.Orange))<.0001,"red and yellow actually produce orange");
            Check(Distance(Palette.MixPigments(Pigment.Yellow,.5f,Pigment.Blue),Palette.PigmentColor(Pigment.Green))<.0001,"yellow and blue actually produce green");
            Check(Distance(Palette.MixPigments(Pigment.Red,.5f,Pigment.Blue),Palette.PigmentColor(Pigment.Purple))<.0001,"red and blue actually produce purple");
            foreach(var recipe in CombatModel.Recipes)foreach(float share in new[]{0f,.1f,.3f,.5f,.7f,.9f,1f})
            {
                var color=Palette.MixPigments(recipe.First,share,recipe.Second);
                Check(Distance(color,Palette.MixPigments(recipe.Second,1-share,recipe.First))<.0001,"reversing arrival order does not change the same mixture color");
                Check(color.r>=0 && color.r<=1 && color.g>=0 && color.g<=1 && color.b>=0 && color.b<=1,"mixture channels are bounded");
                if(share==0 || share==1)Check(Distance(color,Palette.PigmentColor(share==1 ? recipe.First : recipe.Second))<.0001,"a ratio endpoint matches its actual pigment");
            }
            var redDominant=Palette.MixPigments(Pigment.Red,.7f,Pigment.Blue);
            Check(Distance(redDominant,Palette.PigmentColor(Pigment.Red))<Distance(redDominant,Palette.PigmentColor(Pigment.Blue)),"70 percent red remains red-dominant in a purple blend");
            Color.RGBToHSV(new ReactionFeedbackProfile(red).Tint(Palette.ReactionColor(red)),out _,out float vividSaturation,out _);
            Color.RGBToHSV(Palette.ReactionColor(red),out _,out float baseSaturation,out _);
            Check(vividSaturation>baseSaturation,"reaction ink retains a clearer hue than the muted paper palette");
            typeof(EnemyState).GetProperty("Health").SetValue(model.Target,500);
            typeof(EnemyState).GetMethod("SetPaintLayers",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(model.Target,new object[]{new[]{new PaintLayer(Pigment.Red,40),new PaintLayer(Pigment.Blue,30)}});
            Check(model.SelectPainter(0),"choose the yellow painter");
            var preview=model.PreviewReactions();
            Check(preview.Count==2 && Math.Abs(preview[0].ContributionPercent-70)<.0001 && Math.Abs(preview[1].ContributionPercent-60)<.0001,"RB uses 40+30 percent and BY uses 30+30 percent of the same full gauge");
            Check(Math.Abs(preview[0].BaseRatio-4d/7)<.0001 && preview[1].BaseRatio==.5,"composition ratios remain independent of pair quantity");
            foreach(var reaction in preview)
            {
                var full=CombatModel.EvaluateReaction(reaction.BaseColor,reaction.BasePercent,reaction.FinishColor,reaction.FinishPercent);
                var partialProfile=new ReactionFeedbackProfile(reaction);var fullProfile=new ReactionFeedbackProfile(full);
                Check(reaction.Damage<full.Damage && partialProfile.Scale<fullProfile.Scale && partialProfile.Depth<fullProfile.Depth,"a small pair cannot copy the damage, size or ink depth of a complete two-color gauge");
            }
            Check(model.BeginTiming(),"begin the weighted full-gauge action");
            Check(model.TryResolve(TimingGrade.Good,out var result),"deliver the full gauge");
            Check(result.Steps.Count==2 && result.ConsumedPercent==100 && model.Target.PaintPercent==0,"two weighted pairs consume the gauge once without residue or premature activation");
            return $"PASS: {checks} concentration feedback assertions across 21 blends and 7 pure pigments; ratio, output, pure emphasis, bounds and support.";
        }
    }
}
