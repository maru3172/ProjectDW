// File: Assets/ProjectDW/Scripts/Combat/CombatController.cs
// Target: Unity 6000.7.0f1 / Windows x64 / Input System 6.7.0.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using ProjectDW.Presentation;
using ProjectDW.UI;

namespace ProjectDW.Combat
{
    public sealed class AttackBeatTiming
    {
        double started,pauseAt;
        bool paused;
        public bool Open { get; private set; }
        public int Part { get; private set; }
        public double Target { get; private set; }
        public TimingGrade? Grade { get; private set; }
        public Action Changed;
        public double Elapsed => Math.Max(0,(paused ? pauseAt : Time.unscaledTimeAsDouble)-started);
        public double End => Target+CombatModel.GoodWindow;
        // AutoGrade: after a Perfect first hit the follow-ups land by themselves on the beat with this grade.
        public TimingGrade? AutoGrade { get; set; }
        public bool Awaiting => Open && !Grade.HasValue && !AutoGrade.HasValue;
        // A press lands at once (no wait for the contact time); an auto beat lands on its target.
        public bool Ready => Open && (Grade.HasValue || AutoGrade.HasValue && Elapsed>=Target || Elapsed>=End);
        public void Begin(int part,double target){Begin(part,target,Time.unscaledTimeAsDouble);}
        // startedAt lets a follow-up beat count from the previous contact, so a hit-stop never pushes the rhythm back.
        public void Begin(int part,double target,double startedAt){Part=part;Target=target;started=Math.Min(startedAt,Time.unscaledTimeAsDouble);Grade=null;Open=true;Changed?.Invoke();}
        public void Submit(){if(!Awaiting || Elapsed>=End)return;Grade=CombatModel.JudgeAt(Elapsed,Target);Changed?.Invoke();}
        public void Finish(){Grade=Grade ?? AutoGrade ?? TimingGrade.Miss;Open=false;Changed?.Invoke();}
        public void Cancel(){Open=false;Grade=null;Changed?.Invoke();}
        public void SetPaused(bool value)
        {if(paused==value)return;if(value)pauseAt=Time.unscaledTimeAsDouble;else started+=Time.unscaledTimeAsDouble-pauseAt;paused=value;}
    }
    [DisallowMultipleComponent]
    public sealed class CombatController : MonoBehaviour
    {
        [SerializeField] BattleStage stage;
        [SerializeField] BattleHud hud;
        [SerializeField] CinemachineCamera cameraRig;
        public CombatModel Model { get; } = new CombatModel(Environment.TickCount);
        public BattleStage Stage => stage;
        public event Action Changed;
        public bool Paused { get; private set; }
        public bool SoundEnabled { get; private set; } = true;
        public string LastMessage { get; private set; } = "색을 채우거나 섞어 터뜨리세요.";
        public string LastJudgment { get; private set; } = "";
        public MixRecipe AppliedPaint { get; private set; }
        public int FocusedColor { get; private set; }
        public int ResolvedTurns { get; private set; }
        public int ActivePainterIndex { get; private set; } = -1;
        public MixReaction DisplayedReaction { get; private set; }
        public string CurrentActionText
        {
            get
            {
                if(!string.IsNullOrEmpty(specialAction)) return specialAction;
                if(attackBeat.Open && activeCombo!=null)return $"{Model.Painters[ActivePainterIndex].Name} · {attackBeat.Part+1}/{activeCombo.HitCount}타";
                if(Model.Phase==BattlePhase.Enemy) return $"적 공격 · {Model.ActingEnemy.Name} → {Model.Defender.Name} · {Model.Intent.Name}";
                if(Model.Phase==BattlePhase.Resolving)
                    return ActivePainterIndex>=0 ? $"공격 중 · {Model.Painters[ActivePainterIndex].Name} → {Model.Target.Name}" : $"{(AppliedPaint!=null ? "효과 발동" : "물감 누적")} · {Model.Target.Name}";
                if(Model.SelectedPainter!=null) return $"{(Model.Phase==BattlePhase.Timing ? "공격 준비" : "선택")} · {Model.SelectedPainter.Name} → {Model.Target.Name}";
                return Model.Phase==BattlePhase.RoundCleared ? "라운드 완료" : Model.Finished ? "전투 종료" : "공격할 화가와 대상을 선택하세요";
            }
        }
        public double TimingElapsed => Math.Max(0, (Paused ? pauseAt : Time.unscaledTimeAsDouble) - timingStarted);
        public bool AwaitingAttackInput => Model.Phase == BattlePhase.Timing && !pendingGrade.HasValue || attackBeat.Awaiting;
        public bool AwaitingDefenseInput => defenseWindowOpen && Model.CanDefend && !defenseGrade.HasValue;
        public double EnemyElapsed => Math.Max(0, (Paused ? pauseAt : Time.unscaledTimeAsDouble) - enemyStarted);
        readonly AttackBeatTiming attackBeat=new AttackBeatTiming();
        ComboAttackPlayback activeCombo;
        public double AttackElapsed => attackBeat.Open ? attackBeat.Elapsed : TimingElapsed;
        public double AttackTargetSeconds => attackBeat.Open ? attackBeat.Target : Model.SelectedPainter?.Definition.AttackContactSeconds ?? CombatModel.TargetSeconds;
        public int AttackPart => attackBeat.Open ? attackBeat.Part : 0;
        bool usingSkill;
        string specialAction;
        double timingStarted;
        double enemyStarted;
        TimingGrade? pendingGrade;
        TimingGrade? defenseGrade;
        bool defenseWindowOpen;
        AudioSource sfx, ambient, comboSfx;
        int comboStreak;
        readonly List<AudioClip> clips=new List<AudioClip>();
        AudioClip click, hit, skillHit,burstHit,pureBurst,criticalHit,shieldHit,shieldBreak,enemyHit, parry,blockHit,parrySnap, win, brushSnap;
        public void Configure(BattleStage battleStage,BattleHud battleHud,CinemachineCamera rig)
        { stage=battleStage; hud=battleHud; cameraRig=rig; }
        void Start()
        {
            if(!stage || !hud) { Debug.LogError("[ProjectDW] Prototype references are missing.",this); enabled=false; return; }
            attackBeat.Changed=()=>{if(attackBeat.Awaiting)LastJudgment="";Refresh();};
            Model.SetParty(FormationScreen.SelectedParty);
            Model.SetMap(stage.Map);
            Model.StartBattle();
            stage.UpdateSpatialCamera(cameraRig,Model,true);
            CreateAudio(); hud.Initialize(this); stage.SetParty(Model.Palette,Model.Party); stage.SetEncounter(Model); SelectNextPainter(); Refresh();
        }
        void Update()
        {
            var keyboard=Keyboard.current; var pad=Gamepad.current;
            bool pause=(keyboard?.pKey.wasPressedThisFrame??false)||(pad?.startButton.wasPressedThisFrame??false);
            if(pause) SetPaused(!Paused);
            if(Paused) return;
            bool timingKey = (keyboard?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if(attackBeat.Open)
            {if(timingKey)QueueAttackInput();}
            else if(Model.Phase==BattlePhase.Timing)
            {
                double elapsed=TimingElapsed;
                if (timingKey) QueueAttackInput();
                stage.PosePlayerSwing(elapsed, AwaitingAttackInput);
                // The press is the contact: resolve as soon as a grade is queued (the grade still comes from the press time).
                if (pendingGrade.HasValue)
                    Resolve(pendingGrade.Value);
                else if (elapsed >= AttackTargetSeconds+CombatModel.GoodWindow)
                    Resolve(TimingGrade.Miss);
            }
            else if (Model.Phase == BattlePhase.Enemy)
            {
                if (timingKey) QueueDefenseInput();
            }
            else if(Model.Phase!=BattlePhase.Resolving)
            {
                bool left=(keyboard?.leftArrowKey.wasPressedThisFrame??false)||(pad?.dpad.left.wasPressedThisFrame??false);
                bool right=(keyboard?.rightArrowKey.wasPressedThisFrame??false)||(pad?.dpad.right.wasPressedThisFrame??false);
                if(left||right) CyclePainter(left?-1:1);
                bool select=(keyboard?.enterKey.wasPressedThisFrame??false)||(pad?.buttonSouth.wasPressedThisFrame??false);
                if(select) Proceed();
                if((keyboard?.spaceKey.wasPressedThisFrame??false)||(pad?.buttonWest.wasPressedThisFrame??false)) Proceed();
                if((keyboard?.escapeKey.wasPressedThisFrame??false)||(pad?.buttonEast.wasPressedThisFrame??false)) Back();
                if(pad?.buttonNorth.wasPressedThisFrame??false) UseSkill();
                if(keyboard!=null)
                {
                    if(keyboard.fKey.wasPressedThisFrame) UseSkill();
                    if(keyboard.qKey.wasPressedThisFrame) CycleTarget(-1);
                    if(keyboard.eKey.wasPressedThisFrame) CycleTarget(1);
                    bool quick=keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                    if(keyboard.digit1Key.wasPressedThisFrame) {if(quick)QuickAttack(0);else ChoosePainter(0);}
                    if(keyboard.digit2Key.wasPressedThisFrame) {if(quick)QuickAttack(1);else ChoosePainter(1);}
                    if(keyboard.digit3Key.wasPressedThisFrame) {if(quick)QuickAttack(2);else ChoosePainter(2);}
                    if(keyboard.digit4Key.wasPressedThisFrame) {if(quick)QuickAttack(3);else ChoosePainter(3);}
                }
            }
            if(cameraRig)
            {
                stage.UpdateSpatialCamera(cameraRig,Model);
            }
        }
        public void ChooseColor(Pigment color)
        {
            if(Paused) return;
            if(!Model.ToggleColor(color)) return;
            FocusedColor=Model.SelectedPainterIndex; Play(click);
            Refresh();
        }
        public void ChoosePainter(int index)
        {
            if(Paused || !Model.SelectPainter(index)) return;
            FocusedColor=index; Play(click); Refresh();
        }
        public void CyclePainter(int direction)
        {
            if(Paused || Model.Phase!=BattlePhase.Choose) return;
            for(int i=1;i<=Model.Painters.Count;i++)
            {
                int index=(FocusedColor+i*direction+Model.Painters.Count*2)%Model.Painters.Count;
                if(Model.CanSelectPainter(index)) { ChoosePainter(index); return; }
            }
        }
        public void UseSkill()
        {
            if(Paused || !Model.CanUseSkill(Model.SelectedPainterIndex))return;
            usingSkill=true;Proceed();
        }
        public void QuickAttack(int index)
        {if(!Paused && Model.CanAct(index)){ChoosePainter(index);Proceed();}}
        public void QuickSkill(int index)
        {if(!Paused && Model.CanUseSkill(index)){ChoosePainter(index);UseSkill();}}
        public void ChooseRecipe(int index)
        {
            if(Paused || index<0 || index>=CombatModel.Recipes.Count || !Model.SelectRecipe(CombatModel.Recipes[index])) return;
            Play(click); Refresh();
        }
        public void ChooseTarget(int index)
        { if(Paused || !Model.SelectTarget(index)) return; stage.SelectEnemy(index); Play(click); Refresh(); }
        void CycleTarget(int direction)
        {
            for(int i=1;i<=Model.Enemies.Count;i++)
            {
                int index=(Model.TargetIndex+i*direction+Model.Enemies.Count)%Model.Enemies.Count;
                if(Model.Enemies[index].Alive) { ChooseTarget(index); return; }
            }
        }
        void SelectNextPainter()
        {
            if(Model.Selected.Count != 0) return;
            FocusedColor=-1;
        }
        public void Wait()
        {
            if(Paused || !Model.Wait()) return;
            LastMessage="붓을 쉬며 물감 농도를 유지합니다.";
            StartCoroutine(Present(default, false));
        }
        public void Proceed()
        {
            if(Paused) return;
            if(attackBeat.Open){QueueAttackInput();return;}
            if(Model.Phase==BattlePhase.Choose && Model.ActionsRemaining==0 && !usingSkill) { EndPlayerTurn(); return; }
            if(Model.Phase==BattlePhase.Choose && Model.BeginTiming(usingSkill))
            {
                timingStarted = Time.unscaledTimeAsDouble;
                pendingGrade = null;
                LastJudgment = "";
                LastMessage = "붓이 앞으로 휘둘러질 때 Space / A";
                stage.BeginPlayerSwing(Model.Selected[0], Model.Intent,Model.SelectedPainterIndex,usingSkill);
                Refresh();
            }
            else if(Model.Phase==BattlePhase.Timing) QueueAttackInput();
            else if(Model.Phase==BattlePhase.Enemy) QueueDefenseInput();
            else if(Model.Phase==BattlePhase.RoundCleared)
            {
                if(!Model.AdvanceRound()) return;
                AppliedPaint=null; LastJudgment="";
                LastMessage=$"{Model.Round}라운드 · {(Model.IsBossRound ? Model.Location.Boss : "잡몹전")}";
                stage.SetEncounter(Model); SelectNextPainter(); Refresh();
            }
            else if(Model.Finished) Restart(false);
        }
        public void EndPlayerTurn()
        {
            if(Paused || !Model.EndPlayerTurn()) return;
            LastMessage="스킬 게이지를 남기고 턴을 마칩니다.";
            Refresh(); StartCoroutine(Present(default,false));
        }
        void QueueAttackInput()
        {
            if(attackBeat.Open)
            {
                bool wasAwaiting=attackBeat.Awaiting;attackBeat.Submit();
                if(wasAwaiting && attackBeat.Grade.HasValue)ConfirmPress(attackBeat.Grade.Value);
                return;
            }
            if (!AwaitingAttackInput || TimingElapsed >= AttackTargetSeconds+CombatModel.GoodWindow) return;
            pendingGrade = CombatModel.JudgeAt(TimingElapsed,AttackTargetSeconds);
            ConfirmPress(pendingGrade.Value);
            Refresh();
        }
        // Immediate feel on the press itself; the judged grade and the contact time stay exactly as before.
        void ConfirmPress(TimingGrade grade)
        {
            int actor=ActivePainterIndex>=0 ? ActivePainterIndex : Model.SelectedPainterIndex;
            stage.ConfirmSwingInput(actor,grade);
            if(SoundEnabled && sfx && brushSnap)sfx.PlayOneShot(brushSnap,grade==TimingGrade.Perfect ? .9f : grade==TimingGrade.Good ? .6f : .3f);
        }
        void QueueDefenseInput()
        {
            if (!AwaitingDefenseInput || EnemyElapsed >= CombatModel.EnemyContactSeconds + CombatModel.GoodWindow) return;
            defenseGrade = CombatModel.JudgeDefense(EnemyElapsed);
            Refresh();
        }
        public void Back()
        {
            if(Paused) { SetPaused(false); return; }
            if(Model.CancelLastColor()) Refresh(); else if(Model.Finished) Restart(true);
        }
        void Resolve(TimingGrade grade)
        {
            stage.PosePlayerSwing(AttackTargetSeconds,false);
            var combo=new ComboAttackPlayback(Model);
            if(!combo.TryBegin(grade,usingSkill,out var result))return;
            usingSkill=false;activeCombo=combo;attackBeat.Cancel();attackBeat.AutoGrade=grade==TimingGrade.Perfect ? TimingGrade.Perfect : (TimingGrade?)null;ActivePainterIndex=result.ActorIndex;ResolvedTurns++;
            AppliedPaint=null;LastJudgment="";LastMessage=$"{Model.Painters[result.ActorIndex].Name} · 1/{combo.HitCount}타";
            Refresh();StartCoroutine(Present(result,true,null,combo));
        }
        bool ApplyComboHit(ComboAttackPlayback combo,int part)
        {
            var grade=part==0 ? combo.FirstGrade : attackBeat.Grade ?? TimingGrade.Miss;
            if(!combo.ApplyHit(part,grade,out var fragment))return false;
            // Each consecutive Perfect in one combo rings a step higher.
            comboStreak=part==0 ? (grade==TimingGrade.Perfect ? 1 : 0) : grade==TimingGrade.Perfect ? comboStreak+1 : 0;
            if(comboStreak>=2 && SoundEnabled && comboSfx && brushSnap){comboSfx.pitch=1+.1f*Mathf.Min(comboStreak-1,4);comboSfx.PlayOneShot(brushSnap,.75f);}
            LastJudgment=grade==TimingGrade.Perfect ? "Perfect!" : grade==TimingGrade.Good ? "Good" : "Miss";
            LastMessage=$"{part+1}/{combo.HitCount}타 · {fragment.Outgoing} 피해";
            if(combo.Complete)ApplyContact(combo.Result,combo.Delivery,true,fragment);
            else
            {
                var reaction=combo.PendingReaction;if(reaction!=null)stage.PrepareStackPreview(fragment.TargetIndex,reaction);
                hud.ShowImpact(fragment,false);PlayImpact(fragment,false);Refresh();
            }
            return Model.Enemies[fragment.TargetIndex].Alive;
        }
        void ApplyContact(TurnResult result,CombatImpactPlayback impacts,bool delivered=false,TurnResult? fragment=null)
        {
            if(result.Source==AttackSource.Skill)
            {
                var strike=result.Contact?.Result ?? (result.Steps.Count>0 ? result.Steps[0] : result);
                int skillArmor=Model.Enemies[strike.TargetIndex].IceArmor;
                if(result.Reaction!=null)stage.PrepareStackPreview(strike.TargetIndex,result.Reaction);
                if(!delivered && !(result.Contact!=null ? impacts.ApplyContact() : impacts.ApplyTarget(0)))return;
                if(skillArmor>0 && Model.Enemies[strike.TargetIndex].IceArmor==0)stage.ShowEnemyArmorBreak(strike.TargetIndex);
                hud.ShowImpact(fragment ?? strike,false);ShowPassive(strike);PlayImpact(fragment ?? strike);
                stage.ShowSkillContactPaint(strike,splash=>
                {
                    var hit=strike.Splashes[splash];int splashArmor=Model.Enemies[hit.TargetIndex].IceArmor;
                    if(!(result.Contact!=null ? impacts.ApplyContactSplash(splash) : impacts.ApplySplash(0,splash)))return;
                    if(splashArmor>0 && Model.Enemies[hit.TargetIndex].IceArmor==0)stage.ShowEnemyArmorBreak(hit.TargetIndex);
                    hud.ShowSplashImpact(hit);
                });
                Refresh();return;
            }
            if(result.Reaction!=null)
            {
                if(result.Contact!=null && impacts!=null)
                {
                    int contactArmor=Model.Enemies[result.TargetIndex].IceArmor;
                    stage.PrepareStackPreview(result.TargetIndex,result.Reaction);
                    if(!delivered && !impacts.ApplyContact())return;
                    if(contactArmor>0 && Model.Enemies[result.TargetIndex].IceArmor==0)stage.ShowEnemyArmorBreak(result.TargetIndex);
                    var strike=result.Contact.Result;
                    foreach(var ally in strike.Allies)if(impacts.ApplyContactAlly(ally.PainterIndex) && !string.IsNullOrEmpty(strike.PassiveTriggered))
                    {stage.ShowAllyEffect(strike,ally.PainterIndex);hud.ShowAllyImpact(ally,Palette.PigmentColor(strike.Actor),false);}
                    hud.ShowImpact(fragment ?? strike,false);ShowPassive(strike);PlayImpact(fragment ?? strike);Refresh();
                }
                stage.PrepareStackPreview(result.TargetIndex,result.Reaction);return;
            }
            if(result.Source==AttackSource.Skill || impacts==null) return;
            int armor=Model.Enemies[result.TargetIndex].IceArmor;
            if(!delivered && !impacts.ApplyTarget(0)) return;
            if(armor>0 && Model.Enemies[result.TargetIndex].IceArmor==0) stage.ShowEnemyArmorBreak(result.TargetIndex);
            var first=result.Steps.Count>0 ? result.Steps[0] : result;
            foreach(var ally in first.Allies) if(impacts.ApplyAlly(0,ally.PainterIndex) && !string.IsNullOrEmpty(first.PassiveTriggered))
            {stage.ShowAllyEffect(first,ally.PainterIndex);hud.ShowAllyImpact(ally,Palette.PigmentColor(first.Actor),false);}
            hud.ShowImpact(fragment ?? first,false); ShowPassive(first); PlayImpact(fragment ?? first); Refresh();
        }
        void ShowPassive(TurnResult result)
        {
            if(string.IsNullOrEmpty(result.PassiveTriggered))return;
            stage.ShowPassive(result);hud.ShowPassive(result.ActorIndex);
        }
        IEnumerator PresentEffects(TurnResult result,CombatImpactPlayback impacts)
        {
            bool accumulating=result.Reaction==null && result.Source!=AttackSource.Skill;
            if(accumulating) yield break;
            var steps=result.Steps.Count>0 ? result.Steps : new[]{result};
            var previewedTargets=new HashSet<int>();
            var hiddenTargets=new HashSet<int>();
            bool PreviewOnce(int target) => previewedTargets.Add(target);
            if(result.Contact!=null && result.Source==AttackSource.Skill)
            {
                var strike=result.Contact.Result;
                void SkillSplash(int splash)
                {
                    var hit=strike.Splashes[splash];int armor=Model.Enemies[hit.TargetIndex].IceArmor;
                    if(!impacts.ApplyContactSplash(splash))return;
                    if(armor>0 && Model.Enemies[hit.TargetIndex].IceArmor==0)stage.ShowEnemyArmorBreak(hit.TargetIndex);
                    if(hit.Reaction!=null){hiddenTargets.Add(hit.TargetIndex);stage.SetStackHidden(hit.TargetIndex,true);}
                    hud.ShowSplashImpact(hit);Refresh();
                }
                void SkillAlly(int painter)
                {
                    if(!impacts.ApplyContactAlly(painter))return;
                    stage.ShowAllyEffect(strike,painter);
                    foreach(var ally in strike.Allies)if(ally.PainterIndex==painter)hud.ShowAllyImpact(ally,Palette.PigmentColor(strike.Actor));
                    Refresh();
                }
                yield return stage.PlayPlayerEffect(strike,true,Model.Enemies[strike.TargetIndex].PaintPercent,null,SkillSplash,SkillAlly,PreviewOnce,true);
            }
            for(int i=0;i<steps.Count;i++)
            {
                int index=i; var step=steps[i];
                DisplayedReaction=i<steps.Count-1 ? step.Reaction : null;
                if(step.Reaction!=null)
                {
                    LastJudgment="";
                    LastMessage=$"{Model.Painters[result.ActorIndex].Name} → {Model.Enemies[result.TargetIndex].Name} · {i+1}/{steps.Count}연쇄 · {step.Recipe.Name} · {step.Outgoing} 피해";
                }
                Refresh();
                void TargetImpact()
                {
                    int armor=Model.Enemies[step.TargetIndex].IceArmor;
                    if(!impacts.ApplyTarget(index)) return;
                    if(armor>0 && Model.Enemies[step.TargetIndex].IceArmor==0) stage.ShowEnemyArmorBreak(step.TargetIndex);
                    if(step.Reaction!=null)
                    {hiddenTargets.Add(step.TargetIndex);stage.SetStackHidden(step.TargetIndex,true);}
                    hud.ShowImpact(step,false); ShowPassive(step); PlayImpact(step); Refresh();
                }
                void SplashImpact(int splash)
                {
                    int targetIndex=step.Splashes[splash].TargetIndex;
                    int armor=Model.Enemies[targetIndex].IceArmor;
                    if(!impacts.ApplySplash(index,splash)) return;
                    if(armor>0 && Model.Enemies[targetIndex].IceArmor==0) stage.ShowEnemyArmorBreak(targetIndex);
                    if(step.Splashes[splash].Reaction!=null)
                    {
                        int target=step.Splashes[splash].TargetIndex;
                        hiddenTargets.Add(target); stage.SetStackHidden(target,true);
                    }
                    hud.ShowSplashImpact(step.Splashes[splash]);
                    if(SoundEnabled && sfx)
                    {
                        var reaction=step.Splashes[splash].Reaction;
                        if(reaction!=null && burstHit)sfx.PlayOneShot(burstHit,new ReactionFeedbackProfile(reaction).Sound);
                        else if(hit)sfx.PlayOneShot(hit,.6f);
                    }
                    Refresh();
                }
                void AllyImpact(int painter)
                {
                    if(!impacts.ApplyAlly(index,painter)) return;
                    stage.ShowAllyEffect(step,painter);
                    foreach(var ally in step.Allies) if(ally.PainterIndex==painter)
                        hud.ShowAllyImpact(ally,step.Reaction!=null ? Palette.ReactionColor(step.Reaction) : Palette.PigmentColor(step.Actor));
                    Refresh();
                }
                yield return stage.PlayPlayerEffect(step,true,Model.Enemies[step.TargetIndex].PaintPercent,TargetImpact,SplashImpact,AllyImpact,PreviewOnce,step.Source==AttackSource.Skill && step.Reaction==null);
            }
            foreach(int target in hiddenTargets) stage.SetStackHidden(target,false);
            Refresh();
        }
        IEnumerator Present(TurnResult result, bool showAttack = true,CombatImpactPlayback impacts=null,ComboAttackPlayback combo=null)
        {
            if(showAttack)
            {
                yield return stage.FinishPlayerSwing(result,null,combo!=null ? (part,count)=>ApplyComboHit(combo,part) : null,combo!=null ? ()=>combo.LastHit : null,combo!=null ? attackBeat : null);
                if(combo!=null){result=combo.Result;impacts=combo.Delivery;activeCombo=null;attackBeat.Cancel();AppliedPaint=result.Recipe;}
                ActivePainterIndex=-1;
                Refresh();
                yield return PresentEffects(result,impacts);
                if(result.Source!=AttackSource.Counter && Model.CanEnemyRiposte(result.TargetIndex,result.ActorIndex))
                {
                    specialAction=$"가시 반격 · {Model.Enemies[result.TargetIndex].Name} → {Model.Painters[result.ActorIndex].Name}";
                    LastMessage="가시 반격! · 준비 전조가 있던 적은 생존하면 한 번 반격합니다.";Refresh();
                    yield return stage.PlayEnemyRiposte(result.TargetIndex,result.ActorIndex,()=>
                    {
                        if(!Model.ApplyEnemyRiposte(result.TargetIndex,result.ActorIndex,out int damage,out int absorbed)) return false;
                        if(absorbed>0) {stage.ShowShieldAbsorption(result.ActorIndex,absorbed);hud.ShowShieldAbsorption(result.ActorIndex,absorbed);Play(Model.Painters[result.ActorIndex].Shield==0 ? shieldBreak : shieldHit);}
                        stage.ShowReceivedHit(result.ActorIndex,damage,TimingGrade.Miss,false);
                        LastMessage=$"가시 반격 · 체력 피해 {damage}"+(absorbed>0 ? $" · 보호막 {absorbed} 흡수" : "");
                        Play(damage>0 ? enemyHit : click);Refresh();return true;
                    });
                    specialAction=null;
                }
            }
            while(Paused) yield return null;
            DisplayedReaction=null; ActivePainterIndex=-1;
            yield return stage.PlayDefeats(Model);
            Model.CompletePlayerAction();
            stage.SyncEnemies(Model);
            while (Model.Phase == BattlePhase.Enemy)
            {
                var intent = Model.Intent;
                stage.SelectEnemy(IndexOfActingEnemy());
                var defender=Model.Defender;
                stage.SetDefender(Model.DefenderIndex);
                var enemyResult=new TurnResult(null,TimingGrade.Miss,0,Model.IncomingDamage,0,Model.ActingEnemy.Stopped,false,defender.Color,IndexOfActingEnemy(),actorIndex:Model.DefenderIndex);
                defenseWindowOpen=true;
                enemyStarted = Time.unscaledTimeAsDouble;
                defenseGrade = null;
                LastJudgment = "";
                LastMessage = $"{Model.ActingEnemy.Name} → {defender.Name} · {intent.Name}";
                Refresh();
                var defense = TimingGrade.Miss;
                bool impactDelivered = false;
                TimingGrade ApplyImpact()
                {
                    impactDelivered = true;
                    return defense = OnEnemyImpact(intent, enemyResult);
                }
                yield return stage.PlayEnemyAction(intent, enemyResult, () => EnemyElapsed, () => AwaitingDefenseInput, ApplyImpact);
                while (Paused) yield return null;
                if (!impactDelivered) ApplyImpact();
                if (defense != TimingGrade.Miss && !intent.Ranged && Model.ActingEnemy.Alive)
                {
                    CombatImpactPlayback counterImpacts=null;
                    yield return stage.PlayCounter(enemyResult, () =>
                    {
                        var playback=new CombatImpactPlayback(Model);
                        if (!Model.ApplyCounter(out var counter)) return default;
                        playback.Defer(counter); counterImpacts=playback;
                        LastMessage = $"반격 · {counter.Outgoing} 피해";
                        Refresh();
                        return counter;
                    },counter=>ApplyContact(counter,counterImpacts),counter=>PresentEffects(counter,counterImpacts));
                }
                yield return stage.PlayDefeats(Model);
                Model.CompleteResolution();
                stage.SyncEnemies(Model);
            }
            if(Model.Finished)
            {
                LastMessage=Model.Phase==BattlePhase.Won?$"{Model.Location.Name}의 세 라운드를 모두 그려냈어요.":"원정대가 쓰러졌어요. 다시 준비해 볼까요?";
                if(Model.Phase==BattlePhase.Won) Play(win);
            }
            else if(Model.Phase==BattlePhase.RoundCleared) LastMessage=$"{Model.Round}라운드 완료 · 다음 라운드에 생존한 화가 체력 +8";
            else if(Model.Phase==BattlePhase.Choose)
            {
                SelectNextPainter(); stage.SelectEnemy(Model.TargetIndex);
            }
            Refresh();
        }
        int IndexOfActingEnemy()
        { for(int i=0;i<Model.Enemies.Count;i++) if(ReferenceEquals(Model.Enemies[i],Model.ActingEnemy)) return i; return 0; }
        TimingGrade OnEnemyImpact(EnemyIntent intent, TurnResult result)
        {
            var defense = Model.CanDefend ? defenseGrade ?? TimingGrade.Miss : TimingGrade.Miss;
            int chargeBefore=Model.Defender.Charge;
            int shieldBefore=Model.Defender.Shield;
            int healthBefore=Model.Defender.Health;
            int enemyHealthBefore=Model.ActingEnemy.Health;
            double paintBefore=Model.ActingEnemy.PaintPercent;
            if (!Model.ApplyEnemyAction(defense)) return TimingGrade.Miss;
            defenseWindowOpen=false;
            int charged=Model.Defender.Charge-chargeBefore;
            if(charged>0)hud.ShowAllyImpact(new AllyImpact(Model.DefenderIndex,0,0,charged),Palette.SkillResource);
            double washed=paintBefore-Model.ActingEnemy.PaintPercent;
            if(washed>0){stage.ShowPaintWash(IndexOfActingEnemy());hud.ShowPaintWash(IndexOfActingEnemy(),washed);}
            int burnDamage=enemyHealthBefore-Model.ActingEnemy.Health;
            if(burnDamage>0) {stage.ShowBurnHit(IndexOfActingEnemy(),burnDamage);hud.ShowBurnHit(IndexOfActingEnemy(),burnDamage);}
            int absorbed=shieldBefore-Model.Defender.Shield;
            if(absorbed>0)
            {
                stage.ShowShieldAbsorption(Model.DefenderIndex,absorbed);
                hud.ShowShieldAbsorption(Model.DefenderIndex,absorbed);
                Play(Model.Defender.Shield==0 ? shieldBreak : shieldHit);
            }
            if(!intent.Guard && !result.Stopped) stage.ShowReceivedHit(Model.DefenderIndex,healthBefore-Model.Defender.Health,defense,intent.Ranged);
            if (defense != TimingGrade.Miss)
            {
                LastJudgment=defense==TimingGrade.Perfect ? "Perfect!" : "Good";
                LastMessage = intent.Ranged ? $"{Model.Defender.Name} · 막기!" : $"{Model.Defender.Name} · 패링 · {(defense==TimingGrade.Perfect ? "강한 반격!" : "반격!")}";
                if(charged>0)LastMessage+=$" · 충전 +{charged}";
                Play(intent.Ranged ? blockHit : parrySnap);
                if(SoundEnabled && sfx && parry)sfx.PlayOneShot(parry,(defense==TimingGrade.Perfect ? .8f : .5f)*(intent.Ranged ? .55f : 1));
            }
            else if (intent.Guard)
                LastMessage = result.BrokeGuard ? "잉크짐승의 껍질이 깨졌어요." : "잉크짐승이 껍질 속에 웅크렸어요.";
            else if (result.Stopped)
                { LastMessage = "저지 · "+intent.Name;if(intent.CleansesPaint)hud.ShowTacticalOutcome(IndexOfActingEnemy(),"지우기 저지 · 색 보존"); }
            else if (result.Incoming == 0)
                LastMessage = $"{intent.Name} · 피해를 막았어요.";
            else
                LastMessage = $"{intent.Name} · 받은 피해 {result.Incoming}";
            if(absorbed>0) LastMessage=$"{intent.Name} · 보호막 {absorbed} 흡수"+(result.Incoming>0 ? $" · 체력 피해 {result.Incoming}" : "");
            if (defense == TimingGrade.Miss && !intent.Guard)
            { if(healthBefore>Model.Defender.Health) Play(enemyHit);else if(absorbed==0) Play(click); }
            Refresh();
            return defense;
        }
        public void Restart(bool editPalette)
        {
            if (Paused || !Model.Finished) return;
            usingSkill=false;
            if (editPalette)
            {
                if (!FormationScreen.OpenFormation()) Debug.LogError("[ProjectDW] Formation scene is missing from the build.", this);
                return;
            }
            if (!Model.Restart(false)) return;
            LastMessage = $"같은 원정대로 {Model.Location.Name}에 다시 들어왔어요.";
            AppliedPaint = null;
            stage.ClearPaint();
            LastJudgment=""; ResolvedTurns=0; stage.SetParty(Model.Palette,Model.Party); stage.SetEncounter(Model); SelectNextPainter(); Play(click); Refresh();
        }
        public void ReturnToFormation()
        {
            if (!FormationScreen.OpenFormation()) Debug.LogError("[ProjectDW] Formation scene is missing from the build.", this);
        }
        public void SetPaused(bool paused)
        {
            // Do not alter global timeScale: timing and presentation use one local pause gate.
            if(Paused==paused) return;
            Paused=paused;attackBeat.SetPaused(paused);
            if(paused) pauseAt=Time.unscaledTimeAsDouble;
            else if(Model.Phase==BattlePhase.Timing) timingStarted+=Time.unscaledTimeAsDouble-pauseAt;
            else if(Model.Phase==BattlePhase.Enemy) enemyStarted+=Time.unscaledTimeAsDouble-pauseAt;
            if(stage) stage.SetPaused(paused); Refresh();
        }
        double pauseAt;
        public void ToggleSound()
        { SoundEnabled=!SoundEnabled; if(sfx) sfx.mute=!SoundEnabled; if(ambient) ambient.mute=!SoundEnabled; Refresh(); }
        void Refresh()
        {
            if(stage) stage.ShowPainterHealth(Model,FocusedColor);
            if(stage) stage.ShowEnemyHealth(Model);
            Changed?.Invoke();
        }
        // Synthesis is deterministic, so each waveform is generated once per session and reused by later battles.
        // Clips are still created per battle and destroyed in OnDestroy as before; only the sample data is shared.
        // The formation screen starts the synthesis on a worker thread (pure math, no Unity API) so the first
        // battle entry does not pay for it on the main thread.
        const int SampleRate=22050;
        static readonly object sampleLock=new object();
        static readonly Dictionary<string,float[]> synthesizedSamples=new Dictionary<string,float[]>();
        static Task audioPrewarm;
        static readonly (string label,Func<float[]> make)[] SoundBank=
        {
            ("Pigment selected",()=>SynthTone(880,.07f,1120)),
            ("Wet brush slap",()=>SynthPaint(.12f,1,1)),
            ("Diary complete",()=>SynthTone(523,.55f,1046)),
            ("Heavy paint slap",()=>SynthPaint(.17f,2,1.15f)),
            ("Wet pigment burst",()=>SynthPaint(.23f,3,1.35f)),
            ("Concentrated pigment rupture",()=>SynthPaint(.29f,10,1.3f,true)),
            ("Critical wet paint crack",()=>SynthPaint(.25f,7,1.4f)),
            ("Shield paint splash",()=>SynthPaint(.14f,4,.8f)),
            ("Shield paint rupture",()=>SynthPaint(.21f,5,1.1f)),
            ("Ink contact",()=>SynthPaint(.18f,6,1)),
            ("Brush parry",()=>SynthTone(1050,.16f,565)),
            ("Paint deflection tap",()=>SynthPaint(.14f,8,.8f)),
            ("Wet brush rebound",()=>SynthPaint(.16f,9,1.05f)),
            ("Brush snap",()=>SynthPaint(.07f,11,.7f)),
            ("Forest wind",SynthBed),
        };
        public static void PrewarmAudio()
        {
            if(audioPrewarm!=null) return;
            audioPrewarm=Task.Run(()=>{foreach(var sound in SoundBank) Samples(sound.label);});
        }
        static float[] Samples(string label)
        {
            lock(sampleLock) if(synthesizedSamples.TryGetValue(label,out var cached)) return cached;
            Func<float[]> make=null;
            foreach(var sound in SoundBank) if(sound.label==label){make=sound.make;break;}
            var samples=make();
            lock(sampleLock)
            {
                if(synthesizedSamples.TryGetValue(label,out var raced)) return raced;
                synthesizedSamples[label]=samples; return samples;
            }
        }
        AudioClip Clip(string label)
        {
            var samples=Samples(label);
            var clip=AudioClip.Create(label,samples.Length,1,SampleRate,false); clip.SetData(samples,0); clips.Add(clip); return clip;
        }
        static float[] SynthTone(float frequency,float seconds,float endFrequency)
        {
            const int rate=SampleRate; int count=(int)(seconds*rate); var samples=new float[count]; double phase=0;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)rate; float f=Mathf.Lerp(frequency,endFrequency>0?endFrequency:frequency,i/(float)count);
                phase+=f/rate*Math.PI*2; float edge=Mathf.Min(1,Mathf.Min(t/.005f,(seconds-t)/.012f));
                samples[i]=(float)Math.Sin(phase)*edge*Mathf.Exp(-t*6)*.22f;
            }
            return samples;
        }
        static float[] SynthPaint(float duration,int seed,float weight,bool dense=false)
        {
            const int rate=SampleRate;
            var samples=new float[Mathf.CeilToInt(duration*rate)];var random=new System.Random(4927+seed*173);
            float filtered=0;double phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,u=t/duration,white=(float)random.NextDouble()*2-1;
                filtered=Mathf.Lerp(filtered,white,dense ? .25f : .32f);phase+=Mathf.Lerp(dense ? 110 : 155,dense ? 32 : 48,u)/rate*Math.PI*2;
                float thud=(float)Math.Sin(phase)*Mathf.Exp(-t*(dense ? 24 : 35))*(dense ? .27f : .19f);
                float wet=filtered*Mathf.Exp(-t*19)*(.26f+.06f*Mathf.Sin(t*130));
                float bristle=white*Mathf.Exp(-t*11)*.045f;
                float edge=Mathf.Clamp01(Mathf.Min(t/.005f,(duration-t)/.012f));
                samples[i]=Mathf.Clamp((thud+wet+bristle)*edge*weight,-.32f,.32f);
            }
            return samples;
        }
        static float[] SynthBed()
        {
            const int rate=SampleRate;
            var samples=new float[rate*8]; var random=new System.Random(47); float noise=0;
            for(int i=0;i<samples.Length;i++)
            {
                noise=Mathf.Clamp(noise+((float)random.NextDouble()*2-1)*.035f,-1,1)*.995f;
                float edge=Mathf.Min(1,Mathf.Min(i/(rate*.005f),(samples.Length-1-i)/(rate*.005f)));
                samples[i]=noise*edge*.4f;
            }
            return samples;
        }
        void CreateAudio()
        {
            sfx=gameObject.AddComponent<AudioSource>(); sfx.playOnAwake=false; sfx.spatialBlend=0; sfx.volume=.55f;
            comboSfx=gameObject.AddComponent<AudioSource>(); comboSfx.playOnAwake=false; comboSfx.spatialBlend=0; comboSfx.volume=.55f;
            click=Clip("Pigment selected"); hit=Clip("Wet brush slap"); win=Clip("Diary complete");
            skillHit=Clip("Heavy paint slap"); burstHit=Clip("Wet pigment burst");
            pureBurst=Clip("Concentrated pigment rupture");
            criticalHit=Clip("Critical wet paint crack");
            shieldHit=Clip("Shield paint splash"); shieldBreak=Clip("Shield paint rupture");
            enemyHit=Clip("Ink contact");
            parry=Clip("Brush parry");
            blockHit=Clip("Paint deflection tap");
            parrySnap=Clip("Wet brush rebound");
            brushSnap=Clip("Brush snap");
            ambient=gameObject.AddComponent<AudioSource>(); ambient.playOnAwake=false; ambient.loop=true; ambient.volume=.12f;
            ambient.clip=Clip("Forest wind"); ambient.Play();
        }
        void PlayImpact(TurnResult result,bool finishing=true)
        {
            // Pure blast: a low second layer of the burst gives the single-color hit its weight.
            if(result.Reaction?.IsPure==true && SoundEnabled && comboSfx && pureBurst){comboSfx.pitch=.72f;comboSfx.PlayOneShot(pureBurst,.85f);}
            // Chain finisher: every further mixed reaction in the turn rings higher and louder.
            if(result.ChainStep>=2 && SoundEnabled && comboSfx && burstHit)
            {comboSfx.pitch=Mathf.Min(1.7f,1+.15f*(result.ChainStep-1));comboSfx.PlayOneShot(burstHit,Mathf.Min(1,.55f+.15f*(result.ChainStep-1)));}
            if(result.Reaction!=null)
            {if(SoundEnabled && sfx && burstHit)sfx.PlayOneShot(result.Reaction.IsPure ? pureBurst : burstHit,new ReactionFeedbackProfile(result.Reaction).Sound);}
            else if(SoundEnabled && sfx)sfx.PlayOneShot(result.Source==AttackSource.Skill || result.Source==AttackSource.Counter ? skillHit : hit,finishing ? 1 : .65f);
            if(result.Critical && SoundEnabled && sfx && criticalHit)sfx.PlayOneShot(criticalHit,finishing ? 1 : .4f);
        }
        void Play(AudioClip clip) { if(SoundEnabled && sfx && clip) sfx.PlayOneShot(clip); }
        void OnDestroy()
        {
            attackBeat.Changed=null;attackBeat.Cancel();activeCombo=null;
            StopAllCoroutines(); Changed=null;
            if(ambient) ambient.Stop(); if(sfx) sfx.Stop();
            foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
