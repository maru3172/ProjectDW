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
        static IReadOnlyList<Pigment> selectedParty;
        public static IReadOnlyList<Pigment> SelectedParty => selectedParty;
        public static MapId SelectedMap { get; private set; }
        readonly Button[] mapButtons = new Button[3];
        TMP_Text mapTitle, mapDescription, bossName;

        [SerializeField] BattleStage stage;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Sprite panelSprite;
        public CombatModel Formation { get; } = new CombatModel();
        readonly Button[] cards = new Button[4];
        readonly TMP_Text[] cardLabels = new TMP_Text[4];
        static readonly string[] Names = { "루비", "노아", "미루", "소이" };
        static readonly string[] Colors = { "빨강", "노랑", "파랑", "흰색" };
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
            Formation.SetFormation(selectedParty);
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
            { focus = (focus + 3) % 4; UpdateCards(); }
            if ((key?.rightArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false))
            { focus = (focus + 1) % 4; UpdateCards(); }
            if ((key?.enterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)) Toggle((Pigment)focus);
            if ((key?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonWest.wasPressedThisFrame ?? false)) EnterBattle();
            if (key == null) return;
            if(key.qKey.wasPressedThisFrame) ChooseMap((MapId)(((int)SelectedMap+2)%3));
            if(key.eKey.wasPressedThisFrame) ChooseMap((MapId)(((int)SelectedMap+1)%3));
            if (key.digit1Key.wasPressedThisFrame) Toggle(Pigment.Red);
            if (key.digit2Key.wasPressedThisFrame) Toggle(Pigment.Yellow);
            if (key.digit3Key.wasPressedThisFrame) Toggle(Pigment.Blue);
            if (key.digit4Key.wasPressedThisFrame) Toggle(Pigment.White);
        }

        public void Toggle(Pigment pigment)
        {
            if (loading || !enter) return;
            if (!Formation.ToggleColor(pigment))
            {
                selection.text = "세 자리가 찼어요. 먼저 한 명을 빼세요.";
                return;
            }
            focus = (int)pigment;
            Refresh();
        }

        public void EnterBattle()
        {
            if (loading || !enter || Formation.Palette.Count != 3) return;
            string scene=Expeditions.Get(SelectedMap).Scene;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                selection.text = "전투 씬을 불러올 수 없어요.";
                return;
            }
            var previous = selectedParty;
            selectedParty = new List<Pigment>(Formation.Palette).AsReadOnly();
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
                "맵과 세 화가를 선택하세요.", 23, Palette.Moon);
            var maps=Panel("Map selection",.62f,.735f,.95f,.87f);
            for(int i=0;i<3;i++)
            {
                var map=(MapId)i; float x=.04f+i*.31f;
                mapButtons[i]=BattleHud.CreateButton(font,panelSprite,"Map "+i,maps,new Vector2(x,.15f),new Vector2(x+.29f,.85f),Expeditions.Get(map).Name,Palette.Moon,()=>ChooseMap(map),out var label);
                label.fontSize=24;
            }

            var party = Panel("Party selection", .05f,.065f,.59f,.365f);
            Label("Party title", party, .045f,.84f,.78f,.97f,"원정대 편성",26,Palette.Wine);
            selection = Label("Selected party",party,.045f,.72f,.955f,.84f,"",19,Palette.Ink);
            for (int i = 0; i < cards.Length; i++)
            {
                var color = (Pigment)i;
                float left = .045f + i * .23f;
                cards[i] = BattleHud.CreateButton(font, panelSprite, Names[i], party, new Vector2(left,.33f), new Vector2(left+.215f,.69f),
                    "", Palette.PigmentColor(color), () => Toggle(color), out cardLabels[i]);
                cardLabels[i].fontSize = 22;
            }
            recipes = Label("Available mixes",party,.045f,.21f,.955f,.33f,"",18,Palette.Wine);
            Label("Selection keys",party,.045f,.035f,.53f,.19f,"1–4 선택   ·   패드 방향키 / A",16,Palette.Ink);
            enter = BattleHud.CreateButton(font,panelSprite,"Enter battle",party,new Vector2(.55f,.045f),new Vector2(.955f,.19f),
                "전투 시작 · Space / X",Palette.Wine,EnterBattle,out var enterLabel);
            enterLabel.color = Palette.Paper;

            var enemy = Panel("Enemy dossier", .62f,.065f,.95f,.365f);
            Label("Expedition title",enemy,.07f,.81f,.93f,.97f,"세 장의 그림일기",27,Palette.Wine);
            mapDescription=Label("Map description",enemy,.07f,.64f,.93f,.81f,"",20,Palette.Ink);
            Label("Round one",enemy,.07f,.47f,.93f,.63f,"1라운드 · 잡몹 2마리",22,Palette.Ink);
            Label("Round two",enemy,.07f,.30f,.93f,.46f,"2라운드 · 잡몹 3마리",22,Palette.Ink);
            bossName=Label("Round boss",enemy,.07f,.09f,.93f,.29f,"",22,Palette.Wine);
        }

        void Refresh()
        {
            stage.SetParty(Formation.Palette);
            var location=Expeditions.Get(SelectedMap);
            mapTitle.text=location.Name+" 원정 준비"; mapDescription.text=location.Description;
            bossName.text="3라운드 · "+location.Boss;
            for(int i=0;i<3;i++) mapButtons[i].image.color=i==(int)SelectedMap ? Palette.Gold : Palette.Moon;
            UpdateCards();
            selection.text = $"{Formation.Palette.Count} / 3 선택";
            enter.interactable = Formation.Palette.Count == 3;
            var available = new List<string>();
            foreach (var mix in CombatModel.Recipes)
                if (Formation.CanUse(mix)) available.Add(mix.Name);
            recipes.text = available.Count == 0 ? "두 화가부터 색을 섞을 수 있어요." : $"가능한 조합 · {string.Join(" / ", available)}";
        }

        void UpdateCards()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                var color = (Pigment)i;
                bool chosen = Formation.HasColor(color);
                cards[i].image.color = chosen ? Palette.PigmentColor(color) : Color.Lerp(Palette.PigmentColor(color), Palette.Paper, .75f);
                cardLabels[i].text = $"{i+1}  {Names[i]}\n{Colors[i]} · {(chosen ? "선택됨" : "대기")}";
                cardLabels[i].fontStyle = i == focus ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }
}
