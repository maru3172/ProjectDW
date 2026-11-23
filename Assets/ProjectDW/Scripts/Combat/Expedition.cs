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
        public static string ColorName(Pigment color) => new[] { "빨강", "노랑", "파랑", "흰색" }[(int)color];
        public static string PainterName(Pigment color) => new[] { "루비", "노아", "미루", "소이" }[(int)color];
    }

    public sealed class EnemyState
    {
        public string Name { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        public Pigment? Paint { get; internal set; }
        public double PaintPercent { get; internal set; }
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
        public Pigment Color { get; }
        public string Name => Expeditions.PainterName(Color);
        public int Health { get; internal set; } = MaxHealth;
        public int Shield { get; internal set; }
        public bool Alive => Health > 0;
        internal PainterState(Pigment color) { Color = color; }
    }
}
