// File: Assets/ProjectDW/Scripts/UI/FormationScreen.cs
// Target: Unity 6000.6.10f1 / Windows x64 / uGUI 2.6.0 and Input System 1.20.1.
using System.Collections.Generic;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectDW.UI
{
    [DisallowMultipleComponent]
    public sealed class FormationScreen : MonoBehaviour
    {
        public const string FormationScene = "PastelFormation";
        public const string BattleScene = "PastelPrototype";
        static IReadOnlyList<int> selectedParty;
        public static IReadOnlyList<int> SelectedParty => selectedParty;
        public static MapId SelectedMap { get; private set; }
        readonly Button[] mapButtons = new Button[3];
        TMP_Text mapTitle, mapDescription, bossName;

        [SerializeField] BattleStage stage;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Sprite panelSprite;
        public CombatModel Formation { get; } = new CombatModel();
        readonly Button[] cards = new Button[PainterRoster.All.Count];
        readonly TMP_Text[] cardLabels = new TMP_Text[PainterRoster.All.Count];
        TMP_Text characterDetail;
        TMP_Text selection, recipes;
        Button enter;
        int focus;
        bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetParty() { selectedParty = null; SelectedMap=MapId.MistForest; }

        public static bool OpenFormation()
        {
            if (!Application.CanStreamedLevelBeLoaded(FormationScene)) return false;
            return SceneManager.LoadSceneAsync(FormationScene) != null;
        }

        public void Configure(BattleStage battleStage, TMP_FontAsset fontAsset, Sprite sprite)
        { stage = battleStage; font = fontAsset; panelSprite = sprite; }

        void Start()
        {
            if (!stage || !font || !panelSprite)
            {
                Debug.LogError("[ProjectDW] Formation scene references are missing.", this);
                enabled = false;
                return;
            }
            Formation.SetParty(selectedParty);
            Build();
            PreviewMap();
            Refresh();
        }

        void Update()
        {
            if (loading) return;
            var key = Keyboard.current;
            var pad = Gamepad.current;
            if ((key?.leftArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.left.wasPressedThisFrame ?? false))
            { focus = (focus + cards.Length-1) % cards.Length; UpdateCards(); }
            if ((key?.rightArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false))
            { focus = (focus + 1) % cards.Length; UpdateCards(); }
            if ((key?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false))
            { focus=(focus+cards.Length-4)%cards.Length; UpdateCards(); }
            if ((key?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false))
            { focus=(focus+4)%cards.Length; UpdateCards(); }
            if ((key?.enterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)) Toggle(focus);
            if ((key?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonWest.wasPressedThisFrame ?? false)) EnterBattle();
            if (key == null) return;
            if(key.qKey.wasPressedThisFrame) ChooseMap((MapId)(((int)SelectedMap+2)%3));
            if(key.eKey.wasPressedThisFrame) ChooseMap((MapId)(((int)SelectedMap+1)%3));
            if (key.digit1Key.wasPressedThisFrame) Toggle(0);
            if (key.digit2Key.wasPressedThisFrame) Toggle(3);
            if (key.digit3Key.wasPressedThisFrame) Toggle(6);
            if (key.digit4Key.wasPressedThisFrame) Toggle(9);
        }

        public void Toggle(int id)
        {
            if (loading || !enter) return;
            if (!Formation.TogglePainter(id))
            {
                selection.text = "네 자리가 찼어요. 먼저 선택된 화가 한 명을 빼세요.";
                return;
            }
            focus = id;
            Refresh();
        }

        public void EnterBattle()
        {
            if (loading || !enter || Formation.Party.Count != PainterRoster.PartySize) return;
            string scene=Expeditions.Get(SelectedMap).Scene;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                selection.text = "전투 씬을 불러올 수 없어요.";
                return;
            }
            var previous = selectedParty;
            selectedParty = new List<int>(Formation.Party).AsReadOnly();
            if (SceneManager.LoadSceneAsync(scene) == null)
            {
                selectedParty = previous;
                selection.text = "전투 씬을 불러올 수 없어요.";
                return;
            }
            loading = true;
            enter.interactable = false;
        }
        public void ChooseMap(MapId map)
        {
            if(loading || map < MapId.MistForest || map > MapId.Village) return;
            SelectedMap=map; PreviewMap(); Refresh();
        }
        void PreviewMap()
        {
            stage.SetMap(SelectedMap);
            var preview=new CombatModel(); preview.SetMap(SelectedMap); preview.StartBattle(); stage.SetEncounter(preview);
        }

        void Build()
        {
            var root = new GameObject("Formation HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;

            TMP_Text Label(string name, Transform parent, float x, float y, float right, float top, string text, int size, Color color)
                => BattleHud.CreateLabel(font, name, parent, new Vector2(x,y), new Vector2(right,top), text, size, color);
            Transform Panel(string name, float x, float y, float right, float top)
                => BattleHud.CreatePanel(panelSprite, name, root.transform, new Vector2(x,y), new Vector2(right,top), Palette.Paper).transform;

            mapTitle=Label("Title", root.transform, .048f, .865f, .62f, .973f, "원정 준비", 52, Palette.Paper);
            Label("Formation instructions", root.transform, .05f, .815f, .7f, .865f,
                "7색 · 18명의 화가 중 4명 선택 · 같은 색도 함께 편성할 수 있어요.", 23, Palette.Moon);
            var maps=Panel("Map selection",.62f,.735f,.95f,.87f);
            for(int i=0;i<3;i++)
            {
                var map=(MapId)i; float x=.04f+i*.31f;
                mapButtons[i]=BattleHud.CreateButton(font,panelSprite,"Map "+i,maps,new Vector2(x,.15f),new Vector2(x+.29f,.85f),Expeditions.Get(map).Name,Palette.Moon,()=>ChooseMap(map),out var label);
                label.fontSize=24;
            }

            var party = Panel("Party selection", .04f,.035f,.72f,.425f);
            Label("Party title", party, .035f,.88f,.78f,.98f,"원정대 편성",26,Palette.Wine);
            selection = Label("Selected party",party,.035f,.79f,.97f,.88f,"",19,Palette.Ink);
            for (int i = 0; i < cards.Length; i++)
            {
                int id=i; var hero=PainterRoster.Get(id);
                float left=.035f+(i%4)*.237f, top=.77f-((i%12)/4)*.19f;
                cards[i]=BattleHud.CreateButton(font,panelSprite,hero.Name,party,new Vector2(left,top-.175f),new Vector2(left+.225f,top),
                    "",Palette.PigmentColor(hero.Color),()=>Toggle(id),out cardLabels[i]);
                cardLabels[i].fontSize=18;
            }
            BattleHud.CreateButton(font,panelSprite,"Previous roster page",party,new Vector2(.76f,.88f),new Vector2(.86f,.98f),"이전",Palette.Moon,()=>RosterPage(-1),out var previousLabel); previousLabel.fontSize=17;
            BattleHud.CreateButton(font,panelSprite,"Next roster page",party,new Vector2(.87f,.88f),new Vector2(.97f,.98f),"다음",Palette.Moon,()=>RosterPage(1),out var nextLabel); nextLabel.fontSize=17;
            recipes=Label("Available mixes",party,.035f,.15f,.97f,.215f,"",16,Palette.Wine);
            Label("Selection keys",party,.035f,.025f,.56f,.14f,"방향키 / A 선택 · Q / E 맵 변경",16,Palette.Ink);
            enter=BattleHud.CreateButton(font,panelSprite,"Enter battle",party,new Vector2(.58f,.035f),new Vector2(.97f,.145f),
                "4인 출발 · Space / X",Palette.Wine,EnterBattle,out var enterLabel);
            enterLabel.color=Palette.Paper;

            var enemy=Panel("Enemy dossier",.74f,.035f,.97f,.425f);
            Label("Expedition title",enemy,.065f,.87f,.94f,.98f,"화가의 색과 재능",24,Palette.Wine);
            characterDetail=Label("Painter detail",enemy,.065f,.36f,.94f,.86f,"",19,Palette.Ink);
            mapDescription=Label("Map description",enemy,.065f,.21f,.94f,.35f,"",17,Palette.Ink);
            bossName=Label("Round boss",enemy,.065f,.05f,.94f,.20f,"",17,Palette.Wine);
        }

        void Refresh()
        {
            stage.SetParty(Formation.Palette,Formation.Party);
            var location=Expeditions.Get(SelectedMap);
            mapTitle.text=location.Name+" 원정 준비"; mapDescription.text=location.Description;
            bossName.text="3라운드 · "+location.Boss;
            for(int i=0;i<3;i++) mapButtons[i].image.color=i==(int)SelectedMap ? Palette.Gold : Palette.Moon;
            UpdateCards();
            var names=new List<string>(); foreach(int id in Formation.Party) names.Add(PainterRoster.Get(id).Name);
            selection.text=$"{Formation.Party.Count} / 4 · {string.Join(" · ",names)}";
            enter.interactable = Formation.Party.Count == PainterRoster.PartySize;
            var available = new List<string>();
            foreach (var mix in CombatModel.Recipes)
                if (Formation.CanUse(mix)) available.Add(mix.Name);
            recipes.text = available.Count == 0 ? "두 화가부터 색을 섞을 수 있어요." : $"가능한 조합 · {string.Join(" / ", available)}";
        }

        public void RosterPage(int direction)
        { int pages=(cards.Length+11)/12; focus=((focus/12+direction+pages)%pages)*12; UpdateCards(); }
        void UpdateCards()
        {
            var detail=PainterRoster.Get(focus);
            characterDetail.text=$"{detail.Name} · {Expeditions.ColorName(detail.Color)} / {detail.Role}\n패시브 · {detail.PassiveName}\n{detail.PassiveDescription}\n스킬 · {detail.SkillName}\n{detail.SkillDescription}";
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i/12==focus/12);
                var hero=PainterRoster.Get(i); var color=hero.Color;
                bool chosen=Formation.HasPainter(i);
                cards[i].image.color=chosen ? Palette.PigmentColor(color) : Color.Lerp(Palette.PigmentColor(color),Palette.Paper,.75f);
                cardLabels[i].text=$"{(chosen ? "● " : "")}{hero.Name} · {Expeditions.ColorName(color)}\n{hero.Role} · {hero.PassiveName}";
                cardLabels[i].fontStyle=i==focus ? FontStyles.Bold : FontStyles.Normal;
                var outline=cards[i].GetComponent<UnityEngine.UI.Outline>();
                if(!outline) outline=cards[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor=Palette.Wine; outline.effectDistance=new Vector2(2,-2); outline.enabled=i==focus;

            }
        }
    }
}
