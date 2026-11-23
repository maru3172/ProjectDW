// File: Assets/ProjectDW/Scripts/Combat/CombatModel.cs
// Target: Unity 6000.6.10f1 / Windows x64. Pure C#; no Unity or networking dependency.
using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    public enum Pigment { Red, Yellow, Blue, White }
    public enum BattlePhase { Setup, Choose, Timing, Resolving, Enemy, Won, Lost, RoundCleared }
    public enum TimingGrade { Miss, Good, Perfect }
    public enum AttackSource { Normal, Timed, Skill, Counter }
    public enum PaintStrength { Weak, Strong }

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
        public bool Ranged { get; }
        internal EnemyIntent(string name, string description, int damage, bool guard = false, bool charge = false, bool ranged = false)
        { Name = name; Description = description; Damage = damage; Guard = guard; Charge = charge; Ranged = ranged; }
    }

    public readonly struct TurnResult
    {
        public AttackSource Source { get; }
        public PaintStrength Strength { get; }
        public MixReaction Reaction { get; }
        public double IncomingPercent { get; }
        public int Shielded { get; }
        public int DamageReduced { get; }
        public int ExposureGranted { get; }
        public Pigment Actor { get; }
        public int TargetIndex { get; }
        public double ConsumedPercent { get; }
        public MixRecipe Recipe { get; }
        public TimingGrade Grade { get; }
        public int Outgoing { get; }
        public int Incoming { get; }
        public int Healed { get; }
        public bool Stopped { get; }
        public bool BrokeGuard { get; }
        public TurnResult(MixRecipe recipe, TimingGrade grade, int outgoing, int incoming,
            int healed, bool stopped, bool brokeGuard, Pigment actor = Pigment.Red, int targetIndex = 0, double consumedPercent = 0,
            AttackSource source = AttackSource.Normal, PaintStrength strength = PaintStrength.Weak,
            MixReaction reaction = null, double incomingPercent = 0, int shielded = -1, int damageReduced = 0, int exposureGranted = 0)
        { Recipe = recipe; Grade = grade; Outgoing = outgoing; Incoming = incoming;
            Healed = healed; Stopped = stopped; BrokeGuard = brokeGuard; Actor = actor; TargetIndex = targetIndex; ConsumedPercent = consumedPercent;
            Source=source; Strength=strength; Reaction=reaction; IncomingPercent=incomingPercent;
            Shielded=shielded>=0 ? shielded : recipe?.Shield ?? 0; DamageReduced=damageReduced; ExposureGranted=exposureGranted; }
    }

    public sealed class ColorEcho
    {
        public Pigment Color { get; }
        public double Power { get; }
        public int Damage { get; }
        public int Healing { get; }
        public int Shield { get; }
        public double Control { get; }
        internal ColorEcho(Pigment color,double power)
        {
            Color=color; Power=power;
            var native=CombatModel.NativeEffects[(int)color];
            int Amount(int value) => value<=0 ? 0 : Math.Min(Math.Max(1,(int)Math.Floor(value*CombatModel.BlendEchoStrength)),Math.Max(1,(int)Math.Round(value*power,MidpointRounding.AwayFromZero)));
            Damage=Amount(native.Damage); Healing=Amount(native.Healing); Shield=Amount(native.Shield);
            Control=native.StopsCharge ? power : 0;
        }
    }

    public sealed class MixReaction
    {
        public MixRecipe Recipe { get; }
        public Pigment BaseColor { get; }
        public Pigment FinishColor { get; }
        public double BasePercent { get; }
        public double FinishPercent { get; }
        public double TotalPercent => BasePercent+FinishPercent;
        public double BaseRatio => BasePercent/TotalPercent;
        public double FinishRatio => FinishPercent/TotalPercent;
        public double Fullness => Math.Min(100,TotalPercent)/100;
        public bool IsPure => Recipe.First==Recipe.Second;
        public IReadOnlyList<ColorEcho> Echoes { get; }
        public Pigment? DominantColor { get; }
        public int EchoDamage { get; }
        public int EchoHealing { get; }
        public int EchoShield { get; }
        public double EchoControl { get; }
        public double GuardPenetration { get; }
        public double PrimaryControl { get; }
        public int ExposureBonus { get; }
        public int Damage { get; }
        public int Healing { get; }
        public int Shield { get; }
        internal MixReaction(MixRecipe recipe,Pigment baseColor,double basePercent,Pigment finishColor,double finishPercent)
        {
            Recipe=recipe; BaseColor=baseColor; BasePercent=basePercent; FinishColor=finishColor; FinishPercent=finishPercent;
            double Share(Pigment color) => (baseColor==color ? BaseRatio : 0)+(finishColor==color ? FinishRatio : 0);
            double FinishBias(Pigment color) => !IsPure && finishColor==color ? CombatModel.FinisherBonus : 1;
            double redBias=!IsPure && (baseColor==Pigment.Red || finishColor==Pigment.Red) ? .5+Share(Pigment.Red) : 1;
            double whiteBias=IsPure ? 1 : 2*Share(Pigment.White);
            double yellowBias=IsPure ? 1 : 2*Share(Pigment.Yellow);
            double blueDose=IsPure ? 1 : Math.Min(1,Fullness*Share(Pigment.Blue)*2*FinishBias(Pigment.Blue));
            Echoes=IsPure ? (IReadOnlyList<ColorEcho>)Array.Empty<ColorEcho>() : Array.AsReadOnly(new[]
            {
                new ColorEcho(baseColor,Fullness*BaseRatio*BaseRatio*CombatModel.BlendEchoStrength),
                new ColorEcho(finishColor,Fullness*FinishRatio*FinishRatio*CombatModel.BlendEchoStrength)
            });
            if(!IsPure && Math.Abs(basePercent-finishPercent)>.0001) DominantColor=basePercent>finishPercent ? baseColor : finishColor;
            int echoDamage=0,echoHealing=0,echoShield=0; double echoControl=0;
            foreach(var echo in Echoes) { echoDamage+=echo.Damage; echoHealing+=echo.Healing; echoShield+=echo.Shield; echoControl+=echo.Control; }
            EchoDamage=echoDamage; EchoHealing=echoHealing; EchoShield=echoShield; EchoControl=echoControl;
            Damage=Scale(recipe.Damage,Fullness*redBias*FinishBias(Pigment.Red))+EchoDamage;
            Healing=Scale(recipe.Healing,Fullness*whiteBias*FinishBias(Pigment.White))+EchoHealing;
            Shield=Scale(recipe.Shield,Fullness*yellowBias*FinishBias(Pigment.Yellow))+EchoShield;
            GuardPenetration=recipe.Pierces ? blueDose : 0;
            PrimaryControl=recipe.StopsCharge ? blueDose : 0;
            ExposureBonus=recipe.Name=="보라" ? Scale(5,Fullness*2*Share(Pigment.Blue)*FinishBias(Pigment.Blue)) : 0;
        }
        static int Scale(int value,double scale) => (int)Math.Round(value*scale,MidpointRounding.AwayFromZero);
    }

    // Each painter acts once; reactions are resolved against paint on the chosen enemy.
    public sealed class CombatModel
    {
        public const int MaxPlayerHealth = PainterState.MaxHealth * 3;
        public const int MaxEnemyHealth = 67;
        public const int CounterDamage = 6;
        public const int BaseDamage = 6;
        public const double WeakPaintPercent = 10;
        public const double StrongPaintPercent = 30;
        public const double FinisherBonus = 1.2;
        public const double BlendEchoStrength = .15;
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
        public static readonly IReadOnlyList<MixRecipe> NativeEffects = Array.AsReadOnly(new[]
        {
            new MixRecipe(Pigment.Red,Pigment.Red,"빨강","빨강 폭발","포화 폭발",20),
            new MixRecipe(Pigment.Yellow,Pigment.Yellow,"노랑","빛의 보호","포화 보호막",8,shield:20),
            new MixRecipe(Pigment.Blue,Pigment.Blue,"파랑","파랑 파동","포화 공격 억제",12,stopsCharge:true),
            new MixRecipe(Pigment.White,Pigment.White,"흰색","백색 회복","포화 회복",6,healing:10)
        });
        static readonly EnemyIntent[] Intents =
        {
            new EnemyIntent("껍질 숨기", "받는 피해를 크게 줄입니다. 방어를 깨뜨려 보세요.", 0, guard:true),
            new EnemyIntent("잉크 돌진", "16 피해를 예고합니다. 초록 조합으로 저지할 수 있습니다.", 16, charge:true),
            new EnemyIntent("먹구름 쏘기", "원거리 4 피해 · 막기", 4, ranged:true),
            new EnemyIntent("발톱 긋기", "날카로운 발톱으로 9 피해를 줍니다.", 9)
        };
        public static IReadOnlyList<EnemyIntent> EnemyIntents { get; } = Array.AsReadOnly(Intents);
        readonly List<Pigment> palette = new List<Pigment> { Pigment.Red, Pigment.Yellow, Pigment.Blue };
        readonly List<Pigment> selected = new List<Pigment>(1);
        readonly HashSet<Pigment> acted = new HashSet<Pigment>();
        readonly List<EnemyState> enemies = new List<EnemyState>();
        readonly List<PainterState> painters = new List<PainterState>();
        readonly IReadOnlyList<PainterState> painterView;
        readonly IReadOnlyList<EnemyState> enemyView;
        readonly IReadOnlyList<Pigment> paletteView;
        readonly IReadOnlyList<Pigment> selectedView;
        int enemyCursor;
        bool enemyActionApplied;
        bool counterPending;
        public IReadOnlyList<Pigment> Palette => paletteView;
        public IReadOnlyList<Pigment> Selected => selectedView;
        public BattlePhase Phase { get; private set; } = BattlePhase.Setup;
        public IReadOnlyList<PainterState> Painters => painterView;
        public int PlayerHealth { get { int total=0; foreach(var painter in painters) total+=painter.Health; return total; } }
        public int DefenderIndex { get; private set; }
        public PainterState Defender => painters.Count == 0 ? null : painters[DefenderIndex];
        public IReadOnlyList<EnemyState> Enemies => enemyView;
        public int TargetIndex { get; private set; }
        public EnemyState Target => enemies.Count == 0 ? null : enemies[TargetIndex];
        public EnemyState ActingEnemy => enemies.Count == 0 ? null : enemies[enemyCursor];
        public int EnemyHealth => Target?.Health ?? 0;
        public int EnemyMaxHealth => Target?.MaxHealth ?? 1;
        public MapId Map { get; private set; }
        public MapDefinition Location => Expeditions.Get(Map);
        public int Round { get; private set; } = 1;
        public bool IsBossRound => Round == 3;
        public int ActionsRemaining => painters.FindAll(p => p.Alive && !acted.Contains(p.Color)).Count;
        public int Turn { get; private set; }
        public bool Exposed => Target?.Exposed ?? false;
        public EnemyIntent Intent => IntentFor(Phase == BattlePhase.Enemy ? enemyCursor : TargetIndex);
        public EnemyIntent IntentFor(int index)
        {
            if (enemies.Count == 0) return default;
            if (enemies[index].IsBoss) return Intents[Turn % Intents.Length];
            bool charge = (Turn + index) % 3 == 1;
            return new EnemyIntent(charge ? "잉크 뛰어들기" : "잉크 튀기기", charge ? "근거리 7 피해 · 패링 / 반격" : "원거리 4 피해 · 막기", charge ? 7 : 4, charge:charge, ranged:!charge);
        }
        public bool Finished => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;
        public MixRecipe SelectedRecipe => selected.Count == 1 && Target?.Paint is Pigment paint ? FindRecipe(paint, selected[0]) : null;
        public CombatModel() { paletteView = palette.AsReadOnly(); selectedView = selected.AsReadOnly(); enemyView = enemies.AsReadOnly(); painterView = painters.AsReadOnly(); }
        static bool Valid(Pigment pigment) => pigment >= Pigment.Red && pigment <= Pigment.White;
        public static MixRecipe FindRecipe(Pigment a, Pigment b)
        { foreach (var recipe in Recipes) if (recipe.Matches(a,b)) return recipe; return null; }
        public bool HasColor(Pigment color) => palette.Contains(color);
        public bool CanUse(MixRecipe recipe) => recipe != null && HasColor(recipe.First) && HasColor(recipe.Second);
        public int IncomingDamage => ActingEnemy == null || !ActingEnemy.Alive || ActingEnemy.Stopped ? 0 : Math.Max(0, Intent.Damage - ActingEnemy.DamageReduction - (Defender?.Shield ?? 0));
        public bool CanDefend => Phase == BattlePhase.Enemy && !enemyActionApplied && IncomingDamage > 0;
        public bool HasActed(Pigment color) => acted.Contains(color);
        public bool CanAct(Pigment color) => Phase == BattlePhase.Choose && painters.Exists(p => p.Color == color && p.Alive) && !HasActed(color);
        public bool SetMap(MapId map)
        {
            if (Phase != BattlePhase.Setup || map < MapId.MistForest || map > MapId.Village) return false;
            Map = map; return true;
        }
        public bool SelectTarget(int index)
        {
            if (Phase != BattlePhase.Choose || index < 0 || index >= enemies.Count || !enemies[index].Alive) return false;
            TargetIndex = index; return true;
        }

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
            if (!CanAct(color)) return false;
            if (selected.Contains(color)) selected.Clear();
            else { selected.Clear(); selected.Add(color); }
            return true;
        }
        public bool SelectRecipe(MixRecipe recipe)
        {
            if (Phase != BattlePhase.Choose || recipe == null || !ContainsRecipe(recipe) || !Target.Paint.HasValue) return false;
            Pigment paint = Target.Paint.Value;
            Pigment next = paint == recipe.First ? recipe.Second : recipe.First;
            if (!recipe.Matches(paint, next) || !CanAct(next)) return false;
            selected.Clear(); selected.Add(next); return true;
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
            if (Phase != BattlePhase.Choose || selected.Count != 1 || !Target.Alive || !CanAct(selected[0])) return false;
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
        public bool TryResolve(TimingGrade grade, out TurnResult result, AttackSource source = AttackSource.Timed)
        {
            result = default;
            if (Phase != BattlePhase.Timing || selected.Count != 1 ||
                grade < TimingGrade.Miss || grade > TimingGrade.Perfect || source < AttackSource.Normal || source > AttackSource.Skill) return false;
            Pigment actor = selected[0];
            if(source==AttackSource.Timed && grade==TimingGrade.Miss) source=AttackSource.Normal;
            result=ResolveHit(TargetIndex,painters.Find(p=>p.Color==actor),grade,source);
            acted.Add(actor);
            enemyActionApplied = false;
            selected.Clear(); Phase = BattlePhase.Resolving; return true;
        }
        public static MixReaction EvaluateReaction(Pigment baseColor,double basePercent,Pigment finishColor,double finishPercent)
        {
            if(!Valid(baseColor) || !Valid(finishColor)) throw new ArgumentOutOfRangeException(nameof(baseColor));
            if(double.IsNaN(basePercent) || double.IsNaN(finishPercent) || double.IsInfinity(basePercent) || double.IsInfinity(finishPercent) || basePercent<=0 || basePercent>100 || finishPercent<=0 || finishPercent>100)
                throw new ArgumentOutOfRangeException(nameof(basePercent));
            if(baseColor==finishColor)
                return basePercent+finishPercent>=100 ? new MixReaction(NativeEffects[(int)baseColor],baseColor,100,finishColor,0) : null;
            return new MixReaction(FindRecipe(baseColor,finishColor),baseColor,basePercent,finishColor,finishPercent);
        }
        TurnResult ResolveHit(int index,PainterState painter,TimingGrade grade,AttackSource source)
        {
            var target=enemies[index];
            var intent=IntentFor(index);
            PaintStrength strength=source==AttackSource.Skill || source==AttackSource.Timed && grade!=TimingGrade.Miss ? PaintStrength.Strong : PaintStrength.Weak;
            double incoming=strength==PaintStrength.Strong ? StrongPaintPercent : WeakPaintPercent;
            var reaction=target.Paint.HasValue ? EvaluateReaction(target.Paint.Value,target.PaintPercent,painter.Color,incoming) : null;
            var recipe=reaction?.Recipe;
            int timing=source==AttackSource.Timed || source==AttackSource.Skill ? grade==TimingGrade.Perfect ? 6 : grade==TimingGrade.Good ? 3 : 0 : 0;
            int raw=(source==AttackSource.Counter ? CounterDamage : BaseDamage)+(reaction?.Damage ?? 0)+timing+target.ExposureBonus;
            double guardFactor=.35+.65*(reaction?.GuardPenetration ?? 0);
            int hit=intent.Guard ? (int)Math.Ceiling(raw*guardFactor) : raw;
            target.Health=Math.Max(0,target.Health-hit);
            int heal=Math.Min(reaction?.Healing ?? 0,PainterState.MaxHealth-painter.Health);
            painter.Health+=heal;
            int shield=reaction?.Shield ?? 0; painter.Shield+=shield;
            target.ExposureBonus=intent.Guard ? reaction?.ExposureBonus ?? 0 : 0;
            bool canControl=intent.Damage>0 && !(source==AttackSource.Counter && enemyActionApplied);
            double control=(reaction!=null && (reaction.IsPure || intent.Charge) ? reaction.PrimaryControl : 0)+(reaction?.EchoControl ?? 0);
            int reduced=canControl ? Math.Min(intent.Damage,(int)Math.Round(intent.Damage*Math.Min(1,control),MidpointRounding.AwayFromZero)) : 0;
            target.DamageReduction=Math.Max(target.DamageReduction,reduced);
            bool stopped=reduced>0 && reduced>=intent.Damage;
            target.Stopped|=stopped;
            if(reaction!=null) { target.Paint=null; target.PaintPercent=0; }
            else
            {
                target.Paint=painter.Color;
                target.PaintPercent=Math.Min(100,target.PaintPercent+incoming);
            }
            return new TurnResult(recipe,grade,hit,0,heal,stopped,target.ExposureBonus>=5,painter.Color,index,reaction?.TotalPercent ?? 0,source,strength,reaction,incoming,shield,reduced,target.ExposureBonus);
        }
        public bool CompletePlayerAction()
        {
            if (Phase != BattlePhase.Resolving) return false;
            if (!enemies.Exists(e => e.Alive)) Phase = IsBossRound ? BattlePhase.Won : BattlePhase.RoundCleared;
            else if (ActionsRemaining > 0)
            {
                Phase = BattlePhase.Choose;
                if (!Target.Alive) TargetIndex = enemies.FindIndex(e => e.Alive);
            }
            else { BeginEnemyPhase(); }
            return true;
        }
        public bool ApplyEnemyAction(TimingGrade defense = TimingGrade.Miss)
        {
            if (Phase != BattlePhase.Enemy || enemyActionApplied || defense < TimingGrade.Miss || defense > TimingGrade.Perfect)
                return false;
            bool parried = CanDefend && defense != TimingGrade.Miss;
            if (!parried) Defender.Health = Math.Max(0, Defender.Health - IncomingDamage);
            counterPending = parried && !Intent.Ranged;
            enemyActionApplied = true;
            return true;
        }
        public bool ApplyCounter() => ApplyCounter(out _);
        public bool ApplyCounter(out TurnResult result)
        {
            result=default;
            if (Phase != BattlePhase.Enemy || !counterPending) return false;
            counterPending = false;
            result=ResolveHit(enemyCursor,Defender,TimingGrade.Miss,AttackSource.Counter);
            return true;
        }
        public bool CompleteResolution()
        {
            if (Phase != BattlePhase.Enemy || !enemyActionApplied || counterPending) return false;
            if (PlayerHealth == 0) Phase = BattlePhase.Lost;
            else if (!enemies.Exists(e => e.Alive)) Phase = IsBossRound ? BattlePhase.Won : BattlePhase.RoundCleared;
            else
            {
                int next = enemies.FindIndex(enemyCursor + 1, e => e.Alive);
                if (next >= 0) { enemyCursor = next; PickDefender(); enemyActionApplied = false; return true; }
                Turn++; acted.Clear();
                foreach(var painter in painters) painter.Shield=0;
                foreach (var enemy in enemies) { enemy.Stopped = false; enemy.DamageReduction=0; }
                if (!Target.Alive) TargetIndex = enemies.FindIndex(e => e.Alive);
                Phase = BattlePhase.Choose;
            }
            return true;
        }
        public bool AdvanceRound()
        {
            if (Phase != BattlePhase.RoundCleared) return false;
            Round++; foreach(var painter in painters) if(painter.Alive) painter.Health = Math.Min(PainterState.MaxHealth,painter.Health + 8);
            ResetRound(); Phase = BattlePhase.Choose; return true;
        }
        public bool Restart(bool editPalette)
        {
            if (!Finished) return false;
            ResetHealth(); Phase = editPalette ? BattlePhase.Setup : BattlePhase.Choose; return true;
        }
        void ResetHealth()
        {
            painters.Clear(); foreach(var color in palette) painters.Add(new PainterState(color));
            Round = 1;
            ResetRound();
        }
        void ResetRound()
        {
            enemies.Clear();
            int count = IsBossRound ? 1 : Round + 1;
            for (int i = 0; i < count; i++) enemies.Add(new EnemyState(IsBossRound ? Location.Boss : $"{Location.Minion} {i+1}", IsBossRound ? MaxEnemyHealth : 18 + Round * 4, IsBossRound));
            Turn = 0;
            TargetIndex = 0; enemyCursor = 0; DefenderIndex=0; acted.Clear();
            foreach(var painter in painters) painter.Shield=0;
            enemyActionApplied = false;
            counterPending = false;
            selected.Clear();
        }
        public bool Wait()
        {
            if(Phase != BattlePhase.Choose || selected.Count != 1 || !CanAct(selected[0])) return false;
            acted.Add(selected[0]); selected.Clear(); Phase=BattlePhase.Resolving; return true;
        }
        void BeginEnemyPhase()
        { Phase=BattlePhase.Enemy; enemyCursor=enemies.FindIndex(e=>e.Alive); PickDefender(); enemyActionApplied=false; }
        void PickDefender()
        {
            int start=(Turn+enemyCursor)%painters.Count;
            for(int i=0;i<painters.Count;i++) { int index=(start+i)%painters.Count; if(painters[index].Alive) { DefenderIndex=index; return; } }
        }
    }
}
