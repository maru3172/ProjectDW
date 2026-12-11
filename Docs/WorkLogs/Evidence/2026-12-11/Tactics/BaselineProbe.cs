using System;
using System.Collections.Generic;
using System.Linq;
// File: Assets/ProjectDW/Scripts/Combat/CombatModel.cs
// Target: Unity 6000.6.10f1 / Windows x64. Pure C#; no Unity or networking dependency.

namespace ProjectDWBaseline.Combat
{
    public enum Pigment { Red, Yellow, Blue, White, Orange, Green, Purple }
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
        public int Burn { get; }
        public int Vulnerability { get; }
        public int Charge { get; }
        public int Residue { get; }
        public int Suppression { get; }
        public bool TeamHealing { get; }
        public bool Drains { get; }
        public string VisualKey => Burn>0 ? "잔불" : Vulnerability>0 ? "보라" : Suppression>0 ? "초록" : Drains || TeamHealing ? "분홍" :
            First==Second ? First==Pigment.Green ? "분홍" : First==Pigment.Purple ? "보라" : First==Pigment.Orange ? "잔불" : Name :
            Name=="주황" || Name=="초록" || Name=="보라" || Name=="분홍" || Name=="크림" || Name=="하늘" ? Name :
            Spreads ? "주황" : Shield>0 ? "크림" : Healing>0 ? "분홍" : Pierces ? "하늘" : Charge>0 ? "파랑" : "보라";
        public bool Spreads { get; }
        public bool Pierces { get; }
        public bool StopsCharge { get; }
        internal MixRecipe(Pigment first, Pigment second, string name, string move,
            string description, int damage, int healing = 0, int shield = 0,
            bool pierces = false, bool stopsCharge = false, bool spreads = false, int burn=0, int vulnerability=0, int charge=0, int residue=0, int suppression=0, bool teamHealing=false, bool drains=false)
        {
            Burn=burn; Vulnerability=vulnerability; Charge=charge; Residue=residue; Suppression=suppression; TeamHealing=teamHealing; Drains=drains;
            First = first; Second = second; Name = name; Move = move;
            Description = description; Damage = damage; Healing = healing;
            Shield = shield; Spreads=spreads; Pierces = pierces; StopsCharge = stopsCharge;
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

    public sealed class StrikeImpact
    {
        public TurnResult Result { get; }
        internal StrikeImpact(TurnResult result) { Result=result; }
    }
    public readonly struct TurnResult
    {
        public StrikeImpact Contact { get; }
        public EnemyEffectState? TargetEffects { get; }
        public IReadOnlyList<TurnResult> Steps { get; }
        public int ActorIndex { get; }
        public int ChargeGained { get; }
        public string PassiveTriggered { get; }
        public IReadOnlyList<SplashImpact> Splashes { get; }
        public IReadOnlyList<AllyImpact> Allies { get; }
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
        public bool Critical => Grade==TimingGrade.Perfect && (Source==AttackSource.Timed || Source==AttackSource.Skill) && (Reaction==null || IncomingPercent>0);
        public int Outgoing { get; }
        public int Incoming { get; }
        public int Healed { get; }
        public bool Stopped { get; }
        public bool BrokeGuard { get; }
        public TurnResult(MixRecipe recipe, TimingGrade grade, int outgoing, int incoming,
            int healed, bool stopped, bool brokeGuard, Pigment actor = Pigment.Red, int targetIndex = 0, double consumedPercent = 0,
            AttackSource source = AttackSource.Normal, PaintStrength strength = PaintStrength.Weak,
            MixReaction reaction = null, double incomingPercent = 0, int shielded = -1, int damageReduced = 0, int exposureGranted = 0, int actorIndex = -1, int chargeGained = 0, string passiveTriggered = "", IReadOnlyList<SplashImpact> splashes = null, IReadOnlyList<AllyImpact> allies = null, IReadOnlyList<TurnResult> steps = null,EnemyEffectState? targetEffects=null,StrikeImpact contact=null)
        { Contact=contact;TargetEffects=targetEffects; Steps=steps ?? Array.Empty<TurnResult>(); ActorIndex=actorIndex; ChargeGained=chargeGained; PassiveTriggered=passiveTriggered; Splashes=splashes ?? Array.Empty<SplashImpact>(); Allies=allies ?? Array.Empty<AllyImpact>(); Recipe = recipe; Grade = grade; Outgoing = outgoing; Incoming = incoming;
            Healed = healed; Stopped = stopped; BrokeGuard = brokeGuard; Actor = actor; TargetIndex = targetIndex; ConsumedPercent = consumedPercent;
            Source=source; Strength=strength; Reaction=reaction; IncomingPercent=incomingPercent;
            Shielded=shielded>=0 ? shielded : recipe?.Shield ?? 0; DamageReduced=damageReduced; ExposureGranted=exposureGranted; }
        internal TurnResult WithTargetEffects(EnemyEffectState effects)
            => new TurnResult(Recipe,Grade,Outgoing,Incoming,Healed,Stopped,BrokeGuard,Actor,TargetIndex,ConsumedPercent,Source,Strength,Reaction,IncomingPercent,
                Shielded,DamageReduced,ExposureGranted,ActorIndex,ChargeGained,PassiveTriggered,Splashes,Allies,Steps,effects,Contact);
    }

    public sealed class ColorEcho
    {
        public Pigment Color { get; }
        public double Power { get; }
        public int Damage { get; }
        public int Healing { get; }
        public int Shield { get; }
        public double Control { get; }
        public int Burn { get; }
        public int Vulnerability { get; }
        internal ColorEcho(Pigment color,double power)
        {
            Color=color; Power=power;
            var native=CombatModel.NativeEffects[(int)color];
            int Amount(int value) => value<=0 || power<=0 ? 0 : Math.Min(Math.Max(1,(int)Math.Floor(value*CombatModel.BlendEchoStrength)),Math.Max(1,(int)Math.Round(value*power,MidpointRounding.AwayFromZero)));
            Damage=Amount(native.Damage); Healing=Amount(native.Healing); Shield=Amount(native.Shield);
            Burn=Amount(native.Burn); Vulnerability=Amount(native.Vulnerability);
            Control=native.StopsCharge ? power : 0;
        }
    }

    public sealed class MixReaction
    {
        public IReadOnlyList<PaintLayer> RemainingPaint { get; }
        public MixRecipe Recipe { get; }
        public Pigment BaseColor { get; }
        public Pigment FinishColor { get; }
        public double BasePercent { get; }
        public double FinishPercent { get; }
        public double TotalPercent => BasePercent+FinishPercent;
        public double BaseRatio => BasePercent/TotalPercent;
        public double FinishRatio => FinishPercent/TotalPercent;
        public double ContributionPercent { get; }
        public double Fullness => Math.Min(100,ContributionPercent)/100;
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
        internal MixReaction(MixRecipe recipe,Pigment baseColor,double basePercent,Pigment finishColor,double finishPercent,IReadOnlyList<PaintLayer> remainingPaint=null,double contributionPercent=100)
        {
            ContributionPercent=Math.Max(0,Math.Min(100,contributionPercent));
            RemainingPaint=remainingPaint ?? Array.Empty<PaintLayer>();
            Recipe=recipe; BaseColor=baseColor; BasePercent=basePercent; FinishColor=finishColor; FinishPercent=finishPercent;
            double Share(Pigment color) => (baseColor==color ? BaseRatio : 0)+(finishColor==color ? FinishRatio : 0);
            double FinishBias(Pigment color) => !IsPure && finishColor==color ? CombatModel.FinisherBonus : 1;
            double redBias=!IsPure && (baseColor==Pigment.Red || finishColor==Pigment.Red) ? .5+Share(Pigment.Red) : 1;
            double whiteBias=IsPure || baseColor!=Pigment.White && finishColor!=Pigment.White ? 1 : 2*Share(Pigment.White);
            double yellowBias=IsPure || baseColor!=Pigment.Yellow && finishColor!=Pigment.Yellow ? 1 : 2*Share(Pigment.Yellow);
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
        public const int MaxPlayerHealth = PainterState.MaxHealth * PainterRoster.PartySize;
        public const int MaxEnemyHealth = 190;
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
            new MixRecipe(Pigment.Red, Pigment.Yellow, "주황", "불씨 붓질", "17 피해 · 100%에서 주변 폭발", 17, spreads:true),
            new MixRecipe(Pigment.Yellow, Pigment.Blue, "초록", "덩굴선", "8 피해 · 돌진 저지", 8, stopsCharge:true),
            new MixRecipe(Pigment.Red, Pigment.Blue, "보라", "갈라진 선", "12 피해 · 방어 파괴 시 다음 공격 +5", 12, pierces:true),
            new MixRecipe(Pigment.Red, Pigment.White, "분홍", "꽃잎 번짐", "10 피해 · 체력 5 회복", 10, healing:5),
            new MixRecipe(Pigment.Yellow, Pigment.White, "크림", "빛의 여백", "10 피해 · 받는 피해 10 감소", 10, shield:10),
            new MixRecipe(Pigment.Blue, Pigment.White, "하늘", "물결 덧칠", "11 피해 · 방어 관통", 11, pierces:true),
            new MixRecipe(Pigment.Red,Pigment.Orange,"다홍","불꽃 서명","단일 잔불 · 다음 두 적 행동에 지속 피해",12,burn:7),
            new MixRecipe(Pigment.Yellow,Pigment.Orange,"금빛","황금 순환","단일 보호 · 자신의 스킬 충전",8,shield:6,charge:15),
            new MixRecipe(Pigment.Blue,Pigment.Orange,"구릿빛","증기 절삭","단일 관통 · 잔불",10,pierces:true,burn:4),
            new MixRecipe(Pigment.White,Pigment.Orange,"살구","온기 회수","단일 회복 · 충전",6,healing:8,charge:8),
            new MixRecipe(Pigment.Red,Pigment.Green,"산호","생명의 가시","단일 피해의 일부를 체력으로 흡수",13,drains:true),
            new MixRecipe(Pigment.Yellow,Pigment.Green,"연두","새싹 합창","모든 생존 아군 회복",6,healing:5,teamHealing:true),
            new MixRecipe(Pigment.Blue,Pigment.Green,"청록","깊은 뿌리","단일 대상의 다음 공격 피해 감소",8,suppression:8),
            new MixRecipe(Pigment.White,Pigment.Green,"민트","잎의 쉼터","단일 회복과 보호막 동시 부여",5,healing:5,shield:7),
            new MixRecipe(Pigment.Red,Pigment.Purple,"자홍","아픈 각인","단일 약점 · 잔불",11,burn:3,vulnerability:8),
            new MixRecipe(Pigment.Yellow,Pigment.Purple,"황토","틈의 방패","단일 약점 · 자신의 보호막",7,shield:6,vulnerability:7),
            new MixRecipe(Pigment.Blue,Pigment.Purple,"남빛","심연 세필","단일 관통 · 스킬 충전",10,pierces:true,charge:18),
            new MixRecipe(Pigment.White,Pigment.Purple,"연보라","꿈의 밑칠","단일 회복 · 마무리 색 30% 잔색",7,healing:4,residue:30),
            new MixRecipe(Pigment.Orange,Pigment.Green,"올리브","가시 확산","100%에서 주변 폭발 · 자신의 보호막",12,shield:4,spreads:true),
            new MixRecipe(Pigment.Orange,Pigment.Purple,"적갈","그을린 밑칠","단일 잔불 · 마무리 색 15% 잔색",9,burn:5,residue:15),
            new MixRecipe(Pigment.Green,Pigment.Purple,"먹초록","묶인 균열","단일 공격 약화 · 다음 타격 약점",7,vulnerability:6,suppression:5)
        });
        public static readonly IReadOnlyList<MixRecipe> NativeEffects = Array.AsReadOnly(new[]
        {
            new MixRecipe(Pigment.Red,Pigment.Red,"빨강","빨강 폭발","포화 광역 폭발",20,spreads:true),
            new MixRecipe(Pigment.Yellow,Pigment.Yellow,"노랑","빛의 보호","모든 생존 아군 포화 보호막",8,shield:20),
            new MixRecipe(Pigment.Blue,Pigment.Blue,"파랑","파랑 파동","포화 공격 억제",12,stopsCharge:true),
            new MixRecipe(Pigment.White,Pigment.White,"흰색","백색 회복","모든 생존 아군 포화 회복",6,healing:10),
            new MixRecipe(Pigment.Orange,Pigment.Orange,"주황","주황 잔불","단일 잔불 8 · 적 행동 2회",10,burn:8),
            new MixRecipe(Pigment.Green,Pigment.Green,"초록","초록 흡수","자신 체력 12 회복 · 보호막 8",9,healing:12,shield:8),
            new MixRecipe(Pigment.Purple,Pigment.Purple,"보라","보라 각인","단일 관통 · 다음 타격 피해 +12",12,pierces:true,vulnerability:12)
        });
        static readonly EnemyIntent[] Intents =
        {
            new EnemyIntent("껍질 숨기", "받는 피해를 크게 줄입니다. 방어를 깨뜨려 보세요.", 0, guard:true),
            new EnemyIntent("잉크 돌진", "16 피해를 예고합니다. 초록 조합으로 저지할 수 있습니다.", 16, charge:true),
            new EnemyIntent("먹구름 쏘기", "원거리 4 피해 · 막기", 4, ranged:true),
            new EnemyIntent("발톱 긋기", "날카로운 발톱으로 9 피해를 줍니다.", 9)
        };
        public static IReadOnlyList<EnemyIntent> EnemyIntents { get; } = Array.AsReadOnly(Intents);
        readonly List<int> party = new List<int> { 0, 3, 6, 9 };
        readonly List<Pigment> palette = new List<Pigment> { Pigment.Red, Pigment.Yellow, Pigment.Blue, Pigment.White };
        public IReadOnlyList<int> Party => party.AsReadOnly();
        public int SelectedPainterIndex { get; private set; } = -1;
        public PainterState SelectedPainter => SelectedPainterIndex>=0 && SelectedPainterIndex<painters.Count ? painters[SelectedPainterIndex] : null;
        readonly List<Pigment> selected = new List<Pigment>(1);
        readonly HashSet<int> acted = new HashSet<int>();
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
        public int ActionsRemaining => painters.FindAll(p => p.Alive && !acted.Contains(p.Definition.Id)).Count;
        public int Turn { get; private set; }
        // Zero-based across all rounds; Turn remains round-local for enemy patterns.
        public int BattleTurn { get; private set; }
        public bool Exposed => Target?.Exposed ?? false;
        public EnemyIntent Intent => IntentFor(Phase == BattlePhase.Enemy ? enemyCursor : TargetIndex);
        public EnemyIntent IntentFor(int index)
        {
            if (enemies.Count == 0) return default;
            EnemyIntent intent;
            if (enemies[index].IsBoss) intent=Intents[Turn % Intents.Length];
            else
            {
                intent=EnemyRoster.Intent(enemies[index].Species,Turn,index);
            }
            bool rally=enemies.Exists(e=>e.Alive && !e.Stopped && e.Trait==EnemyTrait.BellKeeper);
            return rally && intent.Damage>0 ? new EnemyIntent(intent.Name,"경종 지원 +2 · "+(intent.Damage+2)+" 피해",intent.Damage+2,intent.Guard,intent.Charge,intent.Ranged) : intent;
        }
        public bool CanEnemyRiposte(int enemyIndex,int painterIndex) => Phase==BattlePhase.Resolving && enemyIndex>=0 && enemyIndex<enemies.Count && painterIndex>=0 && painterIndex<painters.Count && enemies[enemyIndex].Alive && enemies[enemyIndex].CounterReady && !enemies[enemyIndex].Stopped && painters[painterIndex].Alive;
        public bool ApplyEnemyRiposte(int enemyIndex,int painterIndex,out int healthDamage,out int absorbed)
        {
            healthDamage=absorbed=0;
            if(!CanEnemyRiposte(enemyIndex,painterIndex)) return false;
            enemies[enemyIndex].CounterReady=false;
            var painter=painters[painterIndex]; absorbed=Math.Min(5,painter.Shield); painter.Shield-=absorbed;
            healthDamage=Math.Min(painter.Health,5-absorbed); painter.Health-=healthDamage;
            return true;
        }
        public bool Finished => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;
        public MixRecipe SelectedRecipe => selected.Count == 1 && Target?.Paint is Pigment paint ? FindRecipe(paint, selected[0]) : null;
        public CombatModel() { paletteView = palette.AsReadOnly(); selectedView = selected.AsReadOnly(); enemyView = enemies.AsReadOnly(); painterView = painters.AsReadOnly(); }
        static bool Valid(Pigment pigment) => pigment >= Pigment.Red && pigment <= Pigment.Purple;
        public static MixRecipe FindRecipe(Pigment a, Pigment b)
        { foreach (var recipe in Recipes) if (recipe.Matches(a,b)) return recipe; return null; }
        public bool HasColor(Pigment color) => palette.Contains(color);
        public bool CanUse(MixRecipe recipe) => recipe != null && HasColor(recipe.First) && HasColor(recipe.Second);
        public int IncomingBeforeShield => ActingEnemy == null || !ActingEnemy.Alive || ActingEnemy.Stopped || Intent.Guard ? 0 : Math.Max(0,Intent.Damage-ActingEnemy.DamageReduction);
        public int IncomingDamage => Math.Max(0,IncomingBeforeShield-(Defender?.Shield ?? 0));
        public bool CanDefend => Phase == BattlePhase.Enemy && !enemyActionApplied && IncomingBeforeShield > 0;
        public bool HasActed(Pigment color) => !painters.Exists(p=>p.Color==color && p.Alive && !acted.Contains(p.Definition.Id));
        public bool CanAct(Pigment color) => Phase==BattlePhase.Choose && !HasActed(color);
        public bool HasActed(int index) => index>=0 && index<painters.Count && acted.Contains(painters[index].Definition.Id);
        public bool CanAct(int index) => Phase==BattlePhase.Choose && index>=0 && index<painters.Count && painters[index].Alive && !acted.Contains(painters[index].Definition.Id);
        public bool CanUseSkill(int index) => Phase==BattlePhase.Choose && index>=0 && index<painters.Count && painters[index].SkillReady;
        public bool CanSelectPainter(int index) => CanAct(index) || CanUseSkill(index);
        public bool SelectPainter(int index)
        {
            if(!CanSelectPainter(index)) return false;
            SelectedPainterIndex=index; selected.Clear(); selected.Add(painters[index].Color); return true;
        }
        public bool HasPainter(int id) => party.Contains(id);
        public bool SetParty(IReadOnlyList<int> ids)
        {
            if(Phase!=BattlePhase.Setup || ids==null || ids.Count!=PainterRoster.PartySize) return false;
            var unique=new HashSet<int>();
            foreach(int id in ids) if(!PainterRoster.Valid(id) || !unique.Add(id)) return false;
            party.Clear(); party.AddRange(ids); SyncPalette(); return true;
        }
        public bool TogglePainter(int id)
        {
            if(Phase!=BattlePhase.Setup || !PainterRoster.Valid(id)) return false;
            if(party.Contains(id)) party.Remove(id);
            else if(party.Count<PainterRoster.PartySize) party.Add(id);
            else return false;
            SyncPalette(); return true;
        }
        void SyncPalette() { palette.Clear(); foreach(int id in party) palette.Add(PainterRoster.Get(id).Color); }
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
            if(colors==null || colors.Count!=PainterRoster.PartySize) return false;
            var ids=new List<int>();
            foreach(var color in colors) { if(!Valid(color)) return false; ids.Add(PainterRoster.DefaultId(color)); }
            return SetParty(ids);
        }
        public bool ToggleColor(Pigment color)
        {
            if(!Valid(color)) return false;
            if(Phase==BattlePhase.Setup) return TogglePainter(PainterRoster.DefaultId(color));
            for(int i=0;i<painters.Count;i++) if(painters[i].Color==color && CanAct(i)) return SelectPainter(i);
            for(int i=0;i<painters.Count;i++) if(painters[i].Color==color && CanUseSkill(i)) return SelectPainter(i);
            return false;
        }
        public bool SelectRecipe(MixRecipe recipe)
        {
            if (Phase != BattlePhase.Choose || recipe == null || !ContainsRecipe(recipe) || !Target.Paint.HasValue) return false;
            Pigment paint = Target.Paint.Value;
            Pigment next = paint == recipe.First ? recipe.Second : recipe.First;
            if (!recipe.Matches(paint, next) || !CanAct(next)) return false;
            return ToggleColor(next);
        }
        static bool ContainsRecipe(MixRecipe recipe)
        { foreach (var known in Recipes) if (ReferenceEquals(known, recipe)) return true; return false; }
        public bool StartBattle()
        {
            if (Phase != BattlePhase.Setup || party.Count != PainterRoster.PartySize) return false;
            ResetHealth(); Phase = BattlePhase.Choose; return true;
        }
        public bool BeginTiming(bool skill=false)
        {
            if (Phase != BattlePhase.Choose || selected.Count != 1 || !Target.Alive || !(skill ? CanUseSkill(SelectedPainterIndex) : CanAct(SelectedPainterIndex))) return false;
            Phase = BattlePhase.Timing; return true;
        }
        public bool CancelLastColor()
        {
            if (Phase != BattlePhase.Choose || selected.Count == 0) return false;
            selected.Clear(); SelectedPainterIndex=-1; return true;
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
            var painter=SelectedPainter;
            if(painter==null || !painter.Alive || (source==AttackSource.Skill ? !painter.SkillReady : acted.Contains(painter.Definition.Id))) return false;
            if(source==AttackSource.Skill) painter.Charge-=painter.Definition.SkillCost;
            if(source==AttackSource.Timed && grade==TimingGrade.Miss) source=AttackSource.Normal;
            result=ResolveHit(TargetIndex,painter,grade,source);
            if(source!=AttackSource.Skill) acted.Add(painter.Definition.Id);
            enemyActionApplied = false;
            selected.Clear(); SelectedPainterIndex=-1; Phase = BattlePhase.Resolving; return true;
        }
        public static MixReaction EvaluateReaction(Pigment baseColor,double basePercent,Pigment finishColor,double finishPercent)
        {
            if(!Valid(baseColor) || !Valid(finishColor)) throw new ArgumentOutOfRangeException(nameof(baseColor));
            if(double.IsNaN(basePercent) || double.IsNaN(finishPercent) || double.IsInfinity(basePercent) || double.IsInfinity(finishPercent) || basePercent<=0 || basePercent>100 || finishPercent<=0 || finishPercent>100)
                throw new ArgumentOutOfRangeException(nameof(basePercent));
            if(baseColor==finishColor)
                return basePercent+finishPercent>=100 ? new MixReaction(NativeEffects[(int)baseColor],baseColor,100,finishColor,0) : null;
            if(basePercent==100) return new MixReaction(NativeEffects[(int)baseColor],baseColor,100,baseColor,0);
            if(basePercent+finishPercent<100) return null;
            return new MixReaction(FindRecipe(baseColor,finishColor),baseColor,basePercent,finishColor,100-basePercent);
        }
        // A full gauge detonates adjacent layers in arrival order. Each pair keeps its own ratio.
        static List<MixReaction> FillPaint(EnemyState target,Pigment color,double incoming)
        {
            target.AddPaint(color,incoming);
            var reactions=new List<MixReaction>();
            if(target.PaintPercent<100) return reactions;
            var filled=new List<PaintLayer>(); var overflow=new List<PaintLayer>(); double capacity=100;
            foreach(var layer in target.PaintLayers)
            {
                double used=Math.Min(capacity,layer.Percent);
                if(used>0) filled.Add(new PaintLayer(layer.Color,used));
                if(layer.Percent>used) overflow.Add(new PaintLayer(layer.Color,layer.Percent-used));
                capacity-=used;
            }
            target.SetPaintLayers(overflow);
            if(filled.Count==1)
            {
                reactions.Add(new MixReaction(NativeEffects[(int)filled[0].Color],filled[0].Color,100,filled[0].Color,0,new List<PaintLayer>(target.PaintLayers).AsReadOnly()));
                return reactions;
            }
            for(int i=0;i<filled.Count-1;i++)
            {
                var first=filled[i]; var second=filled[i+1];
                double ratio=100*first.Percent/(first.Percent+second.Percent);
                var remaining=i==filled.Count-2 ? new List<PaintLayer>(target.PaintLayers) : filled.GetRange(i+1,filled.Count-i-1);
                var recipe=first.Color==second.Color ? NativeEffects[(int)first.Color] : FindRecipe(first.Color,second.Color);
                reactions.Add(new MixReaction(recipe,first.Color,ratio,second.Color,100-ratio,remaining.AsReadOnly(),first.Percent+second.Percent));
            }
            return reactions;
        }
        public IReadOnlyList<MixReaction> PreviewReactions(bool skill=false)
        {
            if(SelectedPainter==null || Target==null) return Array.Empty<MixReaction>();
            var preview=new EnemyState("preview",1,false);
            preview.SetPaintLayers(Target.PaintLayers);
            return FillPaint(preview,SelectedPainter.Color,PaintDose(SelectedPainter,TimingGrade.Perfect,skill ? AttackSource.Skill : AttackSource.Timed,Target)).AsReadOnly();
        }
        public double PaintDose(PainterState painter, TimingGrade grade, AttackSource source, EnemyState target)
        {
            double dose=source==AttackSource.Skill ? painter.Definition.Passive==PainterPassive.Reservoir ? 60 : 45 : source==AttackSource.Timed && grade!=TimingGrade.Miss ? StrongPaintPercent : WeakPaintPercent;
            // Counters always remain a weak ten-percent dab.
            if(source==AttackSource.Counter) return WeakPaintPercent;
            if(painter.Definition.Passive==PainterPassive.Reservoir && target.Paint==painter.Color) dose+=15;
            if(painter.Definition.Passive==PainterPassive.DeepBlue && source==AttackSource.Timed && grade!=TimingGrade.Miss) dose+=10;
            if(painter.Definition.Passive==PainterPassive.Ripple && !target.Paint.HasValue) dose+=15;
            return dose;
        }
        public MixReaction PreviewReaction(bool skill=false)
        {
            var reactions=PreviewReactions(skill);
            return reactions.Count>0 ? reactions[0] : null;
        }
        public string ActionPreview(bool skill=false)
        {
            if(SelectedPainter==null || Target==null) return "화가와 적을 선택하세요";
            var painter=SelectedPainter;
            double dose=PaintDose(painter,TimingGrade.Perfect,skill ? AttackSource.Skill : AttackSource.Timed,Target);
            var reactions=PreviewReactions(skill);
            if(reactions.Count==0) return $"성공 시 {Math.Min(100,Target.PaintPercent+dose):0}% / 100% · 색을 순서대로 쌓기";
            var names=new List<string>(); foreach(var reaction in reactions) names.Add(reaction.Recipe.Name);
            double overflow=Math.Max(0,Target.PaintPercent+dose-100);
            return $"100% · {reactions.Count}연쇄: "+string.Join(" → ",names)+(overflow>0 ? $" · 다음 게이지 {Expeditions.ColorName(painter.Color)} {overflow:0}%" : "")+"\n"+reactions[0].Recipe.Description;
        }
        TurnResult ResolveHit(int index,PainterState painter,TimingGrade grade,AttackSource source)
        {
            var target=enemies[index];
            bool hadSameColor=target.Paint==painter.Color;
            double incoming=PaintDose(painter,grade,source,target);
            var health=new int[painters.Count]; var shields=new int[painters.Count]; var charges=new int[painters.Count];
            for(int i=0;i<painters.Count;i++) { health[i]=painters[i].Health; shields[i]=painters[i].Shield; charges[i]=painters[i].Charge; }
            StrikeImpact contact=null;
            List<MixReaction> reactions;
            if(source==AttackSource.Skill || target.PaintPercent+incoming>=100)
            {
                var strike=ResolveStep(index,painter,grade,source,null,incoming,true,source==AttackSource.Skill,hadSameColor);
                if(!target.Alive)return SingleStrike(strike);
                target.AddPaint(painter.Color,incoming);
                var filledState=new EnemyEffectState(target);
                reactions=FillPaint(target,painter.Color,0);
                if(reactions.Count==0)return SingleStrike(strike.WithTargetEffects(new EnemyEffectState(target)));
                contact=new StrikeImpact(strike.WithTargetEffects(filledState));
            }
            else reactions=FillPaint(target,painter.Color,incoming);
            var steps=new List<TurnResult>(); var splashes=new List<SplashImpact>();
            if(contact!=null)splashes.AddRange(contact.Result.Splashes);
            int hit=contact?.Result.Outgoing ?? 0,heal=contact?.Result.Healed ?? 0,shield=contact?.Result.Shielded ?? 0,reduced=0;
            bool stopped=contact?.Result.Stopped ?? false,broke=contact?.Result.BrokeGuard ?? false; string passive=contact?.Result.PassiveTriggered ?? "";
            if(contact!=null)reduced=contact.Result.DamageReduced;
            for(int i=0;i<Math.Max(1,reactions.Count);i++)
            {
                bool isFirstStrike=contact==null && i==0;
                var step=ResolveStep(index,painter,grade,source,reactions.Count>0 ? reactions[i] : null,isFirstStrike ? incoming : 0,isFirstStrike,true,hadSameColor);
                steps.Add(step); splashes.AddRange(step.Splashes); hit+=step.Outgoing; heal+=step.Healed; shield+=step.Shielded;
                reduced=Math.Max(reduced,step.DamageReduced); stopped|=step.Stopped; broke|=step.BrokeGuard;
                if(step.PassiveTriggered.Length>0) passive=step.PassiveTriggered;
                if(!target.Alive) break;
            }
            var allies=new List<AllyImpact>();
            for(int i=0;i<painters.Count;i++)
                if(painters[i].Health>health[i] || painters[i].Shield>shields[i] || painters[i].Charge>charges[i])
                    allies.Add(new AllyImpact(i,painters[i].Health-health[i],painters[i].Shield-shields[i],Math.Max(0,painters[i].Charge-charges[i])));
            var first=steps[0];
            return new TurnResult(first.Recipe,grade,hit,0,heal,stopped,broke,painter.Color,index,reactions.Count>0 ? 100 : 0,
                source,first.Strength,first.Reaction,incoming,shield,reduced,target.ExposureBonus,painters.IndexOf(painter),painter.Charge-charges[painters.IndexOf(painter)],passive,splashes.AsReadOnly(),allies.AsReadOnly(),steps.AsReadOnly(),contact:contact);
        }
        static TurnResult SingleStrike(TurnResult strike)
            => new TurnResult(strike.Recipe,strike.Grade,strike.Outgoing,strike.Incoming,strike.Healed,strike.Stopped,strike.BrokeGuard,strike.Actor,strike.TargetIndex,strike.ConsumedPercent,
                strike.Source,strike.Strength,strike.Reaction,strike.IncomingPercent,strike.Shielded,strike.DamageReduced,strike.ExposureGranted,strike.ActorIndex,strike.ChargeGained,
                strike.PassiveTriggered,strike.Splashes,strike.Allies,new[]{strike});
        TurnResult ResolveStep(int index,PainterState painter,TimingGrade grade,AttackSource source,MixReaction reaction,double incoming,bool firstStep,bool allowSpread,bool hadSameColor=false)
        {
            var target=enemies[index]; var intent=IntentFor(index); var passive=painter.Definition.Passive;
            int actorIndex=painters.IndexOf(painter), chargeBefore=painter.Charge;
            var healthBefore=new int[painters.Count]; var shieldsBefore=new int[painters.Count]; var chargesBefore=new int[painters.Count];
            for(int i=0;i<painters.Count;i++) { healthBefore[i]=painters[i].Health; shieldsBefore[i]=painters[i].Shield; chargesBefore[i]=painters[i].Charge; }
            string passiveText="";
            bool hadBurn=target.Burn>0;
            PaintStrength strength=source==AttackSource.Skill || source==AttackSource.Timed && grade!=TimingGrade.Miss ? PaintStrength.Strong : PaintStrength.Weak;
            if(incoming>(source==AttackSource.Skill ? 45 : strength==PaintStrength.Strong ? 30 : 10)) passiveText=painter.Definition.PassiveName;
            int timing=firstStep && (source==AttackSource.Timed || source==AttackSource.Skill) ? grade==TimingGrade.Perfect ? 6 : grade==TimingGrade.Good ? 3 : 0 : 0;
            int bonus=passive==PainterPassive.Ember && reaction!=null && !reaction.IsPure ? 4 : 0;
            if(bonus>0) passiveText=painter.Definition.PassiveName;
            int skillDamage=firstStep && source==AttackSource.Skill ? passive==PainterPassive.Ember ? 12 : passive==PainterPassive.Afterglow ? 6 : 0 : 0;
            int raw=(firstStep ? source==AttackSource.Counter ? CounterDamage : BaseDamage : 0)+(reaction?.Damage ?? 0)+timing+target.ExposureBonus+bonus+skillDamage;
            int hit=intent.Guard && !(source==AttackSource.Skill && passive==PainterPassive.Prism) ? (int)Math.Ceiling(raw*(.35+.65*(reaction?.GuardPenetration ?? 0))) : raw;
            if(target.IceArmor>0)
            {
                if(reaction==null && grade!=TimingGrade.Perfect && source!=AttackSource.Counter) hit=Math.Max(1,hit-target.IceArmor);
                target.IceArmor=0;
            }
            if(reaction!=null) target.CounterReady=false;
            target.Health=Math.Max(0,target.Health-hit);
            int heal=Math.Min(reaction?.Healing ?? 0,PainterState.MaxHealth-painter.Health); painter.Health+=heal;
            int shield=reaction?.Shield ?? 0; painter.Shield+=shield;
            target.ExposureBonus=intent.Guard ? reaction?.ExposureBonus ?? 0 : 0;
            bool canControl=intent.Damage>0 && !(source==AttackSource.Counter && enemyActionApplied);
            double control=(reaction!=null && (reaction.IsPure || intent.Charge) ? reaction.PrimaryControl : 0)+(reaction?.EchoControl ?? 0);
            int reduced=canControl ? Math.Min(intent.Damage,(int)Math.Round(intent.Damage*Math.Min(1,control),MidpointRounding.AwayFromZero)) : 0;
            target.DamageReduction=Math.Max(target.DamageReduction,reduced);
            bool stopped=reduced>0 && reduced>=intent.Damage; target.Stopped|=stopped;
            if(reaction?.IsPure==true)
            {
                foreach(var ally in painters) if(ally.Alive && ally!=painter)
                {
                    if(reaction.BaseColor==Pigment.Yellow) ally.Shield+=reaction.Shield;
                    if(reaction.BaseColor==Pigment.White) ally.Health=Math.Min(PainterState.MaxHealth,ally.Health+reaction.Healing);
                }
            }
            if(reaction!=null && passive==PainterPassive.Undertow && canControl)
            { reduced=Math.Max(reduced,Math.Min(3,intent.Damage)); target.DamageReduction=Math.Max(target.DamageReduction,reduced); passiveText=painter.Definition.PassiveName; }
            ApplyPigmentTraits(target,painter,reaction,hit,ref heal,ref shield,canControl);
            reduced=Math.Max(reduced,target.DamageReduction);
            stopped|=canControl && reduced>=intent.Damage; target.Stopped|=stopped;
            if(reaction!=null && passive==PainterPassive.Kindle && target.Burn>0) { target.Burn+=2; passiveText=painter.Definition.PassiveName; }
            if(firstStep && hadBurn && passive==PainterPassive.Cinder) { painter.GainCharge(10); passiveText=painter.Definition.PassiveName; }
            if(reaction!=null && passive==PainterPassive.Sprout) { int amount=Math.Min(3,PainterState.MaxHealth-painter.Health); painter.Health+=amount; heal+=amount; passiveText=painter.Definition.PassiveName; }
            if(firstStep && hadSameColor && passive==PainterPassive.Canopy) { foreach(var ally in painters) if(ally.Alive) { ally.Shield++; if(ally==painter) shield++; } passiveText=painter.Definition.PassiveName; }
            if(reaction!=null && passive==PainterPassive.Engrave) { target.ExposureBonus+=4; passiveText=painter.Definition.PassiveName; }
            if(reaction!=null && !reaction.IsPure && passive==PainterPassive.Alchemy) { target.AddPaint(painter.Color,10); passiveText=painter.Definition.PassiveName; }
            if(firstStep && source==AttackSource.Skill)
            {
                switch(passive)
                {
                    case PainterPassive.Afterglow:
                        foreach(var ally in painters) if(ally.Alive && ally!=painter) ally.GainCharge(12);
                        break;
                    case PainterPassive.Chorus:
                        foreach(var ally in painters) if(ally.Alive && ally!=painter) ally.GainCharge(20);
                        break;
                    case PainterPassive.Ward:
                        foreach(var ally in painters) if(ally.Alive) { ally.Shield+=8; if(ally==painter) shield+=8; }
                        break;
                    case PainterPassive.DeepBlue:
                        if(canControl) { reduced=intent.Damage; target.DamageReduction=reduced; target.Stopped=intent.Damage>0; stopped=target.Stopped; }
                        break;
                    case PainterPassive.Ripple: target.ExposureBonus=10; break;
                    case PainterPassive.Prism: target.ExposureBonus=8; break;
                    case PainterPassive.Tender:
                        foreach(var ally in painters) if(ally.Alive) { int amount=Math.Min(6,PainterState.MaxHealth-ally.Health); ally.Health+=amount; if(ally==painter) heal+=amount; }
                        break;
                    case PainterPassive.Kindle: target.Burn=Math.Max(target.Burn,6); target.BurnTurns=2; break;
                    case PainterPassive.Cinder: int ash=Math.Min(target.Health,target.Burn); target.Health-=ash; hit+=ash; break;
                    case PainterPassive.Sprout:
                        int growth=Math.Min(8,PainterState.MaxHealth-painter.Health); painter.Health+=growth; heal+=growth; painter.Shield+=5; shield+=5; break;
                    case PainterPassive.Canopy:
                        foreach(var ally in painters) if(ally.Alive) { ally.Shield+=5; if(ally==painter) shield+=5; } break;
                    case PainterPassive.Engrave: target.ExposureBonus=14; break;
                    case PainterPassive.Alchemy: target.AddPaint(painter.Color,35); break;
                    case PainterPassive.Encore:
                        int selfHeal=Math.Min(5,PainterState.MaxHealth-painter.Health); painter.Health+=selfHeal; heal+=selfHeal; break;
                }
            }
            // Each designated reaction spreads once; secondary bursts never recursively spread.
            var splashes=new List<SplashImpact>();
            bool area=allowSpread && (firstStep && source==AttackSource.Skill && painter.Definition.AreaSkill || reaction!=null && reaction.Recipe.Spreads);
            if(area)
            {
                if(passive==PainterPassive.Overflow) passiveText=painter.Definition.PassiveName;
                for(int i=0;i<enemies.Count;i++)
                {
                    if(i==index || !enemies[i].Alive) continue;
                    var other=enemies[i]; var otherIntent=IntentFor(i);
                    double dose=15+(passive==PainterPassive.Overflow ? 10 : 0);
                    var chains=FillPaint(other,painter.Color,dose);
                    int splashRaw=Math.Max(3,(int)Math.Ceiling((reaction?.Damage ?? 12)*.5))+(passive==PainterPassive.Overflow ? 5 : 0);
                    int damage=otherIntent.Guard ? (int)Math.Ceiling(splashRaw*.35) : splashRaw;
                    if(other.IceArmor>0)
                    {
                        if(chains.Count==0 && grade!=TimingGrade.Perfect && source!=AttackSource.Counter) damage=Math.Max(1,damage-other.IceArmor);
                        other.IceArmor=0;
                    }
                    other.Health=Math.Max(0,other.Health-damage);
                    bool completed=source==AttackSource.Counter && i==enemyCursor && enemyActionApplied;
                    if(!completed && passive==PainterPassive.Undertow)
                    {
                        other.DamageReduction=Math.Max(other.DamageReduction,Math.Min(3,otherIntent.Damage)); passiveText=painter.Definition.PassiveName;
                        other.Stopped|=otherIntent.Damage>0 && other.DamageReduction>=otherIntent.Damage;
                    }
                    if(chains.Count==0 || !other.Alive) splashes.Add(new SplashImpact(i,damage,null,new EnemyEffectState(other)));
                    for(int c=0;c<chains.Count;c++)
                    {
                        if(!other.Alive) break;
                        var secondary=ResolveStep(i,painter,grade,source,chains[c],0,false,false);
                        heal+=secondary.Healed; shield+=secondary.Shielded;
                        splashes.Add(new SplashImpact(i,secondary.Outgoing+(c==0 ? damage : 0),chains[c],secondary.TargetEffects));
                    }
                }
            }
            if(reaction!=null)
            {
                if(passive==PainterPassive.Ward || passive==PainterPassive.Tender || passive==PainterPassive.Afterglow)
                {
                    passiveText=painter.Definition.PassiveName;
                    foreach(var ally in painters) if(ally.Alive)
                    {
                        if(passive==PainterPassive.Ward) { ally.Shield+=3; if(ally==painter) shield+=3; }
                        if(passive==PainterPassive.Tender) { int amount=Math.Min(2,PainterState.MaxHealth-ally.Health); ally.Health+=amount; if(ally==painter) heal+=amount; }
                        if(passive==PainterPassive.Afterglow && ally!=painter) ally.GainCharge(8);
                    }
                }
            }
            if(firstStep && source!=AttackSource.Counter && grade==TimingGrade.Perfect && source!=AttackSource.Normal && passive==PainterPassive.Chorus)
            { foreach(var ally in painters) if(ally.Alive) ally.GainCharge(5); passiveText=painter.Definition.PassiveName; }
            if(source!=AttackSource.Skill)
                painter.GainCharge((firstStep ? 10+(source==AttackSource.Timed && grade==TimingGrade.Perfect ? 10 : 0) : 0)+(reaction!=null ? 20 : 0)+(reaction?.IsPure==true ? 10 : 0));
            if(reaction!=null && !reaction.IsPure && passive==PainterPassive.Prism) { painter.GainCharge(15); passiveText=painter.Definition.PassiveName; }
            if(firstStep && source==AttackSource.Skill && passive==PainterPassive.Encore) { painter.GainCharge(25); passiveText=painter.Definition.PassiveName; }
            var allies=new List<AllyImpact>();
            for(int i=0;i<painters.Count;i++)
            {
                int healing=painters[i].Health-healthBefore[i], ward=painters[i].Shield-shieldsBefore[i];
                int charge=painters[i].Charge-chargesBefore[i];
                if(healing>0 || ward>0 || charge>0) allies.Add(new AllyImpact(i,healing,ward,Math.Max(0,charge)));
            }
            return new TurnResult(reaction?.Recipe,grade,hit,0,heal,stopped,intent.Guard && target.ExposureBonus>=5,painter.Color,index,reaction?.TotalPercent ?? 0,
                source,strength,reaction,incoming,shield,reduced,target.ExposureBonus,actorIndex,painter.Charge-chargeBefore,passiveText,splashes.AsReadOnly(),allies.AsReadOnly(),targetEffects:new EnemyEffectState(target));
        }
        void ApplyPigmentTraits(EnemyState target,PainterState painter,MixReaction reaction,int damage,ref int healing,ref int shield,bool canControl)
        {
            if(reaction==null) return;
            var recipe=reaction.Recipe; double fullness=reaction.Fullness;
            foreach(var echo in reaction.Echoes)
            {
                if(echo.Burn>0) { target.Burn=Math.Max(target.Burn,echo.Burn); target.BurnTurns=2; }
                if(echo.Vulnerability>0) target.ExposureBonus=Math.Max(target.ExposureBonus,echo.Vulnerability);
            }
            int Scale(int value) => Math.Max(value>0 ? 1 : 0,(int)Math.Round(value*fullness,MidpointRounding.AwayFromZero));
            if(recipe.Burn>0) { target.Burn=Math.Max(target.Burn,Scale(recipe.Burn)); target.BurnTurns=2; }
            if(recipe.Vulnerability>0) target.ExposureBonus=Math.Max(target.ExposureBonus,Scale(recipe.Vulnerability));
            if(recipe.Suppression>0 && canControl) target.DamageReduction=Math.Max(target.DamageReduction,Scale(recipe.Suppression));
            if(recipe.Charge>0) painter.GainCharge(Scale(recipe.Charge));
            if(recipe.Residue>0) target.AddPaint(reaction.FinishColor,Scale(recipe.Residue));
            if(recipe.TeamHealing) foreach(var ally in painters) if(ally!=painter && ally.Alive) ally.Health=Math.Min(PainterState.MaxHealth,ally.Health+reaction.Healing);
            if(recipe.Drains) { int amount=Math.Min(Math.Max(1,(int)Math.Ceiling(damage*.4)),PainterState.MaxHealth-painter.Health); painter.Health+=amount; healing+=amount; }
        }
        public bool CompletePlayerAction()
        {
            if (Phase != BattlePhase.Resolving) return false;
            if (PlayerHealth==0) Phase=BattlePhase.Lost;
            else if (!enemies.Exists(e => e.Alive)) Phase = IsBossRound ? BattlePhase.Won : BattlePhase.RoundCleared;
            else if (ActionsRemaining > 0 || painters.Exists(p=>p.SkillReady))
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
            if (!parried)
            {
                int damage=IncomingBeforeShield;
                int absorbed=Math.Min(Defender.Shield,damage);
                Defender.Shield-=absorbed;
                Defender.Health=Math.Max(0,Defender.Health-(damage-absorbed));
            }
            counterPending = parried && !Intent.Ranged;
            if(ActingEnemy.BurnTurns>0 && ActingEnemy.Burn>0)
            { ActingEnemy.Health=Math.Max(0,ActingEnemy.Health-ActingEnemy.Burn); ActingEnemy.BurnTurns--; if(ActingEnemy.BurnTurns==0) ActingEnemy.Burn=0; }
            if(!ActingEnemy.Alive) counterPending=false;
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
                Turn++; BattleTurn++; acted.Clear();
                foreach(var painter in painters) painter.Shield=0;
                foreach (var enemy in enemies) { enemy.Stopped = false; enemy.DamageReduction=0; }
                PrepareRegionalTraits();
                if (!Target.Alive) TargetIndex = enemies.FindIndex(e => e.Alive);
                Phase = BattlePhase.Choose;
            }
            return true;
        }
        public bool AdvanceRound()
        {
            if (Phase != BattlePhase.RoundCleared) return false;
            Round++; BattleTurn++; foreach(var painter in painters) if(painter.Alive) painter.Health = Math.Min(PainterState.MaxHealth,painter.Health + 8);
            ResetRound(); Phase = BattlePhase.Choose; return true;
        }
        public bool Restart(bool editPalette)
        {
            if (!Finished) return false;
            ResetHealth(); Phase = editPalette ? BattlePhase.Setup : BattlePhase.Choose; return true;
        }
        void ResetHealth()
        {
            painters.Clear(); foreach(var id in party) painters.Add(new PainterState(id));
            Round = 1;
            BattleTurn = 0;
            ResetRound();
        }
        void ResetRound()
        {
            enemies.Clear();
            int count = IsBossRound ? 1 : Round + 1;
            for (int i = 0; i < count; i++)
            {
                var trait=Map==MapId.Snowfield ? EnemyTrait.FrostArmor : Map==MapId.MistForest && (IsBossRound || i==count-1) ? EnemyTrait.BriarGuard : Map==MapId.Village && i==0 ? EnemyTrait.BellKeeper : EnemyTrait.None;
                var species=IsBossRound ? EnemyRoster.Boss(Map) : EnemyRoster.At(Map,i,count);
                enemies.Add(new EnemyState(IsBossRound ? Location.Boss : EnemyRoster.Name(species), IsBossRound ? MaxEnemyHealth : 38 + Round * 8, IsBossRound,trait,species));
            }
            Turn = 0;
            PrepareRegionalTraits();
            TargetIndex = 0; enemyCursor = 0; DefenderIndex=0; acted.Clear();
            foreach(var painter in painters) painter.Shield=0;
            enemyActionApplied = false;
            counterPending = false;
            selected.Clear(); SelectedPainterIndex=-1;
        }
        void PrepareRegionalTraits()
        {
            foreach(var enemy in enemies)
            {
                enemy.CounterReady=enemy.Alive && enemy.Trait==EnemyTrait.BriarGuard && Turn%3==0;
                enemy.IceArmor=enemy.Alive && enemy.Trait==EnemyTrait.FrostArmor ? 4 : 0;
            }
        }
        public bool Wait()
        {
            if(Phase != BattlePhase.Choose || selected.Count != 1 || !CanAct(SelectedPainterIndex)) return false;
            acted.Add(SelectedPainter.Definition.Id); selected.Clear(); SelectedPainterIndex=-1; Phase=BattlePhase.Resolving; return true;
        }
        void BeginEnemyPhase()
        { Phase=BattlePhase.Enemy; enemyCursor=enemies.FindIndex(e=>e.Alive); PickDefender(); enemyActionApplied=false; }
        public bool EndPlayerTurn()
        {
            if(Phase!=BattlePhase.Choose || ActionsRemaining>0) return false;
            selected.Clear(); SelectedPainterIndex=-1; BeginEnemyPhase(); return true;
        }
        void PickDefender()
        {
            int start=(Turn+enemyCursor)%painters.Count;
            for(int i=0;i<painters.Count;i++) { int index=(start+i)%painters.Count; if(painters[index].Alive) { DefenderIndex=index; return; } }
        }
    }
}

namespace ProjectDWBaseline.Combat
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
                case EnemySpecies.MistSpitter:return new EnemyIntent("잉크 튀기기","원거리 안개 분사 · 막기",beat==2 ? 5 : 4,ranged:true);
                case EnemySpecies.RootStump:return beat==0 ? new EnemyIntent("뿌리 웅크리기","껍질 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("뿌리 내리찍기","근거리 뿌리 타격 · 패링",8);
                case EnemySpecies.ThornHopper:return beat==1 ? new EnemyIntent("가시 세우기","가시 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("가시 도약","근거리 도약 · 패링",beat==0 ? 7 : 5,charge:true);
                case EnemySpecies.SnowMote:return new EnemyIntent("서리 분사","원거리 서리 방울 · 막기",beat==2 ? 5 : 4,ranged:true);
                case EnemySpecies.FrostTurret:return beat==2 ? new EnemyIntent("빙정 재장전","얼음 포격 재장전 · 방어",0,guard:true) : new EnemyIntent("빙정 포격","원거리 빙정 포격 · 막기",6,ranged:true);
                case EnemySpecies.IceRam:return beat==1 ? new EnemyIntent("뿔 얼리기","뿔 방어 · 관통/색 폭발",0,guard:true) : new EnemyIntent("얼음뿔 돌진","근거리 돌진 · 패링",beat==0 ? 7 : 9,charge:true);
                case EnemySpecies.BellKeeper:return new EnemyIntent("경종 울리기","지원자의 원거리 종소리 · 막기",2,ranged:true);
                case EnemySpecies.AlleySlinger:return new EnemyIntent("기왓장 투척","원거리 투척 · 막기",5,ranged:true);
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
        public EnemyTrait Trait { get; }
        public EnemySpecies Species { get; }
        public bool CounterReady { get; internal set; }
        public int IceArmor { get; internal set; }
        public bool Alive => Health > 0;
        internal EnemyState(string name,int health,bool boss,EnemyTrait trait=EnemyTrait.None,EnemySpecies species=EnemySpecies.Generic)
        { Name=name; MaxHealth=health; Health=health; IsBoss=boss; Trait=trait; Species=species; }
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

namespace ProjectDWBaseline.Combat
{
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
        internal PainterDefinition(int id,string name,Pigment color,string role,string passiveName,string description,string skill,PainterPassive passive)
        { Id=id; Name=name; Color=color; Role=role; PassiveName=passiveName; PassiveDescription=description; SkillName=skill; Passive=passive; }
    }
    public static class PainterRoster
    {
        public const int PartySize = 4;
        public static readonly IReadOnlyList<PainterDefinition> All = Array.AsReadOnly(new[]
        {
            new PainterDefinition(0,"루비",Pigment.Red,"혼색 강타","불씨","혼색 반응 피해 +4","홍련 붓끝",PainterPassive.Ember),
            new PainterDefinition(1,"단비",Pigment.Red,"광역 번짐","넘치는 열정","반응의 주변 피해 +5 · 번짐 농도 +10%","노을 대폭발",PainterPassive.Overflow),
            new PainterDefinition(2,"로제",Pigment.Red,"연쇄 충전","잔불 릴레이","반응 시 다른 생존 아군 충전 +8","장미 유성",PainterPassive.Afterglow),
            new PainterDefinition(3,"노아",Pigment.Yellow,"누적 충전","물감 저수지","이미 같은 색인 적에게 농도 +15%","황금 덧칠",PainterPassive.Reservoir),
            new PainterDefinition(4,"유나",Pigment.Yellow,"전체 보호","빛의 장막","반응 시 모든 생존 아군 보호막 +3","햇살 우산",PainterPassive.Ward),
            new PainterDefinition(5,"라온",Pigment.Yellow,"정밀 충전","빛의 박자","Perfect 시 모든 생존 아군 충전 +5","별빛 합주",PainterPassive.Chorus),
            new PainterDefinition(6,"미루",Pigment.Blue,"농도 장인","깊은 파랑","타이밍 성공 시 농도 +10%","심해 파동",PainterPassive.DeepBlue),
            new PainterDefinition(7,"해온",Pigment.Blue,"제어 번짐","밀물","반응 시 대상의 다음 피해 3 감소","밀물 소용돌이",PainterPassive.Undertow),
            new PainterDefinition(8,"이안",Pigment.Blue,"밑그림 장인","첫 물결","빈 적에게 파랑을 칠하면 농도 +15%","번개 세필",PainterPassive.Ripple),
            new PainterDefinition(9,"소이",Pigment.White,"전체 회복","따뜻한 여백","반응 시 모든 생존 아군 체력 +2","하얀 꽃비",PainterPassive.Tender),
            new PainterDefinition(10,"루나",Pigment.White,"혼색 충전","프리즘","혼색 시 자신의 충전 +15","달빛 스펙트럼",PainterPassive.Prism),
            new PainterDefinition(11,"모네",Pigment.White,"연속 스킬","앙코르","스킬 사용 후 자신의 충전 25 회수","캔버스 오로라",PainterPassive.Encore),
            new PainterDefinition(12,"호박",Pigment.Orange,"잔불 축적","오래 타는 물감","주황 반응의 잔불 피해 +2","타오르는 서명",PainterPassive.Kindle),
            new PainterDefinition(13,"타래",Pigment.Orange,"잔불 회수","재의 순환","잔불이 있는 적을 때리면 충전 +10","재빛 붓질",PainterPassive.Cinder),
            new PainterDefinition(14,"새봄",Pigment.Green,"흡수 회복","새싹","반응 시 자신 체력 +3","새싹의 포옹",PainterPassive.Sprout),
            new PainterDefinition(15,"수풀",Pigment.Green,"축적 방어","숲의 지붕","같은 색 누적 시 모든 생존 아군 보호막 +1","녹음의 장막",PainterPassive.Canopy),
            new PainterDefinition(16,"자운",Pigment.Purple,"약점 각인","깊은 균열","반응의 다음 타격 약점 +4","균열의 이름",PainterPassive.Engrave),
            new PainterDefinition(17,"비올",Pigment.Purple,"잔색 설계","마르지 않는 색","혼색 후 자신의 색 10%를 남김","보랏빛 밑칠",PainterPassive.Alchemy)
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

namespace ProjectDWBaseline.Combat
{
    // Resolution plans the complete action; playback delivers each recipient's values once.
    public sealed class CombatImpactPlayback
    {
        readonly CombatModel model;
        readonly int[] enemyHealth,allyHealth,allyShield,allyCharge;
        readonly EnemyEffectState[] enemyEffects;
        IReadOnlyList<TurnResult> steps;
        bool[] targets;
        bool[][] splashes,allies;
        StrikeImpact contact;
        bool contactApplied;
        bool[] contactSplashes,contactAllies;

        public CombatImpactPlayback(CombatModel model)
        {
            this.model=model;
            enemyHealth=new int[model.Enemies.Count];
            enemyEffects=new EnemyEffectState[model.Enemies.Count];
            allyHealth=new int[model.Painters.Count]; allyShield=new int[allyHealth.Length]; allyCharge=new int[allyHealth.Length];
            for(int i=0;i<enemyHealth.Length;i++)
            { enemyHealth[i]=model.Enemies[i].Health; enemyEffects[i]=new EnemyEffectState(model.Enemies[i]); }
            for(int i=0;i<allyHealth.Length;i++)
            { allyHealth[i]=model.Painters[i].Health; allyShield[i]=model.Painters[i].Shield; allyCharge[i]=model.Painters[i].Charge; }
        }

        public void Defer(TurnResult result)
        {
            if(steps!=null) throw new InvalidOperationException("Impact plan already deferred.");
            contact=result.Contact;
            contactSplashes=new bool[contact?.Result.Splashes.Count ?? 0];contactAllies=new bool[contact?.Result.Allies.Count ?? 0];
            steps=result.Steps.Count>0 ? result.Steps : new[]{result};
            targets=new bool[steps.Count]; splashes=new bool[steps.Count][]; allies=new bool[steps.Count][];
            for(int i=0;i<steps.Count;i++)
            { splashes[i]=new bool[steps[i].Splashes.Count]; allies[i]=new bool[steps[i].Allies.Count]; }
            for(int i=0;i<enemyHealth.Length;i++)
            { model.Enemies[i].Health=enemyHealth[i]; enemyEffects[i].ApplyTo(model.Enemies[i]); }
            for(int i=0;i<allyHealth.Length;i++)
            {
                var painter=model.Painters[i]; painter.Health=allyHealth[i]; painter.Shield=allyShield[i];
                painter.Charge=result.Source==AttackSource.Skill && result.ActorIndex==i ? Math.Max(0,allyCharge[i]-painter.Definition.SkillCost) : allyCharge[i];
            }
        }

        public bool ApplyContact()
        {
            if(steps==null || contact==null || contactApplied)return false;
            contactApplied=true;
            var strike=contact.Result;var target=model.Enemies[strike.TargetIndex];
            target.Health=Math.Max(0,target.Health-strike.Outgoing);strike.TargetEffects?.ApplyTo(target);
            return true;
        }
        public bool ApplyContactSplash(int index)
        {
            if(!contactApplied || contact==null || index<0 || index>=contactSplashes.Length || contactSplashes[index])return false;
            contactSplashes[index]=true;var splash=contact.Result.Splashes[index];var target=model.Enemies[splash.TargetIndex];
            target.Health=Math.Max(0,target.Health-splash.Damage);splash.Effects?.ApplyTo(target);return true;
        }
        public bool ApplyContactAlly(int painterIndex)
        {
            if(!contactApplied || contact==null)return false;
            for(int i=0;i<contact.Result.Allies.Count;i++)
            {
                var ally=contact.Result.Allies[i];if(ally.PainterIndex!=painterIndex || contactAllies[i])continue;
                contactAllies[i]=true;var painter=model.Painters[painterIndex];
                painter.Health=Math.Min(PainterState.MaxHealth,painter.Health+ally.Healing);painter.Shield+=ally.Shield;painter.GainCharge(ally.Charge);return true;
            }
            return false;
        }
        public bool ApplyTarget(int step)
        {
            if(steps==null || contact!=null && !contactApplied || step<0 || step>=steps.Count || targets[step]) return false;
            targets[step]=true;
            var hit=steps[step]; var target=model.Enemies[hit.TargetIndex];
            target.Health=Math.Max(0,target.Health-hit.Outgoing);
            hit.TargetEffects?.ApplyTo(target);
            return true;
        }

        public bool ApplySplash(int step,int splash)
        {
            if(steps==null || step<0 || step>=steps.Count || splash<0 || splash>=splashes[step].Length || splashes[step][splash]) return false;
            splashes[step][splash]=true;
            var hit=steps[step].Splashes[splash]; var target=model.Enemies[hit.TargetIndex];
            target.Health=Math.Max(0,target.Health-hit.Damage);
            hit.Effects?.ApplyTo(target);
            return true;
        }

        public bool ApplyAlly(int step,int painterIndex)
        {
            if(steps==null || step<0 || step>=steps.Count) return false;
            for(int i=0;i<steps[step].Allies.Count;i++)
            {
                var impact=steps[step].Allies[i]; if(impact.PainterIndex!=painterIndex || allies[step][i]) continue;
                allies[step][i]=true;
                var painter=model.Painters[painterIndex];
                painter.Health=Math.Min(PainterState.MaxHealth,painter.Health+impact.Healing);
                painter.Shield+=impact.Shield; painter.GainCharge(impact.Charge);
                return true;
            }
            return false;
        }
    }
}
public static class BaselineProbe
{
 public static object Run()
 {
  var m=new ProjectDWBaseline.Combat.CombatModel();m.SetParty(new[]{0,3,6,9});m.StartBattle();int start=m.ActionsRemaining;
  m.Painters[0].Charge=100;m.SelectPainter(0);m.BeginTiming(true);m.TryResolve(ProjectDWBaseline.Combat.TimingGrade.Perfect,out var result,ProjectDWBaseline.Combat.AttackSource.Skill);
  return new{baseCommit="3cfdcc84d09549dd6d027be1cff815f86b7902fe",openingActions=start,afterSkillActions=m.ActionsRemaining,skillCharge=m.Painters[0].Charge,selectedAfterAction=m.SelectedPainterIndex};
 }
}