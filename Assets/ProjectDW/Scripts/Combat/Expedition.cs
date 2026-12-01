using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    public enum MapId { MistForest, Snowfield, Village }

    public sealed class MapDefinition
    {
        public MapId Id { get; }
        public string Name { get; }
        public string Scene { get; }
        public string Description { get; }
        public string Minion { get; }
        public string Boss { get; }
        internal MapDefinition(MapId id, string name, string scene, string description, string minion, string boss)
        { Id=id; Name=name; Scene=scene; Description=description; Minion=minion; Boss=boss; }
    }

    public static class Expeditions
    {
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
        internal EnemyEffectState(EnemyState enemy)
        { PaintLayers=new List<PaintLayer>(enemy.PaintLayers).AsReadOnly(); Burn=enemy.Burn; BurnTurns=enemy.BurnTurns; ExposureBonus=enemy.ExposureBonus; DamageReduction=enemy.DamageReduction; Stopped=enemy.Stopped; }
        internal void ApplyTo(EnemyState enemy)
        { if(PaintLayers!=null) enemy.SetPaintLayers(PaintLayers); enemy.Burn=Burn; enemy.BurnTurns=BurnTurns; enemy.ExposureBonus=ExposureBonus; enemy.DamageReduction=DamageReduction; enemy.Stopped=Stopped; }
    }

    public sealed class EnemyState
    {
        public string Name { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        readonly List<PaintLayer> paintLayers = new List<PaintLayer>();
        public IReadOnlyList<PaintLayer> PaintLayers => paintLayers.AsReadOnly();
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
        public bool Alive => Health > 0;
        internal EnemyState(string name,int health,bool boss)
        { Name=name; MaxHealth=health; Health=health; IsBoss=boss; }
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
