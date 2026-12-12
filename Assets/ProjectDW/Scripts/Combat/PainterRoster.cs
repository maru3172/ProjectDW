using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    public enum PainterAttackMotion { Heavy, Cross, Rapid, Sweep, Thrust }
    public enum PainterPassive { Ember, Overflow, Afterglow, Reservoir, Ward, Chorus, DeepBlue, Undertow, Ripple, Tender, Prism, Encore, Kindle, Cinder, Sprout, Canopy, Engrave, Alchemy }
    public sealed class PainterDefinition
    {
        public int Id { get; }
        public string Name { get; }
        public Pigment Color { get; }
        public string Role { get; }
        public string PassiveName { get; }
        public string PassiveDescription { get; }
        public string SkillName { get; }
        public int SkillCost => 50;
        public PainterAttackMotion AttackMotion { get; }
        public int AttackHits { get; }
        public double AttackContactSeconds => AttackMotion==PainterAttackMotion.Heavy ? 1.06 : AttackMotion==PainterAttackMotion.Thrust ? .82 : AttackMotion==PainterAttackMotion.Rapid ? .78 : AttackMotion==PainterAttackMotion.Sweep ? .98 : .88;
        // Follow-up hits keep one steady beat, measured from the previous contact (hit-stop included).
        public double FollowupContactSeconds(int part) => AttackMotion==PainterAttackMotion.Rapid ? .50 : .56;
        public PainterPassive Passive { get; }
        public bool AreaSkill => Passive==PainterPassive.Overflow || Passive==PainterPassive.Undertow;
        public string SkillDescription
        {
            get
            {
                switch(Passive)
                {
                    case PainterPassive.Ember: return "단일 강타 +12 피해 · 빨강 45%";
                    case PainterPassive.Overflow: return "전체 폭발 · 주변 적 빨강 25% 번짐";
                    case PainterPassive.Afterglow: return "단일 강타 +6 · 다른 생존 아군 충전 +12";
                    case PainterPassive.Reservoir: return "단일 농도 60% · 포화 가속";
                    case PainterPassive.Ward: return "단일 타격 · 모든 생존 아군 보호막 +8";
                    case PainterPassive.Chorus: return "단일 타격 · 다른 생존 아군 충전 +20";
                    case PainterPassive.DeepBlue: return "단일 타격 · 대상의 다음 공격 완전 억제";
                    case PainterPassive.Undertow: return "전체 파동 · 주변 적 파랑 15% · 다음 피해 3 감소";
                    case PainterPassive.Ripple: return "단일 약점 · 다음 타격 피해 +10";
                    case PainterPassive.Tender: return "단일 타격 · 모든 생존 아군 체력 +6";
                    case PainterPassive.Prism: return "단일 완전 관통 · 다음 타격 피해 +8";
                    case PainterPassive.Kindle: return "단일 타격 · 잔불 6 / 2회";
                    case PainterPassive.Cinder: return "단일 타격 · 잔불 피해 즉시 1회 발동";
                    case PainterPassive.Sprout: return "단일 흡수 · 자신 체력 +8 / 보호막 +5";
                    case PainterPassive.Canopy: return "단일 타격 · 모든 생존 아군 보호막 +5";
                    case PainterPassive.Engrave: return "단일 각인 · 다음 타격 피해 +14";
                    case PainterPassive.Alchemy: return "단일 타격 · 보라 35% 잔색을 남김";
                    default: return "단일 타격 · 자신 체력 +5 · 충전 25 회수";
                }
            }
        }
        internal PainterDefinition(int id,string name,Pigment color,string role,string passiveName,string description,string skill,PainterPassive passive,PainterAttackMotion motion,int hits)
        { Id=id; Name=name; Color=color; Role=role; PassiveName=passiveName; PassiveDescription=description; SkillName=skill; Passive=passive; AttackMotion=motion; AttackHits=hits; }
    }
    public static class PainterRoster
    {
        public const int PartySize = 4;
        // Read-only definitions survive Play Mode transitions without being cleared.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<PainterDefinition> All = Array.AsReadOnly(new[]
        {
            new PainterDefinition(0,"루비",Pigment.Red,"혼색 강타","불씨","혼색 반응 피해 +4","홍련 붓끝",PainterPassive.Ember,PainterAttackMotion.Heavy,1),
            new PainterDefinition(1,"단비",Pigment.Red,"광역 번짐","넘치는 열정","반응의 주변 피해 +5 · 번짐 농도 +10%","노을 대폭발",PainterPassive.Overflow,PainterAttackMotion.Sweep,2),
            new PainterDefinition(2,"로제",Pigment.Red,"연쇄 충전","잔불 릴레이","반응 시 다른 생존 아군 충전 +8","장미 유성",PainterPassive.Afterglow,PainterAttackMotion.Rapid,3),
            new PainterDefinition(3,"노아",Pigment.Yellow,"누적 충전","물감 저수지","이미 같은 색인 적에게 농도 +15%","황금 덧칠",PainterPassive.Reservoir,PainterAttackMotion.Cross,2),
            new PainterDefinition(4,"유나",Pigment.Yellow,"전체 보호","빛의 장막","반응 시 모든 생존 아군 보호막 +3","햇살 우산",PainterPassive.Ward,PainterAttackMotion.Thrust,1),
            new PainterDefinition(5,"라온",Pigment.Yellow,"정밀 충전","빛의 박자","Perfect 시 모든 생존 아군 충전 +5","별빛 합주",PainterPassive.Chorus,PainterAttackMotion.Rapid,3),
            new PainterDefinition(6,"미루",Pigment.Blue,"농도 장인","깊은 파랑","타이밍 성공 시 농도 +10%","심해 파동",PainterPassive.DeepBlue,PainterAttackMotion.Sweep,2),
            new PainterDefinition(7,"해온",Pigment.Blue,"제어 번짐","밀물","반응 시 대상의 다음 피해 3 감소","밀물 소용돌이",PainterPassive.Undertow,PainterAttackMotion.Cross,2),
            new PainterDefinition(8,"이안",Pigment.Blue,"밑그림 장인","첫 물결","빈 적에게 파랑을 칠하면 농도 +15%","번개 세필",PainterPassive.Ripple,PainterAttackMotion.Thrust,3),
            new PainterDefinition(9,"소이",Pigment.White,"전체 회복","따뜻한 여백","반응 시 모든 생존 아군 체력 +2","하얀 꽃비",PainterPassive.Tender,PainterAttackMotion.Heavy,1),
            new PainterDefinition(10,"루나",Pigment.White,"혼색 충전","프리즘","혼색 시 자신의 충전 +15","달빛 스펙트럼",PainterPassive.Prism,PainterAttackMotion.Cross,2),
            new PainterDefinition(11,"모네",Pigment.White,"연속 스킬","앙코르","스킬 사용 후 자신의 충전 25 회수","캔버스 오로라",PainterPassive.Encore,PainterAttackMotion.Rapid,3),
            new PainterDefinition(12,"호박",Pigment.Orange,"잔불 축적","오래 타는 물감","주황 반응의 잔불 피해 +2","타오르는 서명",PainterPassive.Kindle,PainterAttackMotion.Heavy,1),
            new PainterDefinition(13,"타래",Pigment.Orange,"잔불 회수","재의 순환","잔불이 있는 적을 때리면 충전 +10","재빛 붓질",PainterPassive.Cinder,PainterAttackMotion.Cross,2),
            new PainterDefinition(14,"새봄",Pigment.Green,"흡수 회복","새싹","반응 시 자신 체력 +3","새싹의 포옹",PainterPassive.Sprout,PainterAttackMotion.Thrust,2),
            new PainterDefinition(15,"수풀",Pigment.Green,"축적 방어","숲의 지붕","같은 색 누적 시 모든 생존 아군 보호막 +1","녹음의 장막",PainterPassive.Canopy,PainterAttackMotion.Sweep,1),
            new PainterDefinition(16,"자운",Pigment.Purple,"약점 각인","깊은 균열","반응의 다음 타격 약점 +4","균열의 이름",PainterPassive.Engrave,PainterAttackMotion.Thrust,1),
            new PainterDefinition(17,"비올",Pigment.Purple,"잔색 설계","마르지 않는 색","혼색 후 자신의 색 10%를 남김","보랏빛 밑칠",PainterPassive.Alchemy,PainterAttackMotion.Rapid,3)
        });
        public static bool Valid(int id) => id>=0 && id<All.Count;
        public static PainterDefinition Get(int id) => All[id];
        public static int DefaultId(Pigment color) => color<=Pigment.White ? (int)color*3 : color==Pigment.Orange ? 12 : color==Pigment.Green ? 14 : 16;
    }
    public sealed class AllyImpact
    {
        public int PainterIndex { get; }
        public int Healing { get; }
        public int Shield { get; }
        public int Charge { get; }
        internal AllyImpact(int index,int healing,int shield,int charge) { PainterIndex=index; Healing=healing; Shield=shield; Charge=charge; }
    }
    public sealed class SplashImpact
    {
        public EnemyEffectState? Effects { get; }
        public int TargetIndex { get; }
        public int Damage { get; }
        public MixReaction Reaction { get; }
        internal SplashImpact(int targetIndex,int damage,MixReaction reaction,EnemyEffectState? effects=null)
        { Effects=effects; TargetIndex=targetIndex; Damage=damage; Reaction=reaction; }
    }
}
