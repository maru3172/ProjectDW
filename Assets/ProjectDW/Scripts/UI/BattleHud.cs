// Target: Unity 6000.6 / uGUI. Health follows every painter; the selection has a separate outline.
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
        RectTransform targetMarker;
        TargetArrow targetArrow;
        readonly UnityEngine.UI.Button[] enemyTargets = new UnityEngine.UI.Button[3];
        readonly TMP_Text[] painterNameLabels = new TMP_Text[4];
        Canvas canvas;
        RectTransform endPanel, pausePanel;
        TMP_Text endTitle, continueLabel;
        readonly TMP_Text[] painterHealthLabels = new TMP_Text[4];
        readonly TMP_Text[] allyEffectLabels = new TMP_Text[4];
        readonly float[] allyEffectAges = {2,2,2,2};
        readonly RectTransform[] stackBadges = new RectTransform[3];
        readonly TMP_Text[] stackLabels = new TMP_Text[3];
        readonly UnityEngine.UI.Image[] stackSwatches = new UnityEngine.UI.Image[3];
        readonly UnityEngine.UI.Image[] paintFills = new UnityEngine.UI.Image[3];
        readonly UnityEngine.UI.Button[] partyCards=new UnityEngine.UI.Button[4];
        readonly UnityEngine.UI.Image[] chargeFills=new UnityEngine.UI.Image[4];
        readonly TMP_Text[] chargeLabels=new TMP_Text[4];
        readonly TMP_Text[] spreadLabels=new TMP_Text[3];
        readonly TMP_Text[] statusLabels=new TMP_Text[3];
        float spreadAge=2;
        TMP_Text talentLabel, previewLabel, skillLabel;
        UnityEngine.UI.Button skill;
        TMP_Text impactLabel;
        int impactTarget;
        float impactAge = 2;
        UnityEngine.UI.Button attack, wait, continueButton, timingSurface;
        readonly UnityEngine.UI.Button[] painterTargets = new UnityEngine.UI.Button[4];
        readonly UnityEngine.UI.Button[] enemyCards = new UnityEngine.UI.Button[3];
        readonly UnityEngine.UI.Image[] enemyFills = new UnityEngine.UI.Image[3];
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
                var nameLabel=Label("Painter name "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",19,Palette.Paper,TextAlignmentOptions.Center);
                nameLabel.rectTransform.sizeDelta=new Vector2(100,32); nameLabel.outlineColor=Palette.Ink; nameLabel.outlineWidth=.18f;
                painterNameLabels[i]=nameLabel;
                var effect=Label("Ally effect "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",24,Palette.Paper,TextAlignmentOptions.Center);
                effect.rectTransform.sizeDelta=new Vector2(240,72);
                effect.outlineColor=Palette.Ink; effect.outlineWidth=.18f;
                effect.gameObject.SetActive(false); allyEffectLabels[i]=effect;
            }
            attack=Button("Attack",root,new Vector2(.56f,.045f),new Vector2(.66f,.12f),"공격",Palette.Paper,controller.Proceed,out _);
            wait=Button("Wait",root,new Vector2(.67f,.045f),new Vector2(.755f,.12f),"대기",Palette.Paper,controller.Wait,out var waitLabel); waitLabel.fontSize=20;
            skill=Button("Charged skill",root,new Vector2(.765f,.045f),new Vector2(.965f,.12f),"",Palette.Gold,controller.UseSkill,out skillLabel);
            skillLabel.fontSize=20;
            for(int i=0;i<4;i++)
            {
                int slot=i; float x=.035f+i*.127f;
                partyCards[i]=Button("Party charge "+i,root,new Vector2(x,.035f),new Vector2(x+.118f,.125f),"",Palette.Paper,()=>controller.ChoosePainter(slot),out chargeLabels[i]);
                chargeLabels[i].fontSize=18;
                chargeLabels[i].rectTransform.anchorMin=new Vector2(.04f,.22f);
                var rail=Panel("Skill charge rail",partyCards[i].transform,new Vector2(.06f,.08f),new Vector2(.94f,.17f),Palette.HealthEmpty);
                chargeFills[i]=Panel("Skill charge fill",rail.transform,Vector2.zero,new Vector2(0,1),Palette.Gold);
            }
            var talent=Panel("Painter talent",root,new Vector2(.035f,.145f),new Vector2(.54f,.26f),Palette.Alpha(Palette.Paper,.94f));
            talentLabel=Label("Passive and charge",talent.transform,new Vector2(.025f,.50f),new Vector2(.975f,.96f),"",19,Palette.Wine);
            previewLabel=Label("Paint forecast",talent.transform,new Vector2(.025f,.04f),new Vector2(.975f,.52f),"",17,Palette.Ink);
            for(int i=0;i<3;i++)
            {
                int index=i;
                enemyTargets[i]=Button("Select enemy body "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",Color.clear,()=>controller.ChooseTarget(index),out _);
                statusLabels[i]=Label("Enemy color status "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",17,Palette.Paper,TextAlignmentOptions.Center);
                statusLabels[i].rectTransform.sizeDelta=new Vector2(250,28); statusLabels[i].outlineColor=Palette.Ink; statusLabels[i].outlineWidth=.16f;
                spreadLabels[i]=Label("Spread impact "+i,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",23,Palette.Paper,TextAlignmentOptions.Center);
                spreadLabels[i].rectTransform.sizeDelta=new Vector2(200,95);
                spreadLabels[i].outlineColor=Palette.Ink; spreadLabels[i].outlineWidth=.18f; spreadLabels[i].gameObject.SetActive(false);
                enemyCards[i]=Button("Enemy health "+i,root,new Vector2(.6f,.6f),new Vector2(.74f,.68f),"",Palette.Alpha(Palette.Ink,.82f),()=>controller.ChooseTarget(index),out enemyLabels[i]);
                enemyLabels[i].rectTransform.anchorMin=new Vector2(.06f,.54f); enemyLabels[i].rectTransform.anchorMax=new Vector2(.94f,.95f); enemyLabels[i].fontSize=17; enemyLabels[i].color=Palette.Paper;
                enemyLabels[i].gameObject.SetActive(false);
                enemyNumbers[i]=Label("Enemy HP number",enemyCards[i].transform,new Vector2(.05f,.25f),new Vector2(.95f,.95f),"",21,Palette.Paper,TextAlignmentOptions.Center);
                enemyNumbers[i].fontStyle=FontStyles.Bold;
                var rail=Panel("Enemy HP rail",enemyCards[i].transform,new Vector2(.06f,.08f),new Vector2(.94f,.18f),Palette.HealthEmpty);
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
            impactLabel.rectTransform.sizeDelta=new Vector2(360,125);
            impactLabel.outlineColor=Palette.Ink; impactLabel.outlineWidth=.18f;
            impactLabel.gameObject.SetActive(false);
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
            for(int i=0;i<painterHealthLabels.Length;i++)
            {
                bool visible=i<model.Painters.Count && model.Phase!=BattlePhase.Setup;
                painterHealthLabels[i].gameObject.SetActive(visible); painterNameLabels[i].gameObject.SetActive(visible);
                if(visible)
                {
                    var painter=model.Painters[i];
                    string state=controller.ActivePainterIndex==i ? "공격 중 · " : model.Phase==BattlePhase.Enemy && model.DefenderIndex==i ? "방어 대상 · " : model.SelectedPainterIndex==i ? "선택 · " : "";
                    painterHealthLabels[i].text=$"{painter.Health} / {PainterState.MaxHealth}";
                    painterHealthLabels[i].color=state.Length>0 ? Palette.Wine : Palette.Ink;
                    painterNameLabels[i].text=painter.Name;
                    painterNameLabels[i].color=state.Length>0 ? Palette.Gold : Palette.Paper;
                    painterNameLabels[i].fontStyle=state.Length>0 ? FontStyles.Bold : FontStyles.Normal;
                }
            }
            for(int i=0;i<painterTargets.Length;i++) painterTargets[i].gameObject.SetActive(choosing && i<model.Painters.Count && model.CanAct(i));
            attack.gameObject.SetActive(choosing); wait.gameObject.SetActive(choosing);
            attack.interactable=wait.interactable=!controller.Paused && model.Selected.Count==1;
            var focused=model.SelectedPainter;
            talentLabel.transform.parent.gameObject.SetActive(choosing);
            talentLabel.text=focused==null ? "화가 선택 · 1–4 / 방향키" : $"{focused.Name} · {focused.Definition.PassiveName} · {focused.Definition.PassiveDescription}";
            previewLabel.text=model.ActionPreview();
            skill.gameObject.SetActive(choosing);
            skill.interactable=!controller.Paused && focused?.SkillReady==true;
            skillLabel.text=focused?.SkillReady==true ? focused.Definition.SkillName+" · F" : $"스킬 충전 {focused?.Charge ?? 0} / 100";
            for(int i=0;i<partyCards.Length;i++)
            {
                bool visible=i<model.Painters.Count && !end; partyCards[i].gameObject.SetActive(visible);
                if(!visible) continue;
                var painter=model.Painters[i]; bool ready=painter.SkillReady;
                chargeLabels[i].text=$"{i+1} {painter.Name} · {(painter.Alive ? ready ? "FULL!" : painter.Charge+"%" : "쓰러짐")}\n{(!painter.Alive ? "휴식" : model.HasActed(i) ? "행동 완료" : "행동 가능")}";
                partyCards[i].image.color=painter.Alive ? Palette.PigmentColor(painter.Color) : Palette.Muted;
                partyCards[i].interactable=!controller.Paused && model.CanAct(i);
                var outline=partyCards[i].GetComponent<UnityEngine.UI.Outline>();
                if(!outline) outline=partyCards[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectDistance=new Vector2(2,-2); outline.effectColor=ready ? Palette.Gold : Palette.Wine;
                outline.enabled=ready || model.SelectedPainterIndex==i;
                chargeFills[i].color=ready ? Palette.Gold : Palette.PigmentColor(painter.Color);
                chargeFills[i].rectTransform.anchorMax=new Vector2(painter.Charge/100f,1);
            }
            timingSurface.gameObject.SetActive(controller.AwaitingAttackInput || controller.AwaitingDefenseInput);
            timingSurface.interactable=!controller.Paused;
            for(int i=0;i<enemyCards.Length;i++)
            {
                bool visible=i<model.Enemies.Count && model.Enemies[i].Alive && !end;
                statusLabels[i].gameObject.SetActive(visible);
                if(visible)
                {
                    var state=model.Enemies[i];
                    statusLabels[i].text=(state.Burn>0 ? $"잔불 {state.Burn} × {state.BurnTurns}  " : "")+(state.ExposureBonus>0 ? $"약점 +{state.ExposureBonus}  " : "")+(state.DamageReduction>0 ? $"피해 -{state.DamageReduction}" : "");
                }
                var layers=visible ? (i==model.TargetIndex && controller.DisplayedReaction!=null ? controller.DisplayedReaction.RemainingPaint : model.Enemies[i].PaintLayers) : null;
                double percent=0; if(layers!=null) foreach(var layer in layers) percent+=layer.Percent;
                bool painted=visible && layers!=null && layers.Count>0 && percent>0;
                stackBadges[i].gameObject.SetActive(painted);
                if(painted)
                {
                    var pigment=layers[layers.Count-1].Color;
                    stackSwatches[i].color=Palette.PigmentColor(pigment);
                    var paintedEnemy=model.Enemies[i];
                    var names=new List<string>();
                    foreach(var layer in layers) names.Add($"<color=#{ColorUtility.ToHtmlStringRGB(Palette.PigmentColor(layer.Color))}>{Expeditions.ColorName(layer.Color)} {layer.Percent:0}</color>");
                    stackLabels[i].text=string.Join(" → ",names)+$"\n{percent:0}% / 100%";
                    paintFills[i].color=Palette.PigmentColor(pigment);
                    paintFills[i].rectTransform.anchorMax=new Vector2(Mathf.Clamp01((float)(percent/100)),1);
                }
                enemyCards[i].gameObject.SetActive(visible); if(!visible) continue;
                var enemy=model.Enemies[i];
                enemyLabels[i].gameObject.SetActive(true);
                enemyLabels[i].text=(model.Phase==BattlePhase.Enemy && ReferenceEquals(enemy,model.ActingEnemy) ? "공격 중 · " : "")+enemy.Name;
                enemyLabels[i].rectTransform.anchorMin=new Vector2(-.3f,1.04f); enemyLabels[i].rectTransform.anchorMax=new Vector2(1.3f,1.65f);
                enemyLabels[i].outlineColor=Palette.Ink; enemyLabels[i].outlineWidth=.18f;
                enemyNumbers[i].text=$"{enemy.Health} / {enemy.MaxHealth}";
                enemyFills[i].rectTransform.anchorMax=new Vector2(enemy.Health/(float)enemy.MaxHealth,1);
                // Health remains visible during animation; click input is only accepted in Choose.
                enemyCards[i].interactable=!controller.Paused;
                enemyCards[i].image.color=model.IsBossRound ? Palette.Alpha(i==model.TargetIndex ? Palette.Wine : Palette.Ink,.88f) : Color.clear;
                enemyFills[i].transform.parent.gameObject.SetActive(model.IsBossRound);
                enemyNumbers[i].color=model.IsBossRound ? Palette.Paper : Palette.Ink;
                enemyNumbers[i].outlineColor=model.IsBossRound ? Palette.Ink : Palette.Paper;
                enemyNumbers[i].outlineWidth=.12f;
            }
            actionFocus.text=controller.CurrentActionText+(choosing ? " · 적 클릭 / Q·E: 적 변경" : "");
            targetMarker.gameObject.SetActive(!end && model.Phase!=BattlePhase.Setup);
            targetArrow.color=model.Phase==BattlePhase.Enemy ? Palette.Wine : Palette.Gold;
            for(int i=0;i<enemyTargets.Length;i++) enemyTargets[i].gameObject.SetActive(choosing && i<model.Enemies.Count && model.Enemies[i].Alive && !controller.Paused);
            endPanel.gameObject.SetActive(end);
            endTitle.text=model.Phase==BattlePhase.RoundCleared ? $"{model.Round}라운드 완료" : model.Phase==BattlePhase.Won ? $"{model.Location.Name} 완료" : "원정 실패";
            continueLabel.text=model.Phase==BattlePhase.RoundCleared ? "다음 라운드" : "다시 도전";
            pausePanel.gameObject.SetActive(controller.Paused);
        }
        public void ShowImpact(TurnResult result)
        {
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
            if(result.Allies!=null && (result.Reaction!=null || result.Source==AttackSource.Skill)) foreach(var ally in result.Allies)
            {
                string friendly=ally.Healing>0 ? $"회복 +{ally.Healing}" : "";
                if(ally.Shield>0) friendly+=(friendly.Length>0 ? "\n" : "")+$"보호막 +{ally.Shield}";
                if(ally.Charge>0) friendly+=(friendly.Length>0 ? "\n" : "")+$"충전 +{ally.Charge}";
                if(friendly.Length>0) ShowAllyEffect(ally.PainterIndex,friendly,result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : Palette.PigmentColor(result.Actor));
            }
            if(result.Source==AttackSource.Counter) effect=string.IsNullOrEmpty(effect) ? "반격" : "반격 · "+effect;
            if(result.Reaction!=null && !result.Reaction.IsPure)
                effect+=(effect.Length>0 ? "\n" : "")+$"{Expeditions.ColorName(result.Reaction.BaseColor)}·{Expeditions.ColorName(result.Reaction.FinishColor)} 잔향";
            if(!string.IsNullOrEmpty(result.PassiveTriggered)) effect+=(effect.Length>0 ? "\n" : "")+result.PassiveTriggered;
            if(result.Source==AttackSource.Skill) effect=controller.Model.Painters[result.ActorIndex].Definition.SkillName+"\n"+effect;
            if(result.Splashes!=null && result.Splashes.Count>0)
            {
                effect+=(effect.Length>0 ? "\n" : "")+"전체 번짐!";
                spreadAge=0;
                foreach(var splash in result.Splashes)
                {
                    var label=spreadLabels[splash.TargetIndex];
                    label.text=(splash.Reaction!=null ? splash.Reaction.Recipe.Name+" 연쇄!" : "물감 번짐")+$"\n{ splash.Damage} 피해";
                    label.gameObject.SetActive(true);
                }
            }
            ShowHit(result.TargetIndex,effect,result.Outgoing);
        }
        void ShowAllyEffect(int index,string text,Color color)
        {
            allyEffectAges[index]=0;
            allyEffectLabels[index].text=text; allyEffectLabels[index].color=color;
            allyEffectLabels[index].gameObject.SetActive(true);
        }
        public void ShowCounter(int target,int damage) => ShowHit(target,"반격",damage);
        void ShowHit(int target,string effect,int damage)
        {
            if(!impactLabel) return;
            impactTarget=target; impactAge=0;
            impactLabel.text=(string.IsNullOrEmpty(effect) ? "" : effect+"\n")+$"{damage} 피해";
            impactLabel.gameObject.SetActive(true);
        }
        void LateUpdate()
        {
            if(!controller || !canvas) return;
            var root=(RectTransform)canvas.transform;
            Vector2 Project(Vector3 position)
            {
                var viewport=controller.Stage.StageCamera.WorldToViewportPoint(position);
                return new Vector2((viewport.x-.5f)*root.rect.width,(viewport.y-.5f)*root.rect.height);
            }
            for(int i=0;i<painterHealthLabels.Length;i++) if(painterHealthLabels[i].gameObject.activeSelf) painterHealthLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterLabelPosition(i));
            for(int i=0;i<painterNameLabels.Length;i++) if(painterNameLabels[i].gameObject.activeSelf) painterNameLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterClickPosition(i))+Vector2.up*90;
            for(int i=0;i<allyEffectLabels.Length;i++)
            {
                if(!allyEffectLabels[i].gameObject.activeSelf) continue;
                if(!controller.Paused) allyEffectAges[i]+=Time.unscaledDeltaTime;
                allyEffectLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.PainterEffectPosition(i))+Vector2.up*(allyEffectAges[i]*20);
                allyEffectLabels[i].alpha=1-Mathf.InverseLerp(.85f,1.25f,allyEffectAges[i]);
                if(allyEffectAges[i]>=1.25f) allyEffectLabels[i].gameObject.SetActive(false);
            }
            for(int i=0;i<painterTargets.Length;i++)
            {
                var rect=(RectTransform)painterTargets[i].transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.sizeDelta=new Vector2(85,160);
                rect.anchoredPosition=Project(controller.Stage.PainterClickPosition(i));
            }
            for(int i=0;i<enemyCards.Length && i<controller.Model.Enemies.Count;i++)
            {
                statusLabels[i].rectTransform.anchoredPosition=Project(controller.Stage.EnemyStackPosition(i))+Vector2.up*113;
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
                rect.anchoredPosition=Project(boss ? controller.Stage.EnemyLabelPosition(i) : controller.Stage.EnemyFootPosition(i));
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
        void OnDestroy() { if(controller) controller.Changed-=Refresh; }
    }
}
