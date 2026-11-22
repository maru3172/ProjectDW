// File: Assets/ProjectDW/Scripts/Combat/CombatModel.cs
// Target: Unity 6000.6.10f1 / Windows x64. Pure C#; no Unity or networking dependency.
using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    public enum Pigment { Red, Yellow, Blue, White }
    public enum BattlePhase { Setup, Choose, Timing, Resolving, Enemy, Won, Lost }
    public enum TimingGrade { Miss, Good, Perfect }

    public sealed class MixRecipe
    {
        public Pigment First { get; }
        public Pigment Second { get; }
        public string Name { get; }
        public string Move { get; }
        public string Description { get; }
        public int Damage { get; }
        public int Healing { get; }
        public int Shield { get; }
        public bool Pierces { get; }
        public bool StopsCharge { get; }
        internal MixRecipe(Pigment first, Pigment second, string name, string move,
            string description, int damage, int healing = 0, int shield = 0,
            bool pierces = false, bool stopsCharge = false)
        {
            First = first; Second = second; Name = name; Move = move;
            Description = description; Damage = damage; Healing = healing;
            Shield = shield; Pierces = pierces; StopsCharge = stopsCharge;
        }
        public bool Matches(Pigment a, Pigment b) =>
            (a == First && b == Second) || (a == Second && b == First);
    }

    public readonly struct EnemyIntent
    {
        public string Name { get; }
        public string Description { get; }
        public int Damage { get; }
        public bool Guard { get; }
        public bool Charge { get; }
        internal EnemyIntent(string name, string description, int damage, bool guard = false, bool charge = false)
        { Name = name; Description = description; Damage = damage; Guard = guard; Charge = charge; }
    }

    public readonly struct TurnResult
    {
        public MixRecipe Recipe { get; }
        public TimingGrade Grade { get; }
        public int Outgoing { get; }
        public int Incoming { get; }
        public int Healed { get; }
        public bool Stopped { get; }
        public bool BrokeGuard { get; }
        public TurnResult(MixRecipe recipe, TimingGrade grade, int outgoing, int incoming,
            int healed, bool stopped, bool brokeGuard)
        { Recipe = recipe; Grade = grade; Outgoing = outgoing; Incoming = incoming;
            Healed = healed; Stopped = stopped; BrokeGuard = brokeGuard; }
    }

    // The HTML prototype's numbers and deterministic intent order are deliberately preserved.
    public sealed class CombatModel
    {
        public const int MaxPlayerHealth = 36;
        public const int MaxEnemyHealth = 67;
        public const int CounterDamage = 6;
        public const double TargetSeconds = .90;
        public const double EnemyContactSeconds = .82;
        public const double PerfectWindow = .065;
        public const double GoodWindow = .120;
        public const double EndSeconds = TargetSeconds + GoodWindow;

        public static readonly IReadOnlyList<MixRecipe> Recipes = Array.AsReadOnly(new[]
        {
            new MixRecipe(Pigment.Red, Pigment.Yellow, "주황", "불씨 붓질", "17 피해 · 강한 공격", 17),
            new MixRecipe(Pigment.Yellow, Pigment.Blue, "초록", "덩굴선", "8 피해 · 돌진 저지", 8, stopsCharge:true),
            new MixRecipe(Pigment.Red, Pigment.Blue, "보라", "갈라진 선", "12 피해 · 방어 파괴 시 다음 공격 +5", 12, pierces:true),
            new MixRecipe(Pigment.Red, Pigment.White, "분홍", "꽃잎 번짐", "10 피해 · 체력 5 회복", 10, healing:5),
            new MixRecipe(Pigment.Yellow, Pigment.White, "크림", "빛의 여백", "10 피해 · 받는 피해 10 감소", 10, shield:10),
            new MixRecipe(Pigment.Blue, Pigment.White, "하늘", "물결 덧칠", "11 피해 · 방어 관통", 11, pierces:true)
        });
        static readonly EnemyIntent[] Intents =
        {
            new EnemyIntent("껍질 숨기", "받는 피해를 크게 줄입니다. 방어를 깨뜨려 보세요.", 0, guard:true),
            new EnemyIntent("잉크 돌진", "16 피해를 예고합니다. 초록 조합으로 저지할 수 있습니다.", 16, charge:true),
            new EnemyIntent("먹구름 고르기", "숨을 고르며 4 피해를 줍니다.", 4),
            new EnemyIntent("발톱 긋기", "날카로운 발톱으로 9 피해를 줍니다.", 9)
        };
        public static IReadOnlyList<EnemyIntent> EnemyIntents { get; } = Array.AsReadOnly(Intents);
        readonly List<Pigment> palette = new List<Pigment> { Pigment.Red, Pigment.Yellow, Pigment.Blue };
        readonly List<Pigment> selected = new List<Pigment>(2);
        readonly IReadOnlyList<Pigment> paletteView;
        readonly IReadOnlyList<Pigment> selectedView;
        int pendingEnemyDamage;
        bool enemyActionApplied;
        bool counterPending;
        bool stoppedEnemy;
        public IReadOnlyList<Pigment> Palette => paletteView;
        public IReadOnlyList<Pigment> Selected => selectedView;
        public BattlePhase Phase { get; private set; } = BattlePhase.Setup;
        public int PlayerHealth { get; private set; } = MaxPlayerHealth;
        public int EnemyHealth { get; private set; } = MaxEnemyHealth;
        public int Turn { get; private set; }
        public bool Exposed { get; private set; }
        public EnemyIntent Intent => Intents[Turn % Intents.Length];
        public bool Finished => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;
        public MixRecipe SelectedRecipe => selected.Count == 2 ? FindRecipe(selected[0], selected[1]) : null;
        public CombatModel() { paletteView = palette.AsReadOnly(); selectedView = selected.AsReadOnly(); }
        static bool Valid(Pigment pigment) => pigment >= Pigment.Red && pigment <= Pigment.White;
        public static MixRecipe FindRecipe(Pigment a, Pigment b)
        { foreach (var recipe in Recipes) if (recipe.Matches(a,b)) return recipe; return null; }
        public bool HasColor(Pigment color) => palette.Contains(color);
        public bool CanUse(MixRecipe recipe) => recipe != null && HasColor(recipe.First) && HasColor(recipe.Second);
        public bool CanDefend => Phase == BattlePhase.Enemy && !enemyActionApplied && Intent.Damage > 0 && !stoppedEnemy;

        public bool SetFormation(IReadOnlyList<Pigment> colors)
        {
            if (Phase != BattlePhase.Setup || colors == null || colors.Count != 3) return false;
            var chosen = new List<Pigment>(colors);
            var unique = new HashSet<Pigment>();
            foreach (var color in chosen)
                if (!Valid(color) || !unique.Add(color)) return false;
            palette.Clear();
            palette.AddRange(chosen);
            return true;
        }
        public bool ToggleColor(Pigment color)
        {
            if (!Valid(color)) return false;
            if (Phase == BattlePhase.Setup)
            {
                if (palette.Contains(color)) palette.Remove(color);
                else if (palette.Count < 3) palette.Add(color);
                else return false;
                return true;
            }
            if (Phase != BattlePhase.Choose || !HasColor(color)) return false;
            if (selected.Contains(color)) selected.Remove(color);
            else { if (selected.Count == 2) selected.RemoveAt(0); selected.Add(color); }
            return true;
        }
        public bool SelectRecipe(MixRecipe recipe)
        {
            if (Phase != BattlePhase.Choose || !CanUse(recipe) || !ContainsRecipe(recipe)) return false;
            selected.Clear(); selected.Add(recipe.First); selected.Add(recipe.Second); return true;
        }
        static bool ContainsRecipe(MixRecipe recipe)
        { foreach (var known in Recipes) if (ReferenceEquals(known, recipe)) return true; return false; }
        public bool StartBattle()
        {
            if (Phase != BattlePhase.Setup || palette.Count != 3) return false;
            ResetHealth(); Phase = BattlePhase.Choose; return true;
        }
        public bool BeginTiming()
        {
            if (Phase != BattlePhase.Choose || SelectedRecipe == null) return false;
            Phase = BattlePhase.Timing; return true;
        }
        public bool CancelLastColor()
        {
            if (Phase != BattlePhase.Choose || selected.Count == 0) return false;
            selected.RemoveAt(selected.Count - 1); return true;
        }
        public static TimingGrade Judge(double elapsed) => JudgeAt(elapsed, TargetSeconds);
        public static TimingGrade JudgeDefense(double elapsed) => JudgeAt(elapsed, EnemyContactSeconds);
        static TimingGrade JudgeAt(double elapsed, double contact)
        {
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0 || elapsed >= contact + GoodWindow)
                return TimingGrade.Miss;
            double difference = Math.Abs(elapsed - contact);
            return difference <= PerfectWindow ? TimingGrade.Perfect :
                difference <= GoodWindow ? TimingGrade.Good : TimingGrade.Miss;
        }
        public bool TryResolve(TimingGrade grade, out TurnResult result)
        {
            result = default;
            if (Phase != BattlePhase.Timing || SelectedRecipe == null ||
                grade < TimingGrade.Miss || grade > TimingGrade.Perfect) return false;
            MixRecipe recipe = SelectedRecipe;
            EnemyIntent intent = Intent;
            int raw = recipe.Damage + (grade == TimingGrade.Perfect ? 6 : grade == TimingGrade.Good ? 3 : 0) + (Exposed ? 5 : 0);
            int hit = intent.Guard && !recipe.Pierces ? (int)Math.Ceiling(raw * .35) : raw;
            EnemyHealth = Math.Max(0, EnemyHealth - hit);
            int heal = Math.Min(recipe.Healing, MaxPlayerHealth - PlayerHealth);
            PlayerHealth += heal;
            Exposed = intent.Guard && recipe.Name == "보라";
            bool stopped = recipe.StopsCharge && intent.Charge;
            int incoming = EnemyHealth == 0 || stopped ? 0 : Math.Max(0, intent.Damage - recipe.Shield);
            pendingEnemyDamage = incoming;
            enemyActionApplied = false;
            stoppedEnemy = stopped;
            result = new TurnResult(recipe, grade, hit, incoming, heal, stopped, Exposed);
            selected.Clear(); Phase = BattlePhase.Resolving; return true;
        }
        public bool CompletePlayerAction()
        {
            if (Phase != BattlePhase.Resolving) return false;
            Phase = EnemyHealth == 0 ? BattlePhase.Won : BattlePhase.Enemy;
            return true;
        }
        public bool ApplyEnemyAction(TimingGrade defense = TimingGrade.Miss)
        {
            if (Phase != BattlePhase.Enemy || enemyActionApplied || defense < TimingGrade.Miss || defense > TimingGrade.Perfect)
                return false;
            bool parried = CanDefend && defense != TimingGrade.Miss;
            if (!parried) PlayerHealth = Math.Max(0, PlayerHealth - pendingEnemyDamage);
            counterPending = parried && defense == TimingGrade.Perfect;
            enemyActionApplied = true;
            return true;
        }
        public bool ApplyCounter()
        {
            if (Phase != BattlePhase.Enemy || !counterPending) return false;
            counterPending = false;
            EnemyHealth = Math.Max(0, EnemyHealth - CounterDamage);
            return true;
        }
        public bool CompleteResolution()
        {
            if (Phase != BattlePhase.Enemy || !enemyActionApplied || counterPending) return false;
            if (EnemyHealth == 0) Phase = BattlePhase.Won;
            else if (PlayerHealth == 0) Phase = BattlePhase.Lost;
            else { Turn++; Phase = BattlePhase.Choose; }
            return true;
        }
        public bool Restart(bool editPalette)
        {
            if (!Finished) return false;
            ResetHealth(); Phase = editPalette ? BattlePhase.Setup : BattlePhase.Choose; return true;
        }
        void ResetHealth()
        {
            PlayerHealth = MaxPlayerHealth;
            EnemyHealth = MaxEnemyHealth;
            Turn = 0;
            Exposed = false;
            pendingEnemyDamage = 0;
            enemyActionApplied = false;
            counterPending = false;
            stoppedEnemy = false;
            selected.Clear();
        }
    }
}
