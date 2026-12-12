// Target: Unity 6000.7 / uGUI. Health follows every painter; the selection has a separate outline.
using ProjectDW.Combat;
using System.Collections.Generic;
using ProjectDW.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectDW.UI
{
    [DisallowMultipleComponent]
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Sprite panelSprite;
        CombatController controller;
        TMP_Text actionFocus;
        RectTransform turnPanel,turnIntro,turnIntroPaper;
        TMP_Text turnLabel,turnDetail,turnIntroLabel,turnIntroDetail;
        CanvasGroup turnIntroGroup;
        EnemyState turnEncounter;
        int announcedRound=-1,announcedTurn=-1;
        const float TurnIntroHold=1.15f,TurnIntroDuration=2.1f;
        float turnIntroAge=TurnIntroDuration;
        RectTransform targetMarker;
        TargetArrow targetArrow;
        readonly UnityEngine.UI.Button[] enemyTargets = new UnityEngine.UI.Button[3];
        readonly TMP_Text[] painterNameLabels = new TMP_Text[4];
        Canvas canvas;
        RectTransform endPanel, pausePanel;
        TMP_Text endTitle, continueLabel;
        readonly TMP_Text[] painterHealthLabels = new TMP_Text[4];
        readonly TMP_Text[] painterStatusLabels = new TMP_Text[4];
        readonly TMP_Text[] painterShieldLabels = new TMP_Text[4];
        readonly UnityEngine.UI.Image[] shieldFills=new UnityEngine.UI.Image[4],shieldDamageFills=new UnityEngine.UI.Image[4];
        readonly PainterState[] shieldOwners=new PainterState[4];
        readonly int[] shieldCapacities=new int[4];
        readonly HealthDamageTrail[] shieldTrails={new HealthDamageTrail(),new HealthDamageTrail(),new HealthDamageTrail(),new HealthDamageTrail()};
        readonly TMP_Text[] allyEffectLabels = new TMP_Text[4];
        readonly float[] allyEffectAges = {2,2,2,2};
        readonly TMP_Text[] passiveLabels=new TMP_Text[4];
        readonly float[] passiveAges={1,1,1,1};
        readonly RectTransform[] stackBadges = new RectTransform[3];
        readonly TMP_Text[] stackLabels = new TMP_Text[3];
        readonly UnityEngine.UI.Image[] stackSwatches = new UnityEngine.UI.Image[3];
        readonly UnityEngine.UI.Image[] paintFills = new UnityEngine.UI.Image[3];
        readonly float[] paintShown=new float[3],paintGoals=new float[3];
        readonly float[] paintImpactStarts=new float[3],paintImpactAges={1,1,1};
        readonly EnemyState[] paintOwners=new EnemyState[3];
        readonly UnityEngine.UI.Button[] partyCards=new UnityEngine.UI.Button[4];
        readonly UnityEngine.UI.Image[] chargeFills=new UnityEngine.UI.Image[4];
        readonly TMP_Text[] chargeLabels=new TMP_Text[4];
        readonly UnityEngine.UI.Image[] cardSelectionMarks=new UnityEngine.UI.Image[4];
        readonly UnityEngine.UI.Outline[] cardOutlines=new UnityEngine.UI.Outline[4];
        readonly bool[] cardSelected=new bool[4];
        readonly float[] cardSelectionAges={1,1,1,1};
        static readonly Color CardSelectionColor=Palette.Hex("#FF3BA7");
        TMP_Text attackLabel;
        readonly TMP_Text[] spreadLabels=new TMP_Text[3];
        readonly TMP_Text[] statusLabels=new TMP_Text[3];
        float spreadAge=2;
        TMP_Text talentLabel, previewLabel, skillLabel;
        UnityEngine.UI.Button skill;
        TMP_Text impactLabel;
        int impactTarget;
        float impactAge = 2;
        UnityEngine.UI.Button attack, endTurn, continueButton, timingSurface;
        readonly UnityEngine.UI.Button[] painterTargets = new UnityEngine.UI.Button[4];
        readonly UnityEngine.UI.Button[] enemyCards = new UnityEngine.UI.Button[3];
        readonly UnityEngine.UI.Image[] enemyFills = new UnityEngine.UI.Image[3];
        readonly UnityEngine.UI.Image[] enemyDamageFills = new UnityEngine.UI.Image[3];
        readonly EnemyState[] enemyHealthOwners = new EnemyState[3];
        readonly HealthDamageTrail[] enemyHealthTrails = { new HealthDamageTrail(),new HealthDamageTrail(),new HealthDamageTrail() };
        readonly TMP_Text[] enemyLabels = new TMP_Text[3];
        readonly TMP_Text[] enemyNumbers = new TMP_Text[3];
        public void Configure(TMP_FontAsset fontAsset,Sprite sprite) { font=fontAsset; panelSprite=sprite; }
        public void Initialize(CombatController owner)
        {
            if(!owner || !font || !panelSprite) { Debug.LogError("[ProjectDW] HUD assets are missing.",this); enabled=false; return; }
            controller=owner; Build(); controller.Changed+=Refresh; Refresh();
        }
        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 inset=default)
        {
            var go=new GameObject(name,typeof(RectTransform)); var rect=go.GetComponent<RectTransform>(); rect.SetParent(parent,false);
            rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=inset; rect.offsetMax=-inset; return rect;
        }
        UnityEngine.UI.Image Panel(string name,Transform parent,Vector2 min,Vector2 max,Color color)
            => CreatePanel(panelSprite,name,parent,min,max,color);
        internal static UnityEngine.UI.Image CreatePanel(Sprite sprite,string name,Transform parent,Vector2 min,Vector2 max,Color color)
        {
            var rect=Rect(name,parent,min,max); var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite=sprite; image.color=color; image.raycastTarget=false; return image;
        }
        TMP_Text Label(string name,Transform parent,Vector2 min,Vector2 max,string text,float size,Color color,
            TextAlignmentOptions alignment=TextAlignmentOptions.MidlineLeft)
            => CreateLabel(font,name,parent,min,max,text,size,color,alignment);
        internal static TMP_Text CreateLabel(TMP_FontAsset font,string name,Transform parent,Vector2 min,Vector2 max,string text,float size,Color color,
            TextAlignmentOptions alignment=TextAlignmentOptions.MidlineLeft)
        {
            var rect=Rect(name,parent,min,max); var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font=font; label.text=text; label.fontSize=size; label.color=color; label.alignment=alignment;
            label.raycastTarget=false; label.textWrappingMode=TextWrappingModes.Normal; label.overflowMode=TextOverflowModes.Truncate;
            return label;
        }
        UnityEngine.UI.Button Button(string name,Transform parent,Vector2 min,Vector2 max,string text,
            Color bg,UnityEngine.Events.UnityAction click,out TMP_Text label)
            => CreateButton(font,panelSprite,name,parent,min,max,text,bg,click,out label);
        internal static UnityEngine.UI.Button CreateButton(TMP_FontAsset font,Sprite sprite,string name,Transform parent,Vector2 min,Vector2 max,string text,
            Color bg,UnityEngine.Events.UnityAction click,out TMP_Text label)
        {
            var image=CreatePanel(sprite,name,parent,min,max,bg); image.raycastTarget=true;
            var button=image.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
            var colors=button.colors; colors.normalColor=UnityEngine.Color.white;
            colors.highlightedColor=Palette.Hex("#F1D8BF"); colors.pressedColor=Palette.Hex("#C9AD9C");
            colors.selectedColor=UnityEngine.Color.white; colors.disabledColor=Palette.Alpha(Palette.Muted,.6f); button.colors=colors;
            // Controller owns keyboard/gamepad navigation, avoiding EventSystem double-submit.
            button.navigation=new UnityEngine.UI.Navigation {mode=UnityEngine.UI.Navigation.Mode.None};
            button.onClick.AddListener(()=> { if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null); click(); });
            label=CreateLabel(font,name+" label",image.transform,new Vector2(.05f,.05f),new Vector2(.95f,.95f),text,24,Palette.Ink,TextAlignmentOptions.Center);
            return button;
        }

        void Build()
        {
            var go=new GameObject("Battle HUD",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            go.transform.SetParent(transform,false); canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900); scaler.matchWidthOrHeight=.5f;
            var root=go.transform;
            var focusPanel=Panel("Current action panel",root,new Vector2(.22f,.91f),new Vector2(.78f,.975f),Palette.Alpha(Palette.Ink,.9f));
            actionFocus=Label("Current action",focusPanel.transform,new Vector2(.03f,.06f),new Vector2(.97f,.94f),"",25,Palette.Paper,TextAlignmentOptions.Center);
            // A transparent click surface accepts the same timing input as Space / A.
            timingSurface=Button("Timing surface",root,Vector2.zero,Vector2.one,"",new Color(0,0,0,0),controller.Proceed,out _);
            var invisible=timingSurface.colors; invisible.normalColor=invisible.highlightedColor=invisible.pressedColor=invisible.selectedColor=Color.white; timingSurface.colors=invisible;
            for(int i=0;i<painterTargets.Length;i++)
            {
                int index=i;
                painterTargets[i]=Button("Select painter "+i,root,Vector2.zero,Vector2.one,"",new Color(0,0,0,0),()=>controller.ChoosePainter(index),out _);
            }
            for(int i=0;i<painterHealthLabels.Length;i++)
            {
                var label=Label("Painter health "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",23,Palette.Ink,TextAlignmentOptions.Center);
                label.rectTransform.sizeDelta=new Vector2(115,36);
                label.fontStyle=FontStyles.Bold;
                label.outlineColor=Palette.Paper; label.outlineWidth=.15f;
                painterHealthLabels[i]=label;
                var shield=Label("Painter shield "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",23,Palette.Shield,TextAlignmentOptions.Center);
                shield.rectTransform.sizeDelta=new Vector2(150,32); shield.fontStyle=FontStyles.Bold;
                shield.outlineColor=Palette.Ink; shield.outlineWidth=.2f; painterShieldLabels[i]=shield;
                var shieldTrack=Panel("Shield track "+i,shield.transform,new Vector2(.1f,-.1f),new Vector2(.9f,.05f),Palette.Alpha(Palette.Ink,.8f));
                shieldDamageFills[i]=Panel("Shield damage trail "+i,shieldTrack.transform,Vector2.zero,Vector2.one,Palette.HealthTrail(Palette.Shield));
                shieldFills[i]=Panel("Shield remaining "+i,shieldTrack.transform,Vector2.zero,Vector2.one,Palette.Shield);
                var status=Label("Painter status "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",17,Palette.Paper,TextAlignmentOptions.Center);
                status.rectTransform.sizeDelta=new Vector2(112,44); status.outlineColor=Palette.Ink; status.outlineWidth=.22f;
                painterStatusLabels[i]=status;
                var nameLabel=Label("Painter name "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",19,Palette.Paper,TextAlignmentOptions.Center);
                nameLabel.rectTransform.sizeDelta=new Vector2(100,32); nameLabel.outlineColor=Palette.Ink; nameLabel.outlineWidth=.18f;
                painterNameLabels[i]=nameLabel;
                var effect=Label("Ally effect "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",24,Palette.Paper,TextAlignmentOptions.Center);
                effect.rectTransform.sizeDelta=new Vector2(240,72);
                effect.outlineColor=Palette.Ink; effect.outlineWidth=.18f;
                effect.gameObject.SetActive(false); allyEffectLabels[i]=effect;
                var passive=Label("Passive proc "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"패시브",17,Palette.Gold,TextAlignmentOptions.Center);
                passive.rectTransform.sizeDelta=new Vector2(84,26);passive.outlineColor=Palette.Ink;passive.outlineWidth=.2f;
                passive.raycastTarget=false;passive.gameObject.SetActive(false);passiveLabels[i]=passive;
            }
            attack=Button("Attack",root,new Vector2(.56f,.06f),new Vector2(.75f,.13f),"공격",Palette.Paper,controller.Proceed,out attackLabel);
            endTurn=Button("End player turn",root,new Vector2(.855f,.015f),new Vector2(.965f,.05f),"턴 마침",Palette.Paper,controller.EndPlayerTurn,out var endTurnLabel);endTurnLabel.fontSize=18;
            skill=Button("Charged skill",root,new Vector2(.765f,.06f),new Vector2(.965f,.13f),"",Palette.SkillResource,controller.UseSkill,out skillLabel);skillLabel.fontSize=20;
            for(int i=0;i<4;i++)
            {
                int slot=i;float x=.035f+i%2*.255f,y=i<2 ? .16f : .02f;
                partyCards[i]=Button("Party charge "+i,root,new Vector2(x,y),new Vector2(x+.245f,y+.12f),"",Palette.Paper,()=>controller.ChoosePainter(slot),out chargeLabels[i]);
                cardOutlines[i]=partyCards[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                cardSelectionMarks[i]=Panel("Selected painter stroke "+i,partyCards[i].transform,new Vector2(.012f,.18f),new Vector2(.028f,.86f),CardSelectionColor);
                cardSelectionMarks[i].gameObject.SetActive(false);
                chargeLabels[i].fontSize=22;chargeLabels[i].color=Palette.Ink;
                chargeLabels[i].rectTransform.anchorMin=new Vector2(.04f,.16f);chargeLabels[i].rectTransform.anchorMax=new Vector2(.96f,.98f);
                var rail=Panel("Skill charge rail",partyCards[i].transform,new Vector2(.06f,.07f),new Vector2(.94f,.11f),Palette.HealthEmpty);
                chargeFills[i]=Panel("Skill charge fill",rail.transform,Vector2.zero,new Vector2(0,1),Palette.SkillResource);
            }
            talentLabel=Label("Selected painter",root,new Vector2(.56f,.225f),new Vector2(.965f,.275f),"",22,Palette.Paper);
            previewLabel=Label("Paint forecast",root,new Vector2(.56f,.15f),new Vector2(.965f,.225f),"",20,Palette.Paper);
            for(int i=0;i<3;i++)
            {
                int index=i;
                enemyTargets[i]=Button("Select enemy body "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",Color.clear,()=>controller.ChooseTarget(index),out _);
                statusLabels[i]=Label("Enemy color status "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",18,Palette.Paper,TextAlignmentOptions.Center);
                statusLabels[i].rectTransform.sizeDelta=new Vector2(200,90); statusLabels[i].fontStyle=FontStyles.Bold; statusLabels[i].outlineColor=Palette.Ink; statusLabels[i].outlineWidth=.28f;
                spreadLabels[i]=Label("Spread impact "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",23,Palette.Paper,TextAlignmentOptions.Center);
                spreadLabels[i].rectTransform.sizeDelta=new Vector2(200,95);
                spreadLabels[i].outlineColor=Palette.Ink; spreadLabels[i].outlineWidth=.18f; spreadLabels[i].gameObject.SetActive(false);
                enemyCards[i]=Button("Enemy health "+i,root,new Vector2(.6f,.6f),new Vector2(.74f,.68f),"",Palette.Alpha(Palette.Ink,.82f),()=>controller.ChooseTarget(index),out enemyLabels[i]);
                enemyLabels[i].rectTransform.anchorMin=new Vector2(.06f,.54f); enemyLabels[i].rectTransform.anchorMax=new Vector2(.94f,.95f); enemyLabels[i].fontSize=17; enemyLabels[i].color=Palette.Paper;
                enemyLabels[i].gameObject.SetActive(false);
                enemyNumbers[i]=Label("Enemy HP number",enemyCards[i].transform,new Vector2(.05f,.25f),new Vector2(.95f,.95f),"",21,Palette.Paper,TextAlignmentOptions.Center);
                enemyNumbers[i].fontStyle=FontStyles.Bold;
                var rail=Panel("Enemy HP rail",enemyCards[i].transform,new Vector2(.06f,.08f),new Vector2(.94f,.18f),Palette.HealthEmpty);
                enemyDamageFills[i]=Panel("Enemy damage trail",rail.transform,Vector2.zero,Vector2.one,Palette.Alpha(Palette.HealthTrail(Palette.PigmentColor(Pigment.Red)),.75f));
                enemyDamageFills[i].gameObject.SetActive(false);
                enemyFills[i]=Panel("Enemy HP",rail.transform,Vector2.zero,Vector2.one,Palette.PigmentColor(Pigment.Red));
                stackBadges[i]=Panel("Enemy paint stack "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Palette.Alpha(Palette.Ink,.88f)).rectTransform;
                stackBadges[i].sizeDelta=new Vector2(270,58);
                stackSwatches[i]=Panel("Paint pigment",stackBadges[i],new Vector2(.05f,.42f),new Vector2(.16f,.82f),Palette.Gold);
                stackLabels[i]=Label("Paint percentage",stackBadges[i],new Vector2(.05f,.23f),new Vector2(.98f,1),"",17,Palette.Paper,TextAlignmentOptions.Center);
                stackSwatches[i].gameObject.SetActive(false);
                var paintRail=Panel("Paint capacity",stackBadges[i],new Vector2(.05f,.08f),new Vector2(.95f,.18f),Palette.HealthEmpty);
                paintFills[i]=Panel("Paint fill",paintRail.transform,Vector2.zero,Vector2.one,Palette.Gold);
            }
            targetMarker=Rect("Target arrow",root,new Vector2(.5f,.5f),new Vector2(.5f,.5f));
            targetMarker.sizeDelta=new Vector2(40,46);
            targetArrow=targetMarker.gameObject.AddComponent<TargetArrow>();
            targetArrow.color=Palette.Gold; targetArrow.raycastTarget=false;
            var arrowOutline=targetMarker.gameObject.AddComponent<UnityEngine.UI.Outline>();
            arrowOutline.effectColor=Palette.Ink; arrowOutline.effectDistance=new Vector2(2,-2);
            impactLabel=Label("Impact effect",root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",26,Palette.Paper,TextAlignmentOptions.Center);
            impactLabel.rectTransform.sizeDelta=new Vector2(380,155);
            impactLabel.outlineColor=Palette.Ink; impactLabel.outlineWidth=.18f;
            impactLabel.gameObject.SetActive(false);
            BuildTurnDisplay(root);
            endPanel=Panel("End screen",root,new Vector2(.29f,.38f),new Vector2(.71f,.63f),Palette.Paper).rectTransform;
            endTitle=Label("End title",endPanel,new Vector2(.05f,.57f),new Vector2(.95f,.94f),"",34,Palette.Wine,TextAlignmentOptions.Center);
            continueButton=Button("Continue",endPanel,new Vector2(.08f,.30f),new Vector2(.92f,.52f),"",Palette.Gold,controller.Proceed,out continueLabel);
            Button("Map selection",endPanel,new Vector2(.08f,.06f),new Vector2(.92f,.25f),"맵 선택",Palette.Hex("#E3D8C6"),()=>controller.ReturnToFormation(),out var mapLabel); mapLabel.fontSize=20;
            pausePanel=Panel("Pause veil",root,Vector2.zero,Vector2.one,Palette.Alpha(Palette.Ink,.9f)).rectTransform;
            pausePanel.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
            Button("Resume",pausePanel,new Vector2(.38f,.50f),new Vector2(.62f,.59f),"계속",Palette.Paper,()=>controller.SetPaused(false),out _);
            Button("Sound",pausePanel,new Vector2(.38f,.39f),new Vector2(.62f,.48f),"소리",Palette.Moon,controller.ToggleSound,out _);
            Button("Leave expedition",pausePanel,new Vector2(.38f,.28f),new Vector2(.62f,.37f),"맵 선택",Palette.Paper,controller.ReturnToFormation,out _);
        }
        void Refresh()
        {
            if(!controller || !canvas) return;
            var model=controller.Model;
            bool choosing=model.Phase==BattlePhase.Choose;
            bool end=model.Finished || model.Phase==BattlePhase.RoundCleared;
            RefreshTurnDisplay(model);
            actionFocus.transform.parent.gameObject.SetActive(model.Phase!=BattlePhase.Setup && !end);
            for(int i=0;i<painterHealthLabels.Length;i++)
            {
                bool visible=i<model.Painters.Count && model.Phase!=BattlePhase.Setup;
                painterHealthLabels[i].gameObject.SetActive(visible); painterNameLabels[i].gameObject.SetActive(visible);
                if(visible) UpdateShield(i,model.Painters[i]);
                painterShieldLabels[i].gameObject.SetActive(visible && model.Painters[i].Alive && (model.Painters[i].Shield>0 || shieldTrails[i].HasTrail));
                painterStatusLabels[i].gameObject.SetActive(visible && model.Painters[i].Alive && model.Painters[i].SkillReady);
                if(visible)
                {
                    var painter=model.Painters[i];
                    painterShieldLabels[i].text=$"보호막 {painter.Shield}";
                    painterStatusLabels[i].text="<color=#35D6C7>스킬 준비</color>";
                    string state=controller.ActivePainterIndex==i ? "공격 중 · " : model.Phase==BattlePhase.Enemy && model.DefenderIndex==i ? "방어 대상 · " : model.SelectedPainterIndex==i ? "선택 · " : "";
                    painterHealthLabels[i].text=$"{painter.Health} / {PainterState.MaxHealth}";
                    painterHealthLabels[i].color=state.Length>0 ? Palette.Wine : Palette.Ink;
                    painterNameLabels[i].text=painter.Name;
                    painterNameLabels[i].color=state.Length>0 ? Palette.Gold : Palette.Paper;
                    painterNameLabels[i].fontStyle=state.Length>0 ? FontStyles.Bold : FontStyles.Normal;
                }
            }
            for(int i=0;i<painterTargets.Length;i++) painterTargets[i].gameObject.SetActive(choosing && i<model.Painters.Count && model.CanSelectPainter(i));
            attack.gameObject.SetActive(choosing);skill.gameObject.SetActive(choosing);
            endTurn.gameObject.SetActive(choosing);endTurn.interactable=!controller.Paused;
            attack.interactable=!controller.Paused && model.CanAct(model.SelectedPainterIndex);
            attackLabel.text="공격";
            var focused=model.SelectedPainter;
            talentLabel.gameObject.SetActive(choosing);previewLabel.gameObject.SetActive(choosing);
            talentLabel.text=focused==null ? "화가 선택" : focused.Name;
            bool focusedSkill=!model.CanAct(model.SelectedPainterIndex) && model.CanUseSkill(model.SelectedPainterIndex);
            string focusedForecast=focused==null ? "" : CardForecast(model,model.SelectedPainterIndex,focusedSkill,model.TargetIndex,true);
            previewLabel.text=focused==null ? "" : focusedForecast.Length>0 ? "<size=130%>"+focusedForecast+"</size>" : model.ActionPreview(focusedSkill);
            skill.interactable=!controller.Paused && model.CanUseSkill(model.SelectedPainterIndex);
            skillLabel.text=focused?.SkillReady==true ? $"스킬 · {focused.Definition.SkillCost}" : $"스킬 {focused?.Charge ?? 0}/50";
            var forecastModel=model;
            for(int i=0;i<partyCards.Length;i++)
            {
                bool visible=i<model.Painters.Count && !end; partyCards[i].gameObject.SetActive(visible);
                if(!visible) continue;
                var painter=model.Painters[i]; bool ready=painter.SkillReady;
                bool canAttack=forecastModel!=null && forecastModel.CanAct(i),canSkill=forecastModel!=null && forecastModel.CanUseSkill(i);
                string forecast=choosing && forecastModel!=null ? CardForecast(forecastModel,i,!canAttack && canSkill,model.TargetIndex) : "";
                chargeLabels[i].text=$"{painter.Name} · {(painter.Alive ? painter.Charge+"%" : "쓰러짐")}\n"+(forecast.Length>0 ? forecast : !painter.Alive ? "휴식" : model.HasActed(i) ? $"<color=#{Hex(Palette.Muted)}>완료</color>" : "▶");
                partyCards[i].image.color=painter.Alive ? Palette.PigmentColor(painter.Color) : Palette.Muted;
                partyCards[i].interactable=!controller.Paused && forecastModel!=null && forecastModel.CanSelectPainter(i);
                bool selected=painter.Alive && (model.SelectedPainterIndex==i || controller.ActivePainterIndex==i);
                if(selected!=cardSelected[i]){cardSelected[i]=selected;cardSelectionAges[i]=0;}
                var outline=cardOutlines[i];outline.effectDistance=selected ? new Vector2(4,-4) : new Vector2(2,-2);
                outline.effectColor=selected ? CardSelectionColor : Palette.SkillResource;outline.enabled=selected || ready;
                cardSelectionMarks[i].gameObject.SetActive(selected);
                chargeFills[i].color=Palette.SkillResource;
                chargeFills[i].rectTransform.anchorMax=new Vector2(painter.Charge/100f,1);
            }
            timingSurface.gameObject.SetActive(controller.AwaitingAttackInput || controller.AwaitingDefenseInput);
            timingSurface.interactable=!controller.Paused;
            for(int i=0;i<enemyCards.Length;i++)
            {
                if(i<model.Enemies.Count) UpdateEnemyHealth(i,model.Enemies[i]);
                bool visible=i<model.Enemies.Count && (model.Enemies[i].Alive || enemyHealthTrails[i].HasTrail) && !end;
                statusLabels[i].gameObject.SetActive(visible && model.Enemies[i].Alive);
                if(visible)
                {
                    var state=model.Enemies[i];
                    var marks=new List<string>();
                    // Icons and numbers instead of sentences; colors match the paint that causes each state.
                    if(state.Burn>0 && state.BurnTurns>0) marks.Add($"<color=#EDB08A>♨{state.Burn}</color>");
                    if(state.Stopped)marks.Add("<color=#C2D6AB>■</color>");else if(state.DamageReduction>0)marks.Add($"<color=#C2D6AB>▽{state.DamageReduction}</color>");
                    if(model.ProtectorIndex(i)>=0)marks.Add("<color=#ECC365>◇</color>");
                    if(state.ExposureBonus>0) marks.Add($"<color=#D6BFE3>▲{state.ExposureBonus}</color>");
                    var plan=model.IntentFor(i);
                    string next=state.Stopped ? "<color=#C2D6AB>■</color>" : plan.Guard ? state.ExposureBonus>=5 ? "<color=#D6BFE3>◇▲</color>" : "<color=#ECC365>◆◆</color>"
                        : $"{(plan.CleansesPaint ? "<color=#B9E3EE>○-25</color> " : "")}<size=120%>{(plan.Charge ? "≫" : plan.Ranged ? "↗" : "▼")}</size>{Mathf.Max(0,plan.Damage-state.DamageReduction)} {(plan.Ranged ? "<color=#B9E3EE>◆</color>" : "<color=#ECC365>◈</color>")}";
                    string regional=state.CounterReady && !state.Stopped ? "<color=#ECC365>※</color>" : state.IceArmor>0 ? $"<color=#B9E3EE>◎{state.IceArmor}</color>" : state.Trait==EnemyTrait.BellKeeper && !state.Stopped ? "<color=#ECC365>♪+2</color>" : "";
                    statusLabels[i].text="<size=150%>"+next+(regional.Length>0 ? "  "+regional : "")+(marks.Count>0 ? "\n"+string.Join(" ",marks) : "")+"</size>";
                }
                bool stackVisible=visible && model.Enemies[i].Alive && !controller.Stage.IsStackHidden(i);
                if(i<model.Enemies.Count && !ReferenceEquals(paintOwners[i],model.Enemies[i]))
                { paintOwners[i]=model.Enemies[i]; paintShown[i]=paintGoals[i]=0;paintImpactAges[i]=1; }
                var layers=stackVisible ? model.Enemies[i].PaintLayers : null;
                double percent=0; if(layers!=null) foreach(var layer in layers) percent+=layer.Percent;
                bool painted=stackVisible && layers!=null && percent>0;
                paintGoals[i]=painted ? Mathf.Clamp01((float)(percent/100)) : 0;
                if(!stackVisible) paintShown[i]=0;
                stackBadges[i].gameObject.SetActive(painted);
                if(painted)
                {
                    var pigment=layers.Count>0 ? layers[layers.Count-1].Color : Pigment.White;
                    stackSwatches[i].color=Palette.PigmentColor(pigment);
                    var names=new List<string>();
                    foreach(var layer in layers) names.Add($"<color=#{ColorUtility.ToHtmlStringRGB(Palette.PigmentColor(layer.Color))}>{Expeditions.ColorName(layer.Color)} {layer.Percent:0}%</color>");
                    int columns=model.IsBossRound ? 3 : 2;
                    var rows=new List<string>();
                    for(int row=0;row<names.Count;row+=columns) rows.Add(string.Join("  ",names.GetRange(row,Mathf.Min(columns,names.Count-row))));
                    stackBadges[i].sizeDelta=new Vector2(model.IsBossRound ? 270 : 160,58+27*(rows.Count-1));
                    stackLabels[i].text=string.Join("\n",rows)+$"\n{percent:0}% / 100%";
                    paintFills[i].color=layers.Count>0 ? Palette.PigmentColor(pigment) : Palette.Muted;
                    paintFills[i].rectTransform.anchorMax=new Vector2(paintShown[i],1);
                }
                enemyCards[i].gameObject.SetActive(visible); if(!visible) continue;
                var enemy=model.Enemies[i];
                enemyLabels[i].gameObject.SetActive(true);
                enemyLabels[i].text=(model.Phase==BattlePhase.Enemy && ReferenceEquals(enemy,model.ActingEnemy) ? "공격 중 · " : "")+enemy.Name;
                enemyLabels[i].rectTransform.anchorMin=new Vector2(-.3f,1.04f); enemyLabels[i].rectTransform.anchorMax=new Vector2(1.3f,1.65f);
                enemyLabels[i].outlineColor=Palette.Ink; enemyLabels[i].outlineWidth=.18f;
                enemyNumbers[i].text=$"{enemy.Health} / {enemy.MaxHealth}";
                // Health remains visible during animation; click input is only accepted in Choose.
                enemyCards[i].interactable=!controller.Paused && enemy.Alive;
                enemyCards[i].image.color=model.IsBossRound ? Palette.Alpha(i==model.TargetIndex ? Palette.Wine : Palette.Ink,.88f) : Color.clear;
                enemyFills[i].transform.parent.gameObject.SetActive(model.IsBossRound);
                enemyNumbers[i].color=model.IsBossRound ? Palette.Paper : Palette.Ink;
                enemyNumbers[i].outlineColor=model.IsBossRound ? Palette.Ink : Palette.Paper;
                enemyNumbers[i].outlineWidth=.12f;
            }
            actionFocus.text=choosing ? $"행동 {new string('●',model.ActionsRemaining)}{new string('○',CombatModel.TurnActionLimit-model.ActionsRemaining)}  {model.ActionsRemaining}/{CombatModel.TurnActionLimit} · {model.Target.Name}" : controller.CurrentActionText;
            targetMarker.gameObject.SetActive(!end && model.Phase!=BattlePhase.Setup);
            targetArrow.color=model.Phase==BattlePhase.Enemy ? Palette.Wine : Palette.Gold;
            for(int i=0;i<enemyTargets.Length;i++) enemyTargets[i].gameObject.SetActive(choosing && i<model.Enemies.Count && model.Enemies[i].Alive && !controller.Paused);
            endPanel.gameObject.SetActive(end);
            endTitle.text=model.Phase==BattlePhase.RoundCleared ? $"{model.Round}라운드 완료" : model.Phase==BattlePhase.Won ? $"{model.Location.Name} 완료" : "원정 실패";
            continueLabel.text=model.Phase==BattlePhase.RoundCleared ? "다음 라운드" : "다시 도전";
            pausePanel.gameObject.SetActive(controller.Paused);
        }
        void BuildTurnDisplay(Transform root)
        {
            turnPanel=Panel("Current turn panel",root,new Vector2(.035f,.89f),new Vector2(.205f,.975f),Palette.Wine).rectTransform;
            var cornerPaper=Panel("Current turn sketchbook paper",turnPanel,new Vector2(.018f,.05f),new Vector2(.982f,.95f),Palette.Paper).rectTransform;
            turnLabel=Label("Current turn number",cornerPaper,new Vector2(.08f,.32f),new Vector2(.92f,.89f),"",29,Palette.Ink,TextAlignmentOptions.Center);
            turnLabel.fontStyle=FontStyles.Bold;
            turnDetail=Label("Current turn phase",cornerPaper,new Vector2(.08f,.025f),new Vector2(.92f,.36f),"",16,Palette.Wine,TextAlignmentOptions.Center);
            AddSketchbookBinding(turnPanel,4);
            turnIntro=Rect("Turn start announcement",root,new Vector2(.36f,.43f),new Vector2(.64f,.57f));
            turnIntroGroup=turnIntro.gameObject.AddComponent<CanvasGroup>();
            turnIntroGroup.blocksRaycasts=false; turnIntroGroup.interactable=false;
            Panel("Sketchbook cover",turnIntro,new Vector2(-.012f,-.025f),new Vector2(1.012f,1.025f),Palette.Wine);
            Panel("Next sketchbook sheet",turnIntro,new Vector2(.008f,.01f),new Vector2(.992f,.98f),Palette.Hex("#E9DFC9"));
            turnIntroPaper=Panel("Turn announcement paper",turnIntro,Vector2.zero,Vector2.one,Palette.Paper).rectTransform;
            turnIntroPaper.pivot=new Vector2(.5f,1);
            turnIntroPaper.offsetMin=turnIntroPaper.offsetMax=Vector2.zero;
            for(int line=0;line<3;line++)
            {
                float y=.24f+line*.23f;
                Panel("Sketchbook ruled line "+line,turnIntroPaper,new Vector2(.08f,y),new Vector2(.92f,y+.008f),Palette.Alpha(Palette.Muted,.18f));
            }
            turnIntroLabel=Label("Turn start number",turnIntroPaper,new Vector2(.08f,.33f),new Vector2(.92f,.88f),"",48,Palette.Ink,TextAlignmentOptions.Center);
            turnIntroLabel.fontStyle=FontStyles.Bold;
            turnIntroDetail=Label("Turn start detail",turnIntroPaper,new Vector2(.08f,.1f),new Vector2(.92f,.35f),"",19,Palette.Wine,TextAlignmentOptions.Center);
            AddSketchbookBinding(turnIntro,7);
            StopTurnIntro();
        }
        void AddSketchbookBinding(RectTransform book,int rings)
        {
            var rail=Rect("Sketchbook spiral binding",book,new Vector2(.08f,.9f),new Vector2(.92f,1.1f));
            var binding=rail.gameObject.AddComponent<SketchbookBinding>();
            binding.color=Palette.Ink; binding.raycastTarget=false; binding.SetRings(rings);
        }
        void RefreshTurnDisplay(CombatModel model)
        {
            bool visible=model.Phase!=BattlePhase.Setup;
            turnPanel.gameObject.SetActive(visible);
            if(!visible)
            { StopTurnIntro(); turnEncounter=null; announcedRound=announcedTurn=-1; return; }
            turnLabel.text=$"{model.BattleTurn+1}턴";
            string phase=model.Phase==BattlePhase.Enemy ? "적 차례" : model.Finished ? "원정 종료" : model.Phase==BattlePhase.RoundCleared ? "라운드 완료" : "플레이어 차례";
            turnDetail.text=$"{model.Round}라운드 · {phase}";
            turnDetail.color=model.Phase==BattlePhase.Enemy ? Palette.Wine : Palette.Ink;
            var encounter=model.Enemies.Count>0 ? model.Enemies[0] : null;
            if(model.Phase==BattlePhase.Choose && (announcedRound!=model.Round || announcedTurn!=model.BattleTurn || !ReferenceEquals(turnEncounter,encounter)))
            {
                announcedRound=model.Round; announcedTurn=model.BattleTurn; turnEncounter=encounter;
                turnIntroLabel.text=turnLabel.text; turnIntroDetail.text=$"{model.Round}라운드 · 플레이어 턴";
                turnIntroAge=0; turnIntroGroup.alpha=1;
                turnIntroPaper.localRotation=Quaternion.identity; turnIntroPaper.localScale=Vector3.one;
                turnIntro.localScale=Vector3.one; turnIntro.anchoredPosition=Vector2.zero;
                turnIntro.gameObject.SetActive(true);
            }
            else if(model.Phase!=BattlePhase.Choose) StopTurnIntro();
        }
        void StopTurnIntro()
        {
            turnIntroAge=TurnIntroDuration; turnIntroGroup.alpha=0;
            turnIntro.gameObject.SetActive(false);
        }
        void AdvanceTurnIntro()
        {
            if(controller.Paused || !turnIntro.gameObject.activeSelf) return;
            turnIntroAge+=Mathf.Min(Time.unscaledDeltaTime,.05f);
            float exit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(TurnIntroHold,TurnIntroDuration,turnIntroAge));
            float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.94f,exit));
            turnIntroGroup.alpha=1-fade;
            turnIntro.localScale=Vector3.one; turnIntro.anchoredPosition=Vector2.zero;
            turnIntroPaper.localRotation=Quaternion.Euler(-96*exit,0,0);
            turnIntroPaper.localScale=Vector3.one;
            if(turnIntroAge>=TurnIntroDuration) StopTurnIntro();
        }
        void UpdateEnemyHealth(int index,EnemyState enemy)
        {
            var trail=enemyHealthTrails[index];
            if(!ReferenceEquals(enemyHealthOwners[index],enemy))
            { trail.Clear(); enemyHealthOwners[index]=enemy; }
            trail.SetHealth(enemy.Health,enemy.MaxHealth);
            enemyFills[index].rectTransform.anchorMax=new Vector2((float)trail.CurrentFraction,1);
            DrawEnemyDamageTrail(index);
        }
        void DrawEnemyDamageTrail(int index)
        {
            var trail=enemyHealthTrails[index]; var image=enemyDamageFills[index];
            image.gameObject.SetActive(trail.HasTrail);
            image.rectTransform.anchorMin=new Vector2((float)trail.CurrentFraction,0);
            image.rectTransform.anchorMax=new Vector2((float)trail.TrailingFraction,1);
        }
        public void ShowImpact(TurnResult result,bool includeRecipients=true,bool showCritical=true)
        {
            StartPaintImpact(result.TargetIndex);
            string effect="";
            if(result.Recipe!=null)
            {
                switch(result.Recipe.Name)
                {
                    case "주황": effect="강타"; break;
                    case "초록": effect=result.Stopped ? "돌진 저지" : result.DamageReduced>0 ? "돌진 약화" : "덩굴선"; break;
                    case "보라": effect=result.BrokeGuard ? "방어 파괴" : result.ExposureGranted>0 ? "방어 약화" : "부분 관통"; break;
                    default: effect=result.Recipe.Move; break;
                    case "하늘": effect=(result.Reaction?.GuardPenetration ?? 1)>=1 ? "방어 관통" : "부분 관통"; break;
                }
                if(result.Reaction?.IsPure ?? false) effect=result.Recipe.Move+" · 100%";
            }
            if(includeRecipients && result.Allies!=null && (result.Reaction!=null || result.Source==AttackSource.Skill))
                foreach(var ally in result.Allies) ShowAllyImpact(ally,result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : Palette.PigmentColor(result.Actor));
            if(result.Source==AttackSource.Counter) effect=string.IsNullOrEmpty(effect) ? (result.Grade==TimingGrade.Perfect ? "강한 반격" : "반격") : "반격 · "+effect;
            if(result.Reaction!=null && !result.Reaction.IsPure)
                effect+=(effect.Length>0 ? "\n" : "")+$"{Expeditions.ColorName(result.Reaction.BaseColor)}·{Expeditions.ColorName(result.Reaction.FinishColor)} 잔향";
            if(result.Source==AttackSource.Skill && result.Reaction==null) effect="스킬 효과 · "+controller.Model.Painters[result.ActorIndex].Definition.SkillName;
            else if(result.Reaction==null && result.Source!=AttackSource.Counter)
                effect=result.BrokeGuard ? "호위 해제!" : result.Stopped ? "저지!" : result.DamageReduced>0 ? $"약화 {result.DamageReduced}" : effect;
            if(result.Reaction==null && result.Source!=AttackSource.Skill && result.Source!=AttackSource.Counter && !result.Critical)
                effect=(result.Grade==TimingGrade.Good ? "Good" : "Miss")+(effect.Length>0 ? " · "+effect : "");
            if(includeRecipients && result.Splashes!=null && result.Splashes.Count>0)
            {
                effect+=(effect.Length>0 ? "\n" : "")+"전체 번짐!";
                foreach(var splash in result.Splashes) ShowSplashImpact(splash);
            }
            ShowHit(result.TargetIndex,effect,result.Outgoing,showCritical && result.Critical && result.Reaction==null && result.Source!=AttackSource.Skill);
        }
        public void ShowPassive(int painter)
        {
            if(painter<0 || painter>=passiveLabels.Length)return;
            passiveAges[painter]=0;passiveLabels[painter].alpha=1;passiveLabels[painter].gameObject.SetActive(true);
        }
        public void ShowAllyImpact(AllyImpact ally,Color color,bool includeCharge=true)
        {
            string friendly=ally.Healing>0 ? $"회복 +{ally.Healing}" : "";
            if(ally.Shield>0) friendly+=(friendly.Length>0 ? "\n" : "")+$"<color=#9CDAF4>보호막 +{ally.Shield}</color>";
            if(includeCharge && ally.Charge>0) friendly+=(friendly.Length>0 ? "\n" : "")+$"<color=#35D6C7>충전 +{ally.Charge}</color>";
            if(friendly.Length>0) ShowAllyEffect(ally.PainterIndex,friendly,color);
        }
        public void ShowShieldAbsorption(int painter,int amount)
        { if(amount>0) ShowAllyEffect(painter,$"보호막 {amount} 흡수",Palette.Shield); }
        public void ShowTacticalOutcome(int target,string text)
        { impactTarget=target;impactAge=0;impactLabel.text=text;impactLabel.gameObject.SetActive(true); }
        public void ShowPaintWash(int target,double amount)=>ShowTacticalOutcome(target,$"색 -{amount:0}%");
        public void ShowBurnHit(int target,int damage) {if(damage>0) ShowHit(target,"잔불",damage);}
        void UpdateShield(int index,PainterState painter)
        {
            var trail=shieldTrails[index];
            if(!ReferenceEquals(shieldOwners[index],painter))
            { shieldOwners[index]=painter; shieldCapacities[index]=0; trail.Clear(); }
            if(painter.Shield>shieldCapacities[index])
            { shieldCapacities[index]=painter.Shield; trail.Clear(); }
            trail.SetHealth(painter.Shield,Mathf.Max(1,shieldCapacities[index]));
            DrawShield(index);
        }
        void DrawShield(int index)
        {
            var trail=shieldTrails[index];
            float current=(float)trail.CurrentFraction,tail=(float)trail.TrailingFraction;
            shieldFills[index].rectTransform.anchorMax=new Vector2(current,1);
            shieldDamageFills[index].rectTransform.anchorMin=new Vector2(current,0);
            shieldDamageFills[index].rectTransform.anchorMax=new Vector2(tail,1);
            shieldDamageFills[index].gameObject.SetActive(trail.HasTrail);
            if(!trail.HasTrail && current<=0) shieldCapacities[index]=0;
        }
        public void ShowSplashImpact(SplashImpact splash)
        {
            StartPaintImpact(splash.TargetIndex);
            spreadAge=0;
            var label=spreadLabels[splash.TargetIndex];
            label.text=(splash.Reaction!=null ? splash.Reaction.Recipe.Name+" 연쇄!\n" : "")+$"{splash.Damage} 피해";
            label.gameObject.SetActive(true);
        }
        void ShowAllyEffect(int index,string text,Color color)
        {
            allyEffectAges[index]=0;
            allyEffectLabels[index].text=text; allyEffectLabels[index].color=color;
            allyEffectLabels[index].gameObject.SetActive(true);
        }
        void StartPaintImpact(int index)
        {
            if(index<0 || index>=paintShown.Length || controller.Stage.IsStackHidden(index))return;
            if(controller.Stage.TryGetStackPreview(index,out _,out float fill))
            {paintShown[index]=paintGoals[index]=fill;paintFills[index].rectTransform.anchorMax=new Vector2(fill,1);return;}
            float goal=Mathf.Clamp01((float)(controller.Model.Enemies[index].PaintPercent/100));
            if(goal<=paintShown[index])return;
            paintGoals[index]=goal;paintShown[index]=Mathf.Lerp(paintShown[index],goal,.22f);
            paintImpactStarts[index]=paintShown[index];paintImpactAges[index]=0;
            paintFills[index].rectTransform.anchorMax=new Vector2(paintShown[index],1);
        }
        public void ShowCounter(int target,int damage) => ShowHit(target,"반격",damage);
        void ShowHit(int target,string effect,int damage,bool critical=false)
        {
            if(!impactLabel) return;
            impactTarget=target; impactAge=0;
            impactLabel.text=(string.IsNullOrEmpty(effect) ? "" : effect+"\n")+(critical ? $"<b><size=112%><color=#F4D997>Perfect! {damage} 피해</color></size></b>" : $"{damage} 피해");
            impactLabel.gameObject.SetActive(true);
        }
        void AdvanceCardSelection()
        {
            if(controller.Paused)return;
            for(int i=0;i<partyCards.Length;i++)
            {
                if(!partyCards[i] || !partyCards[i].gameObject.activeSelf)continue;
                cardSelectionAges[i]+=Time.unscaledDeltaTime;float age=cardSelectionAges[i];
                float pop=age<.22f ? Mathf.Sin(age/.22f*Mathf.PI)*.018f : 0;
                float target=cardSelected[i] ? 1.012f+pop : 1;
                partyCards[i].transform.localScale=Vector3.Lerp(partyCards[i].transform.localScale,Vector3.one*target,1-Mathf.Exp(-Time.unscaledDeltaTime*22));
                if(cardSelected[i])
                {
                    float alpha=.88f+.12f*Mathf.Sin(age*2.5f);
                    cardOutlines[i].effectColor=Palette.Alpha(CardSelectionColor,alpha);
                    cardSelectionMarks[i].color=Palette.Alpha(CardSelectionColor,alpha);
                }
            }
        }
        void LateUpdate()
        {
            if(!controller || !canvas) return;
            AdvanceTurnIntro();
            AdvanceCardSelection();
            if(!controller.Paused) for(int i=0;i<shieldTrails.Length;i++) if(shieldTrails[i].Advance(Time.unscaledDeltaTime))
            {
                DrawShield(i);
                if(!shieldTrails[i].HasTrail && shieldTrails[i].CurrentFraction<=0) painterShieldLabels[i].gameObject.SetActive(false);
            }
            if(!controller.Paused) for(int i=0;i<paintFills.Length;i++)
            {
                if(paintImpactAges[i]<.12f)
                {
                    paintImpactAges[i]+=Time.unscaledDeltaTime;
                    float t=Mathf.Clamp01(paintImpactAges[i]/.12f);
                    paintShown[i]=Mathf.Lerp(paintImpactStarts[i],paintGoals[i],1-Mathf.Pow(1-t,3));
                }
                else paintShown[i]=Mathf.MoveTowards(paintShown[i],paintGoals[i],Time.unscaledDeltaTime*1.65f);
                paintFills[i].rectTransform.anchorMax=new Vector2(paintShown[i],1);
            }
            for(int i=0;i<paintFills.Length;i++) if(controller.Stage.TryGetStackPreview(i,out var reaction,out float fill))
            {
                stackBadges[i].gameObject.SetActive(true);
                paintShown[i]=paintGoals[i]=fill;
                paintFills[i].rectTransform.anchorMax=new Vector2(fill,1);
                var color=Palette.Gold;
                paintFills[i].color=stackSwatches[i].color=color;
                stackLabels[i].text=$"{fill*100:0}% / 100%";
                actionFocus.text=$"물감 누적 · {controller.Model.Enemies[i].Name}";
            }
            else if(controller.Stage.IsStackHidden(i)) stackBadges[i].gameObject.SetActive(false);
            if(!controller.Paused) for(int i=0;i<enemyHealthTrails.Length;i++)
                if(enemyHealthTrails[i].Advance(Time.unscaledDeltaTime))
                {
                    DrawEnemyDamageTrail(i);
                    if(!enemyHealthTrails[i].HasTrail && enemyHealthOwners[i]!=null && !enemyHealthOwners[i].Alive)
                        enemyCards[i].gameObject.SetActive(false);
                }
            var root=(RectTransform)canvas.transform;
            Vector2 Project(Vector3 position)
            {
                var viewport=controller.Stage.StageCamera.WorldToViewportPoint(position);
                return new Vector2((viewport.x-.5f)*root.rect.width,(viewport.y-.5f)*root.rect.height);
            }
            for(int i=0;i<painterHealthLabels.Length;i++) if(painterHealthLabels[i].gameObject.activeSelf) painterHealthLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterLabelPosition(i));
            for(int i=0;i<painterStatusLabels.Length;i++) if(painterStatusLabels[i].gameObject.activeSelf)
                painterStatusLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterLabelPosition(i))+Vector2.down*(painterShieldLabels[i].gameObject.activeSelf ? 58 : 34);
            for(int i=0;i<painterShieldLabels.Length;i++) if(painterShieldLabels[i].gameObject.activeSelf)
                painterShieldLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterLabelPosition(i))+Vector2.down*28;
            for(int i=0;i<painterNameLabels.Length;i++) if(painterNameLabels[i].gameObject.activeSelf) painterNameLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterClickPosition(i))+Vector2.up*90;
            for(int i=0;i<allyEffectLabels.Length;i++)
            {
                if(!allyEffectLabels[i].gameObject.activeSelf) continue;
                if(!controller.Paused) allyEffectAges[i]+=Time.unscaledDeltaTime;
                allyEffectLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterEffectPosition(i))+Vector2.up*(allyEffectAges[i]*20);
                allyEffectLabels[i].alpha=1-Mathf.InverseLerp(.85f,1.25f,allyEffectAges[i]);
                if(allyEffectAges[i]>=1.25f) allyEffectLabels[i].gameObject.SetActive(false);
            }
            for(int i=0;i<passiveLabels.Length;i++)if(passiveLabels[i].gameObject.activeSelf)
            {
                if(!controller.Paused)passiveAges[i]+=Time.unscaledDeltaTime;
                passiveLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterEffectPosition(i))+Vector2.up*(54+passiveAges[i]*8);
                passiveLabels[i].alpha=1-Mathf.InverseLerp(.25f,.62f,passiveAges[i]);
                if(passiveAges[i]>=.62f || controller.Model.Finished || controller.Model.Phase==BattlePhase.Setup)passiveLabels[i].gameObject.SetActive(false);
            }
            for(int i=0;i<painterTargets.Length;i++)
            {
                var rect=(RectTransform)painterTargets[i].transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.sizeDelta=new Vector2(85,160);
                rect.anchoredPosition=Project(controller.Stage.PainterClickPosition(i));
            }
            for(int i=0;i<enemyCards.Length && i<controller.Model.Enemies.Count;i++)
            {
                statusLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.EnemyStackPosition(i))+Vector2.up*130;
                var targetRect=(RectTransform)enemyTargets[i].transform;
                targetRect.sizeDelta=new Vector2(controller.Model.IsBossRound ? 260 : 140,controller.Model.IsBossRound ? 240 : 145);
                targetRect.anchoredPosition=Project(controller.Stage.EnemyFootPosition(i))+Vector2.up*(controller.Model.IsBossRound ? 130 : 72);
                bool marked=controller.Model.Phase==BattlePhase.Enemy ? ReferenceEquals(controller.Model.Enemies[i],controller.Model.ActingEnemy) : i==controller.Model.TargetIndex;
                if(marked) targetMarker.anchoredPosition=Project(controller.Stage.EnemyStackPosition(i))+Vector2.up*70;
                if(stackBadges[i].gameObject.activeSelf)
                {
                    stackBadges[i].sizeDelta=new Vector2(270,78);
                    stackBadges[i].anchoredPosition=Project(controller.Stage.EnemyStackPosition(i));
                }
                if(!enemyCards[i].gameObject.activeSelf) continue;
                var rect=(RectTransform)enemyCards[i].transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                bool boss=controller.Model.IsBossRound;
                rect.sizeDelta=new Vector2(boss ? 180 : 126,42);
                rect.anchoredPosition=Project(boss ? controller.Stage.EnemyLabelPosition(i) : controller.Stage.EnemyFootPosition(i))+(boss ? Vector2.zero : Vector2.down*40);
            }
            if(!controller.Paused) spreadAge+=Time.unscaledDeltaTime;
            for(int i=0;i<spreadLabels.Length;i++) if(spreadLabels[i].gameObject.activeSelf)
            {
                spreadLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.EnemyImpactPosition(i))+Vector2.up*(spreadAge*24);
                spreadLabels[i].alpha=1-Mathf.InverseLerp(1.0f,1.6f,spreadAge);
                if(spreadAge>=1.6f) spreadLabels[i].gameObject.SetActive(false);
            }
            if(impactLabel.gameObject.activeSelf)
            {
                if(!controller.Paused) impactAge+=Time.unscaledDeltaTime;
                impactLabel.rectTransform.anchoredPosition=Project(controller.Stage.EnemyImpactPosition(impactTarget))+Vector2.up*(impactAge*24);
                impactLabel.alpha=1-Mathf.InverseLerp(.85f,1.25f,impactAge);
                if(impactAge>=1.25f) impactLabel.gameObject.SetActive(false);
            }
        }
        static string Hex(Color color)=>ColorUtility.ToHtmlStringRGB(color);
        // A filled glyph with its own ink outline drawn on top (same advance width), so it reads on any card color.
        static string Dot(Color color,string glyph="●")=>$"<color=#{Hex(color)}>{glyph}</color><space=-1em><color=#302737>{(glyph=="◆" ? "◇" : glyph=="★" ? "☆" : "○")}</color>";
        // What this painter would do now, drawn instead of described: bold damage, the paint on the target and the
        // painter's paint, and the color it turns into (◆ mix, ★ pure) with its chain or pure multiplier in gold.
        static string CardForecast(CombatModel model,int painterIndex,bool skill,int targetIndex,bool showActor=false)
        {
            var forecast=model.ForecastChoice(painterIndex,skill,targetIndex);
            if(!forecast.Valid) return "";
            var text=new System.Text.StringBuilder();
            text.Append($"<b>{forecast.Damage}</b>  ");
            if(forecast.BaseColor.HasValue) text.Append(Dot(Palette.PigmentColor(forecast.BaseColor.Value)));
            if(showActor || !forecast.BaseColor.HasValue) text.Append(Dot(Palette.PigmentColor(forecast.Actor)));
            var reaction=forecast.FirstReaction;
            if(reaction!=null)
            {
                text.Append($"→<size=125%>{Dot(Palette.ReactionColor(reaction),reaction.IsPure ? "★" : "◆")}</size>");
                double multiplier=reaction.IsPure ? CombatModel.PurePotency : CombatModel.ChainPotency(forecast.ChainStep);
                if(multiplier>1) text.Append($"<color=#{Hex(Palette.Gold)}>×{multiplier:0.##}</color>");
                if(forecast.Reactions>1) text.Append($"<size=80%>+{forecast.Reactions-1}</size>");
            }

            if(forecast.Kills) text.Append($" <color=#{Hex(Palette.Gold)}>처치</color>");
            else if(reaction==null) text.Append($" {forecast.PaintAfter:0}%");
            return text.ToString();
        }
        void OnDestroy() { if(controller) controller.Changed-=Refresh; }
    }
}
