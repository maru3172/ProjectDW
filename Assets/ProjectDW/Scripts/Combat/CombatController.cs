// File: Assets/ProjectDW/Scripts/Combat/CombatController.cs
// Target: Unity 6000.6.10f1 / Windows x64 / Input System 1.20.1.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using ProjectDW.Presentation;
using ProjectDW.UI;

namespace ProjectDW.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatController : MonoBehaviour
    {
        [SerializeField] BattleStage stage;
        [SerializeField] BattleHud hud;
        [SerializeField] CinemachineCamera cameraRig;
        public CombatModel Model { get; } = new CombatModel();
        public event Action Changed;
        public bool Paused { get; private set; }
        public bool SoundEnabled { get; private set; } = true;
        public string LastMessage { get; private set; } = "두 색을 섞어 잉크짐승에 맞서세요.";
        public string LastJudgment { get; private set; } = "";
        public MixRecipe AppliedPaint { get; private set; }
        public int FocusedColor { get; private set; }
        public int ResolvedTurns { get; private set; }
        public double TimingElapsed => Math.Max(0, (Paused ? pauseAt : Time.unscaledTimeAsDouble) - timingStarted);
        public bool AwaitingAttackInput => Model.Phase == BattlePhase.Timing && !pendingGrade.HasValue;
        public bool AwaitingDefenseInput => Model.CanDefend && !defenseGrade.HasValue;
        public double EnemyElapsed => Math.Max(0, (Paused ? pauseAt : Time.unscaledTimeAsDouble) - enemyStarted);
        double timingStarted;
        double enemyStarted;
        TimingGrade? pendingGrade;
        TimingGrade? defenseGrade;
        AudioSource sfx, ambient;
        readonly List<AudioClip> clips=new List<AudioClip>();
        AudioClip click, hit, enemyHit, parry, win;
        public void Configure(BattleStage battleStage,BattleHud battleHud,CinemachineCamera rig)
        { stage=battleStage; hud=battleHud; cameraRig=rig; }
        void Start()
        {
            if(!stage || !hud) { Debug.LogError("[ProjectDW] Prototype references are missing.",this); enabled=false; return; }
            Model.SetFormation(FormationScreen.SelectedParty);
            Model.StartBattle();
            CreateAudio(); hud.Initialize(this); stage.SetParty(Model.Palette); Refresh();
        }
        void Update()
        {
            var keyboard=Keyboard.current; var pad=Gamepad.current;
            bool pause=(keyboard?.pKey.wasPressedThisFrame??false)||(pad?.startButton.wasPressedThisFrame??false);
            if(pause) SetPaused(!Paused);
            if(Paused) return;
            bool timingKey = (keyboard?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if(Model.Phase==BattlePhase.Timing)
            {
                double elapsed=TimingElapsed;
                if (timingKey) QueueAttackInput();
                stage.PosePlayerSwing(elapsed, AwaitingAttackInput);
                if (elapsed >= CombatModel.TargetSeconds && pendingGrade.HasValue)
                    Resolve(pendingGrade.Value);
                else if (elapsed >= CombatModel.EndSeconds)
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
                if(left||right) { FocusedColor=(FocusedColor+(left?3:1))%4; Refresh(); }
                bool select=(keyboard?.enterKey.wasPressedThisFrame??false)||(pad?.buttonSouth.wasPressedThisFrame??false);
                if(select) { if(Model.Finished) Proceed(); else ChooseColor((Pigment)FocusedColor); }
                if((keyboard?.spaceKey.wasPressedThisFrame??false)||(pad?.buttonWest.wasPressedThisFrame??false)) Proceed();
                if((keyboard?.escapeKey.wasPressedThisFrame??false)||(pad?.buttonEast.wasPressedThisFrame??false)) Back();
                if(keyboard!=null)
                {
                    if(keyboard.digit1Key.wasPressedThisFrame) ChooseColor(Pigment.Red);
                    if(keyboard.digit2Key.wasPressedThisFrame) ChooseColor(Pigment.Yellow);
                    if(keyboard.digit3Key.wasPressedThisFrame) ChooseColor(Pigment.Blue);
                    if(keyboard.digit4Key.wasPressedThisFrame) ChooseColor(Pigment.White);
                }
            }
            if(cameraRig)
            {
                var lens=cameraRig.Lens; float target=Model.Phase==BattlePhase.Timing?4.95f:5.1f;
                lens.OrthographicSize=Mathf.Lerp(lens.OrthographicSize,target,Time.unscaledDeltaTime*3);
                cameraRig.Lens=lens;
            }
        }
        public void ChooseColor(Pigment color)
        {
            if(Paused) return;
            if(!Model.ToggleColor(color)) return;
            FocusedColor=(int)color; Play(click);
            Refresh();
        }
        public void ChooseRecipe(int index)
        {
            if(Paused || index<0 || index>=CombatModel.Recipes.Count || !Model.SelectRecipe(CombatModel.Recipes[index])) return;
            Play(click); Refresh();
        }
        public void Proceed()
        {
            if(Paused) return;
            if(Model.Phase==BattlePhase.Choose && Model.BeginTiming())
            {
                timingStarted = Time.unscaledTimeAsDouble;
                pendingGrade = null;
                LastJudgment = "";
                LastMessage = "붓이 앞으로 휘둘러질 때 Space / A";
                stage.BeginPlayerSwing(Model.Selected[0], Model.Intent);
                Refresh();
            }
            else if(Model.Phase==BattlePhase.Timing) QueueAttackInput();
            else if(Model.Phase==BattlePhase.Enemy) QueueDefenseInput();
            else if(Model.Finished) Restart(false);
        }
        void QueueAttackInput()
        {
            if (!AwaitingAttackInput || TimingElapsed >= CombatModel.EndSeconds) return;
            pendingGrade = CombatModel.Judge(TimingElapsed);
            Refresh();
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
            if(!Model.TryResolve(grade,out var result)) return;
            ResolvedTurns++;
            AppliedPaint = result.Recipe;
            LastJudgment=grade==TimingGrade.Perfect?"정확한 타격 · 피해 +6":grade==TimingGrade.Good?"타이밍 성공 · 피해 +3":"타이밍을 놓쳤어요 · 기본 효과 발동";
            LastMessage=$"{result.Recipe.Move} · {result.Outgoing} 피해"+
                (result.BrokeGuard?" · 방어 파괴":"")+
                (result.Healed>0?$" · 체력 {result.Healed} 회복":"");
            Play(hit); Refresh(); StartCoroutine(Present(result));
        }
        IEnumerator Present(TurnResult result)
        {
            yield return stage.FinishPlayerSwing(result);
            while(Paused) yield return null;
            Model.CompletePlayerAction();
            if (Model.Phase == BattlePhase.Enemy)
            {
                var intent = Model.Intent;
                enemyStarted = Time.unscaledTimeAsDouble;
                defenseGrade = null;
                LastJudgment = "";
                LastMessage = $"잉크짐승의 턴 · {intent.Name}";
                Refresh();
                var defense = TimingGrade.Miss;
                bool impactDelivered = false;
                TimingGrade ApplyImpact()
                {
                    impactDelivered = true;
                    return defense = OnEnemyImpact(intent, result);
                }
                yield return stage.PlayEnemyAction(intent, result, () => EnemyElapsed, () => AwaitingDefenseInput, ApplyImpact);
                while (Paused) yield return null;
                if (!impactDelivered) ApplyImpact();
                if (defense == TimingGrade.Perfect)
                {
                    yield return stage.PlayCounter(result, () =>
                    {
                        if (!Model.ApplyCounter()) return;
                        LastMessage = $"반격 · {CombatModel.CounterDamage} 피해";
                        Play(hit);
                        Refresh();
                    });
                    if (Model.ApplyCounter()) Refresh();
                }
                Model.CompleteResolution();
            }
            if(Model.Finished)
            {
                LastMessage=Model.Phase==BattlePhase.Won?$"{Model.Turn+1}턴 만에 잉크짐승을 그림일기에 담았어요.":"붓을 내려놓았다. 다른 색을 데려가 볼까요?";
                if(Model.Phase==BattlePhase.Won) Play(win);
            }
            Refresh();
        }
        TimingGrade OnEnemyImpact(EnemyIntent intent, TurnResult result)
        {
            var defense = Model.CanDefend ? defenseGrade ?? TimingGrade.Miss : TimingGrade.Miss;
            if (!Model.ApplyEnemyAction(defense)) return TimingGrade.Miss;
            if (defense != TimingGrade.Miss)
            {
                LastMessage = defense == TimingGrade.Perfect ? "정확한 패링 · 반격!" : "패링 · 피해를 막았어요.";
                Play(parry);
            }
            else if (intent.Guard)
                LastMessage = result.BrokeGuard ? "잉크짐승의 껍질이 깨졌어요." : "잉크짐승이 껍질 속에 웅크렸어요.";
            else if (result.Stopped)
                LastMessage = "덩굴이 잉크 돌진을 막았어요.";
            else if (result.Incoming == 0)
                LastMessage = $"{intent.Name} · 피해를 막았어요.";
            else
                LastMessage = $"{intent.Name} · 받은 피해 {result.Incoming}";
            if (defense == TimingGrade.Miss && !intent.Guard) Play(result.Incoming > 0 ? enemyHit : click);
            Refresh();
            return defense;
        }
        public void Restart(bool editPalette)
        {
            if (Paused || !Model.Finished) return;
            if (editPalette)
            {
                if (!FormationScreen.OpenFormation()) Debug.LogError("[ProjectDW] Formation scene is missing from the build.", this);
                return;
            }
            if (!Model.Restart(false)) return;
            LastMessage = "같은 팔레트로 다시 숲에 들어왔어요.";
            AppliedPaint = null;
            stage.ClearPaint();
            LastJudgment=""; ResolvedTurns=0; stage.SetParty(Model.Palette); Play(click); Refresh();
        }
        public void SetPaused(bool paused)
        {
            // Do not alter global timeScale: timing and presentation use one local pause gate.
            if(Paused==paused) return;
            Paused=paused;
            if(paused) pauseAt=Time.unscaledTimeAsDouble;
            else if(Model.Phase==BattlePhase.Timing) timingStarted+=Time.unscaledTimeAsDouble-pauseAt;
            else if(Model.Phase==BattlePhase.Enemy) enemyStarted+=Time.unscaledTimeAsDouble-pauseAt;
            if(stage) stage.SetPaused(paused); Refresh();
        }
        double pauseAt;
        public void ToggleSound()
        { SoundEnabled=!SoundEnabled; if(sfx) sfx.mute=!SoundEnabled; if(ambient) ambient.mute=!SoundEnabled; Refresh(); }
        void Refresh() => Changed?.Invoke();
        AudioClip Tone(string label,float frequency,float seconds,float endFrequency=0)
        {
            const int rate=22050; int count=(int)(seconds*rate); var samples=new float[count]; double phase=0;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)rate; float f=Mathf.Lerp(frequency,endFrequency>0?endFrequency:frequency,i/(float)count);
                phase+=f/rate*Math.PI*2; float edge=Mathf.Min(1,Mathf.Min(t/.005f,(seconds-t)/.012f));
                samples[i]=(float)Math.Sin(phase)*edge*Mathf.Exp(-t*6)*.22f;
            }
            var clip=AudioClip.Create(label,count,1,rate,false); clip.SetData(samples,0); clips.Add(clip); return clip;
        }
        void CreateAudio()
        {
            sfx=gameObject.AddComponent<AudioSource>(); sfx.playOnAwake=false; sfx.spatialBlend=0; sfx.volume=.55f;
            click=Tone("Pigment selected",880,.07f,1120); hit=Tone("Brush impact",180,.18f,75); win=Tone("Diary complete",523,.55f,1046);
            enemyHit = Tone("Ink impact", 110, .24f, 45);
            parry = Tone("Brush parry", 1050, .16f, 565);
            ambient=gameObject.AddComponent<AudioSource>(); ambient.playOnAwake=false; ambient.loop=true; ambient.volume=.12f;
            const int rate=22050; var samples=new float[rate*8]; var random=new System.Random(47); float noise=0;
            for(int i=0;i<samples.Length;i++)
            {
                noise=Mathf.Clamp(noise+((float)random.NextDouble()*2-1)*.035f,-1,1)*.995f;
                float edge=Mathf.Min(1,Mathf.Min(i/(rate*.005f),(samples.Length-1-i)/(rate*.005f)));
                samples[i]=noise*edge*.4f;
            }
            var bed=AudioClip.Create("Forest wind",samples.Length,1,rate,false); bed.SetData(samples,0); clips.Add(bed);
            ambient.clip=bed; ambient.Play();
        }
        void Play(AudioClip clip) { if(SoundEnabled && sfx && clip) sfx.PlayOneShot(clip); }
        void OnDestroy()
        {
            StopAllCoroutines(); Changed=null;
            if(ambient) ambient.Stop(); if(sfx) sfx.Stop();
            foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
