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
        static void ResetParty() { selectedParty = null; }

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
            if (!Application.CanStreamedLevelBeLoaded(BattleScene))
            {
                selection.text = "전투 씬을 불러올 수 없어요.";
                return;
            }
            var previous = selectedParty;
            selectedParty = new List<Pigment>(Formation.Palette).AsReadOnly();
            if (SceneManager.LoadSceneAsync(BattleScene) == null)
            {
                selectedParty = previous;
                selection.text = "전투 씬을 불러올 수 없어요.";
                return;
            }
            loading = true;
            enter.interactable = false;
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

            Label("Title", root.transform, .048f, .865f, .62f, .973f, "안개숲 원정 준비", 52, Palette.Paper);
            Label("Formation instructions", root.transform, .05f, .815f, .7f, .865f,
                "적의 행동을 살피고 세 화가를 골라 숲으로 들어가세요.", 23, Palette.Moon);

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
            Label("Enemy title",enemy,.07f,.81f,.93f,.97f,"잉크짐승",27,Palette.Wine);
            Label("Enemy health",enemy,.07f,.67f,.93f,.81f,$"체력 {CombatModel.MaxEnemyHealth} / {CombatModel.MaxEnemyHealth}  ·  경계 중",20,Palette.Ink);
            for (int i = 0; i < CombatModel.EnemyIntents.Count; i++)
            {
                var intent = CombatModel.EnemyIntents[i];
                string effect = intent.Guard ? "받는 피해 감소" : $"{intent.Damage} 피해";
                float bottom = .53f - i * .143f;
                Label($"Enemy action {i}",enemy,.07f,bottom,.93f,bottom+.14f,$"{intent.Name}  ·  {effect}",20,Palette.Ink);
            }
        }

        void Refresh()
        {
            stage.SetParty(Formation.Palette);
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
