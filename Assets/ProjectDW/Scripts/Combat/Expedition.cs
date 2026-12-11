using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    public enum MapId { MistForest, Snowfield, Village }
    public enum EnemyTrait { None, BriarGuard, FrostArmor, BellKeeper }
    public enum EnemySpecies { Generic, MistSpitter, RootStump, ThornHopper, SnowMote, FrostTurret, IceRam, BellKeeper, AlleySlinger, RoofRunner, ForestBoss, SnowBoss, VillageBoss }

    public static class EnemyRoster
    {
        static readonly EnemySpecies[][] regions={new[]{EnemySpecies.MistSpitter,EnemySpecies.RootStump,EnemySpecies.ThornHopper},new[]{EnemySpecies.SnowMote,EnemySpecies.FrostTurret,EnemySpecies.IceRam},new[]{EnemySpecies.BellKeeper,EnemySpecies.AlleySlinger,EnemySpecies.RoofRunner}};
        static readonly string[] names={"잉크 방울","안개분사체","뿌리그루터기","가시도약충","서리솜방울","빙정포자","얼음뿔돌진수","경종지기","골목투척꾼","기왓장질주꾼","안개숲 잉크짐승","설원 서리뿔","마을 종탑지기"};
        public static EnemySpecies At(MapId map,int index,int count) => regions[(int)map][count==2 && index==1 ? 2 : index];
        public static EnemySpecies Boss(MapId map)=>(EnemySpecies)((int)EnemySpecies.ForestBoss+(int)map);
        public static string Name(EnemySpecies species)=>names[(int)species];
        public static string Lineup(MapId map,int count)
        {var list=new List<string>();for(int i=0;i<count;i++)list.Add(Name(At(map,i,count)));return string.Join(" · ",list);}
        public static EnemyIntent Intent(EnemySpecies species,int turn,int index)
        {
            int beat=turn%3;
            switch(species)
            {
                case EnemySpecies.MistSpitter:return new EnemyIntent(beat==2 ? "물감 씻기" : "잉크 튀기기",beat==2 ? "물감25% 지우기" : "원거리 안개 분사 · 막기",beat==2 ? 5 : 4,ranged:true,cleansesPaint:beat==2);
                case EnemySpecies.RootStump:return beat==0 ? new EnemyIntent("뿌리 웅크리기","껍질 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("뿌리 내리찍기","근거리 뿌리 타격 · 패링",8);
                case EnemySpecies.ThornHopper:return beat==1 ? new EnemyIntent("가시 세우기","가시 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("가시 도약","근거리 도약 · 패링",beat==0 ? 7 : 5,charge:true);
                case EnemySpecies.SnowMote:return new EnemyIntent(beat==2 ? "서리 씻기" : "서리 분사",beat==2 ? "물감25% 지우기" : "원거리 서리 방울 · 막기",beat==2 ? 5 : 4,ranged:true,cleansesPaint:beat==2);
                case EnemySpecies.FrostTurret:return beat==2 ? new EnemyIntent("빙정 재장전","얼음 포격 재장전 · 방어",0,guard:true) : new EnemyIntent("빙정 포격","원거리 빙정 포격 · 막기",6,ranged:true);
                case EnemySpecies.IceRam:return beat==1 ? new EnemyIntent("뿔 얼리기","뿔 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("얼음뿔 돌진","근거리 돌진 · 패링",beat==0 ? 7 : 9,charge:true);
                case EnemySpecies.BellKeeper:return new EnemyIntent("경종 울리기","지원자의 원거리 종소리 · 막기",2,ranged:true);
                case EnemySpecies.AlleySlinger:return new EnemyIntent(beat==2 ? "물감 털기" : "기왓장 투척",beat==2 ? "물감25% 지우기" : "원거리 투척 · 막기",5,ranged:true,cleansesPaint:beat==2);
                case EnemySpecies.RoofRunner:return beat==2 ? new EnemyIntent("지붕 조각","원거리 지붕 파편 · 막기",4,ranged:true) : new EnemyIntent("골목 질주","근거리 질주 · 패링",beat==0 ? 7 : 5,charge:true);
                default:bool charge=(turn+index)%3==1;return new EnemyIntent(charge ? "잉크 뛰어들기" : "잉크 튀기기",charge ? "근거리 7 피해 · 패링 / 반격" : "원거리 4 피해 · 막기",charge ? 7 : 4,charge:charge,ranged:!charge);
            }
        }
    }

    public sealed class MapDefinition
    {
        public MapId Id { get; }
        public string Name { get; }
        public string Scene { get; }
        public string Description { get; }
        public string Minion { get; }
        public string Boss { get; }
        public string Strategy => Id==MapId.MistForest ? "가시 반격 전조 · 100% 폭발로 해제" : Id==MapId.Snowfield ? "얼음 갑옷 · 정확 타격과 폭발로 돌파" : "경종 지원자 우선 처치 · 적 공격 +2 해제";
        internal MapDefinition(MapId id, string name, string scene, string description, string minion, string boss)
        { Id=id; Name=name; Scene=scene; Description=description; Minion=minion; Boss=boss; }
    }

    public static class Expeditions
    {
        // Read-only definitions survive Play Mode transitions without being cleared.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<MapDefinition> Maps = Array.AsReadOnly(new[]
        {
            new MapDefinition(MapId.MistForest, "안개숲", "PastelPrototype", "달빛과 안개가 감싼 숲", "안개 잉크풀", "안개숲 잉크짐승"),
            new MapDefinition(MapId.Snowfield, "설원", "PastelSnowfield", "눈 덮인 능선과 얼음 계곡", "서리 잉크방울", "설원 서리뿔"),
            new MapDefinition(MapId.Village, "마을", "PastelVillage", "잉크에 물든 마을 광장", "골목 잉크도깨비", "마을 종탑지기")
        });
        public static MapDefinition Get(MapId id) => Maps[(int)id];
        public static MapId FromScene(string scene)
        { foreach(var map in Maps) if(map.Scene==scene) return map.Id; return MapId.MistForest; }
        public static string ColorName(Pigment color) => new[] { "빨강", "노랑", "파랑", "흰색", "주황", "초록", "보라" }[(int)color];
        public static string PainterName(Pigment color) => PainterRoster.Get(PainterRoster.DefaultId(color)).Name;
    }

    public readonly struct PaintLayer
    {
        public Pigment Color { get; }
        public double Percent { get; }
        public PaintLayer(Pigment color,double percent) { Color=color; Percent=percent; }
    }

    public readonly struct EnemyEffectState
    {
        public IReadOnlyList<PaintLayer> PaintLayers { get; }
        public int Burn { get; }
        public int BurnTurns { get; }
        public int ExposureBonus { get; }
        public int DamageReduction { get; }
        public bool Stopped { get; }
        public bool CounterReady { get; }
        public int IceArmor { get; }
        internal EnemyEffectState(EnemyState enemy)
        { PaintLayers=new List<PaintLayer>(enemy.PaintLayers).AsReadOnly(); Burn=enemy.Burn; BurnTurns=enemy.BurnTurns; ExposureBonus=enemy.ExposureBonus; DamageReduction=enemy.DamageReduction; Stopped=enemy.Stopped; CounterReady=enemy.CounterReady; IceArmor=enemy.IceArmor; }
        internal void ApplyTo(EnemyState enemy)
        { if(PaintLayers!=null) enemy.SetPaintLayers(PaintLayers); enemy.Burn=Burn; enemy.BurnTurns=BurnTurns; enemy.ExposureBonus=ExposureBonus; enemy.DamageReduction=DamageReduction; enemy.Stopped=Stopped; enemy.CounterReady=CounterReady; enemy.IceArmor=IceArmor; }
    }

    public sealed class EnemyState
    {
        public string Name { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        readonly List<PaintLayer> paintLayers = new List<PaintLayer>();
        readonly IReadOnlyList<PaintLayer> paintLayersView;
        public IReadOnlyList<PaintLayer> PaintLayers => paintLayersView;
        public Pigment? Paint
        {
            get => paintLayers.Count>0 ? paintLayers[paintLayers.Count-1].Color : (Pigment?)null;
            internal set { double total=PaintPercent; paintLayers.Clear(); if(value.HasValue) paintLayers.Add(new PaintLayer(value.Value,total)); }
        }
        public double PaintPercent
        {
            get { double total=0; foreach(var layer in paintLayers) total+=layer.Percent; return total; }
            internal set { var color=Paint; paintLayers.Clear(); if(color.HasValue && value>0) paintLayers.Add(new PaintLayer(color.Value,value)); }
        }
        internal void SetPaintLayers(IEnumerable<PaintLayer> layers) { paintLayers.Clear(); paintLayers.AddRange(layers); }
        internal void WashPaint(double amount)
        {
            for(int i=0;i<paintLayers.Count && amount>0;)
            {
                var layer=paintLayers[i];double take=Math.Min(amount,layer.Percent);amount-=take;
                if(take>=layer.Percent)paintLayers.RemoveAt(i);else {paintLayers[i]=new PaintLayer(layer.Color,layer.Percent-take);i++;}
            }
        }
        internal void AddPaint(Pigment color,double percent)
        {
            if(percent<=0) return;
            int last=paintLayers.Count-1;
            if(last>=0 && paintLayers[last].Color==color) paintLayers[last]=new PaintLayer(color,paintLayers[last].Percent+percent);
            else paintLayers.Add(new PaintLayer(color,percent));
        }
        public int Burn { get; internal set; }
        public int BurnTurns { get; internal set; }
        public int ExposureBonus { get; internal set; }
        public bool Exposed => ExposureBonus > 0;
        public int DamageReduction { get; internal set; }
        public bool Stopped { get; internal set; }
        public bool IsBoss { get; }
        public EnemyTrait Trait { get; }
        public EnemySpecies Species { get; }
        public bool CounterReady { get; internal set; }
        public int IceArmor { get; internal set; }
        public bool Alive => Health > 0;
        internal EnemyState(string name,int health,bool boss,EnemyTrait trait=EnemyTrait.None,EnemySpecies species=EnemySpecies.Generic)
        { Name=name; MaxHealth=health; Health=health; IsBoss=boss; Trait=trait; Species=species; paintLayersView=paintLayers.AsReadOnly(); }
    }

    public sealed class PainterState
    {
        public const int MaxHealth = 24;
        public PainterDefinition Definition { get; }
        public Pigment Color => Definition.Color;
        public string Name => Definition.Name;
        public int Charge { get; internal set; }
        public bool SkillReady => Alive && Charge >= Definition.SkillCost;
        internal void GainCharge(int amount) { Charge=Math.Min(100,Charge+amount); }
        public int Health { get; internal set; } = MaxHealth;
        public int Shield { get; internal set; }
        public bool Alive => Health > 0;
        internal PainterState(int id) { Definition=PainterRoster.Get(id); }
    }
}
