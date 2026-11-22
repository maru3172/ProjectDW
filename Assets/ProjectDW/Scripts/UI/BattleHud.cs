// File: Assets/ProjectDW/Scripts/UI/BattleHud.cs
// Target: Unity 6000.6.10f1 / Windows x64 / uGUI 2.6.0 + TMP bundled in uGUI.
using ProjectDW.Combat;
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
        Canvas canvas;
        TMP_Text phase, hint, intent, enemyHp, playerHp, mixName, mixEffect, message, judgment, soundLabel, pauseLabel;
        UnityEngine.UI.Image playerFill, enemyFill, mixDot;
        RectTransform paintBadge;
        TMP_Text paintLabel;
        UnityEngine.UI.Button action, timingInput;
        TMP_Text timingInputLabel;
        RectTransform mixPanel;
        readonly UnityEngine.UI.Button[] colorButtons=new UnityEngine.UI.Button[4];
        readonly TMP_Text[] colorLabels=new TMP_Text[4];
        readonly UnityEngine.UI.Button[] recipeButtons=new UnityEngine.UI.Button[6];
        RectTransform endPanel, pausePanel;
        TMP_Text endTitle,endDescription;
        float shownPlayer=1,shownEnemy=1;
        static readonly string[] Colors={"빨강","노랑","파랑","흰색"};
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
            label.raycastTarget=false; label.textWrappingMode=TextWrappingModes.Normal; label.overflowMode=TextOverflowModes.Ellipsis;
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
            var canvasGo=new GameObject("Battle HUD",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(transform,false); canvas=canvasGo.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900); scaler.matchWidthOrHeight=.5f;
            var root=canvasGo.transform;
            Label("Chapter",root,new Vector2(.035f,.945f),new Vector2(.6f,.98f),"PASTEL    /    첫 번째 그림일기",18,Palette.Paper);
            Label("Title",root,new Vector2(.035f,.865f),new Vector2(.60f,.945f),"안개숲 그림일기",47,Palette.Paper);
            phase=Label("Phase",root,new Vector2(.035f,.825f),new Vector2(.55f,.865f),"",19,Palette.Moon);
            Button("Sound",root,new Vector2(.77f,.93f),new Vector2(.88f,.975f),"",Palette.Paper,()=>controller.ToggleSound(),out soundLabel);
            Button("Pause",root,new Vector2(.895f,.93f),new Vector2(.965f,.975f),"P  쉼",Palette.Paper,()=>controller.SetPaused(true),out _);
            playerHp=Label("Party health",root,new Vector2(.04f,.70f),new Vector2(.25f,.75f),"",23,Palette.Paper);
            var pb=Panel("Party HP rail",root,new Vector2(.04f,.688f),new Vector2(.245f,.695f),Palette.Forest);
            playerFill=Panel("Party HP",pb.transform,Vector2.zero,Vector2.one,Palette.Gold);
            enemyHp=Label("Enemy health",root,new Vector2(.755f,.70f),new Vector2(.96f,.75f),"",23,Palette.Paper,TextAlignmentOptions.MidlineRight);
            var eb=Panel("Enemy HP rail",root,new Vector2(.755f,.688f),new Vector2(.96f,.695f),Palette.Forest);
            enemyFill=Panel("Enemy HP",eb.transform,Vector2.zero,Vector2.one,Palette.PigmentColor(Pigment.Red));
            paintBadge = Panel("Enemy paint badge", root, new Vector2(.79f,.627f), new Vector2(.96f,.676f), Palette.Paper).rectTransform;
            paintLabel = Label("Enemy paint name", paintBadge, Vector2.zero, Vector2.one, "", 19, Palette.Ink, TextAlignmentOptions.Center);
            var intentPanel=Panel("Enemy intent",root,new Vector2(.34f,.745f),new Vector2(.66f,.84f),Palette.Alpha(Palette.Ink,.91f));
            intent=Label("Intent",intentPanel.transform,new Vector2(.055f,.08f),new Vector2(.945f,.92f),"",20,Palette.Moon,TextAlignmentOptions.Center);
            var paper=Panel("Mix selection",root,new Vector2(.036f,.47f),new Vector2(.248f,.675f),Palette.Paper);
            mixPanel = paper.rectTransform;
            Label("Palette heading",paper.transform,new Vector2(.045f,.83f),new Vector2(.66f,.98f),"색 조합",20,Palette.Wine);
            hint=Label("Palette hint",paper.transform,new Vector2(.66f,.83f),new Vector2(.955f,.98f),"",15,Palette.Muted,TextAlignmentOptions.MidlineRight);
            for(int i=0;i<4;i++)
            {
                int index=i; float x=.045f+i*.23f;
                colorButtons[i]=Button("Pigment "+i,paper.transform,new Vector2(x,.62f),new Vector2(x+.21f,.82f),"",
                    Palette.PigmentColor((Pigment)i),()=>controller.ChooseColor((Pigment)index),out colorLabels[i]); colorLabels[i].fontSize=20;
            }
            mixDot=Panel("Mixed pigment",paper.transform,new Vector2(.045f,.46f),new Vector2(.09f,.55f),Palette.Gold);
            mixName=Label("Mix name",paper.transform,new Vector2(.115f,.45f),new Vector2(.955f,.61f),"",18,Palette.Ink);
            mixEffect=Label("Mix effect",paper.transform,new Vector2(.045f,.32f),new Vector2(.955f,.46f),"",15,Palette.Wine);
            for(int i=0;i<6;i++)
            {
                int index=i;
                var recipe=CombatModel.Recipes[i];
                recipeButtons[i]=Button("Recipe "+i,paper.transform,Vector2.zero,Vector2.one,recipe.Name,
                    Palette.Alpha(Palette.MixColor(recipe),.55f),()=>controller.ChooseRecipe(index),out var recipeLabel); recipeLabel.fontSize=17;
            }
            action=Button("Confirm mix",paper.transform,new Vector2(.045f,.035f),new Vector2(.955f,.17f),"공격 준비 · Space / X",Palette.Wine,()=>controller.Proceed(),out var actionLabel);
            actionLabel.color=Palette.Paper; actionLabel.fontSize=16;
            timingInput = Button("Timing input", root, new Vector2(.382f,.645f), new Vector2(.618f,.70f), "", Palette.Paper,
                controller.Proceed, out timingInputLabel);
            timingInputLabel.fontSize = 19;
            message=Label("Battle journal",root,new Vector2(.31f,.595f),new Vector2(.69f,.643f),"",24,Palette.Paper,TextAlignmentOptions.Center);
            judgment=Label("Timing grade",root,new Vector2(.31f,.558f),new Vector2(.69f,.595f),"",18,Palette.Moon,TextAlignmentOptions.Center);
            endPanel=Panel("End screen",root,new Vector2(.28f,.43f),new Vector2(.72f,.70f),Palette.Paper).rectTransform;
            endTitle=Label("End title",endPanel,new Vector2(.05f,.58f),new Vector2(.95f,.92f),"",38,Palette.Wine,TextAlignmentOptions.Center);
            endDescription=Label("End description",endPanel,new Vector2(.05f,.35f),new Vector2(.95f,.58f),"",20,Palette.Ink,TextAlignmentOptions.Center);
            Button("Retry",endPanel,new Vector2(.07f,.08f),new Vector2(.48f,.30f),"같은 팔레트로 재도전",Palette.Gold,()=>controller.Restart(false),out var retry); retry.fontSize=19;
            Button("Edit palette",endPanel,new Vector2(.52f,.08f),new Vector2(.93f,.30f),"팔레트 다시 편성",Palette.Hex("#E3D8C6"),()=>controller.Restart(true),out var edit); edit.fontSize=19;
            pausePanel=Panel("Pause veil",root,Vector2.zero,Vector2.one,Palette.Alpha(Palette.Ink,.90f)).rectTransform;
            pausePanel.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
            Label("Pause title",pausePanel,new Vector2(.25f,.57f),new Vector2(.75f,.69f),"잠시 붓을 내려놓고",43,Palette.Paper,TextAlignmentOptions.Center);
            Button("Resume",pausePanel,new Vector2(.36f,.42f),new Vector2(.64f,.50f),"이어서 그리기",Palette.Paper,()=>controller.SetPaused(false),out _);
            Button("Pause sound",pausePanel,new Vector2(.36f,.30f),new Vector2(.64f,.38f),"",Palette.Moon,()=>controller.ToggleSound(),out pauseLabel);
        }
        void Refresh()
        {
            if(!controller || !canvas) return;
            var m=controller.Model; bool choosing=m.Phase==BattlePhase.Choose;
            phase.text = m.Finished ? "오늘의 그림일기" :
                $"{m.Turn + 1:00} 턴   ·   {(m.Phase == BattlePhase.Enemy ? "잉크짐승의 턴" : "내 턴")}";
            playerHp.text=$"화가들의 체력   {m.PlayerHealth} / {CombatModel.MaxPlayerHealth}";
            enemyHp.text=$"잉크짐승   {m.EnemyHealth} / {CombatModel.MaxEnemyHealth}";
            string exposed = choosing && m.Exposed ? "\n이번 공격 피해 +5" : "";
            intent.text = m.Finished ? "전투 종료" :
                m.Phase == BattlePhase.Enemy ? $"잉크짐승의 행동 · {m.Intent.Name}" :
                $"다음 행동 · {m.Intent.Name}\n{m.Intent.Description}{exposed}";
            var paint = controller.AppliedPaint;
            paintBadge.gameObject.SetActive(paint != null);
            if (paint != null)
            {
                paintBadge.GetComponent<UnityEngine.UI.Image>().color = Palette.MixColor(paint);
                paintLabel.text = $"묻은 물감 · {paint.Name}";
            }
            mixPanel.gameObject.SetActive(choosing);
            hint.text=$"{m.Selected.Count} / 2 색";
            for(int i=0;i<4;i++)
            {
                bool selected=Contains(m.Selected,(Pigment)i);
                colorLabels[i].text=$"{(selected?"• ":"")}{Colors[i]}";
                colorButtons[i].interactable=!controller.Paused && choosing && m.HasColor((Pigment)i);
                colorButtons[i].GetComponent<UnityEngine.UI.Image>().color=selected?Palette.PigmentColor((Pigment)i):Color.Lerp(Palette.PigmentColor((Pigment)i),Palette.Paper,.55f);
                colorLabels[i].fontStyle=selected||i==controller.FocusedColor?FontStyles.Bold:FontStyles.Normal;
            }
            var recipe=m.SelectedRecipe;
            mixName.text=recipe!=null?$"{recipe.Name} · {recipe.Move}":"색 + 색 → 새로운 붓질";
            mixEffect.text=recipe?.Description??"가져간 색으로 사용할 수 있는 조합";
            mixDot.color=recipe!=null?Palette.MixColor(recipe):Palette.Gold;
            int visibleRecipe = 0;
            for (int i = 0; i < recipeButtons.Length; i++)
            {
                bool available = m.CanUse(CombatModel.Recipes[i]);
                recipeButtons[i].gameObject.SetActive(available);
                if (!available) continue;
                float left = .045f + visibleRecipe++ * .31f;
                var rect = (RectTransform)recipeButtons[i].transform;
                rect.anchorMin = new Vector2(left,.185f);
                rect.anchorMax = new Vector2(left+.29f,.31f);
                recipeButtons[i].interactable = !controller.Paused && choosing;
            }
            action.interactable = !controller.Paused && choosing && recipe != null;
            bool attack = controller.AwaitingAttackInput;
            bool defend = controller.AwaitingDefenseInput;
            timingInput.gameObject.SetActive(attack || defend);
            timingInput.interactable = !controller.Paused;
            timingInputLabel.text = attack ? "붓을 휘두를 때 · Space / A" : "닿기 직전 패링 · Space / A";
            message.text=controller.LastMessage; judgment.text=controller.LastJudgment;
            endPanel.gameObject.SetActive(m.Finished); endTitle.text=m.Phase==BattlePhase.Won?"그림일기에 남은 숲":"오늘은 여기까지";
            endDescription.text=controller.LastMessage; pausePanel.gameObject.SetActive(controller.Paused);
            soundLabel.text=controller.SoundEnabled?"소리 켜짐":"소리 꺼짐"; soundLabel.fontSize=18;
            pauseLabel.text=controller.SoundEnabled?"소리 끄기":"소리 켜기";
        }
        static bool Contains(System.Collections.Generic.IReadOnlyList<Pigment> list,Pigment color)
        { foreach(var value in list) if(value==color) return true; return false; }
        void Update()
        {
            if(!controller || !canvas) return;
            var m=controller.Model; float delta=Time.unscaledDeltaTime*6;
            shownPlayer=Mathf.MoveTowards(shownPlayer,m.PlayerHealth/(float)CombatModel.MaxPlayerHealth,delta);
            shownEnemy=Mathf.MoveTowards(shownEnemy,m.EnemyHealth/(float)CombatModel.MaxEnemyHealth,delta);
            playerFill.rectTransform.anchorMax=new Vector2(shownPlayer,1); enemyFill.rectTransform.anchorMax=new Vector2(shownEnemy,1);
        }
        void OnDestroy() { if(controller) controller.Changed-=Refresh; }
    }
}
