// File: Assets/ProjectDW/Scripts/UI/FormationScreen.cs
// Target: Unity 6000.7.0f1 / Windows x64 / uGUI 2.7.0 and Input System 6.7.0.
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
        // ResetParty owns the Play Mode reset; scene changes preserve the chosen formation.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static IReadOnlyList<int> selectedParty;
        public static IReadOnlyList<int> SelectedParty => selectedParty;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static MapId SelectedMap { get; private set; }
        readonly Button[] mapButtons = new Button[3];
        TMP_Text mapTitle, mapDescription, bossName;

        [SerializeField] BattleStage stage;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Sprite panelSprite;
        public CombatModel Formation { get; } = new CombatModel();
        readonly Button[] cards = new Button[PainterRoster.All.Count];
        readonly TMP_Text[] cardLabels = new TMP_Text[PainterRoster.All.Count];
        readonly Button[] partySlots = new Button[PainterRoster.PartySize];
        readonly TMP_Text[] partyLabels = new TMP_Text[PainterRoster.PartySize];
        readonly Button[] worldSlots = new Button[PainterRoster.PartySize];
        GameObject replacementWindow, replacementBackdrop;
        RectTransform hudRoot;
        int selectedSlot;
        public bool ReplacementOpen => replacementWindow && replacementWindow.activeSelf;
        public int SelectedSlot => selectedSlot;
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
            CombatController.PrewarmAudio();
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
            if ((key?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false)) CloseReplacement();
            if (!ReplacementOpen)
            {
                int direction=((key?.rightArrowKey.wasPressedThisFrame ?? false)||(pad?.dpad.right.wasPressedThisFrame ?? false)) ? 1 :
                    ((key?.leftArrowKey.wasPressedThisFrame ?? false)||(pad?.dpad.left.wasPressedThisFrame ?? false)) ? -1 : 0;
                if(direction!=0) { selectedSlot=(selectedSlot+direction+4)%4; Refresh(); }
                if((key?.enterKey.wasPressedThisFrame ?? false)||(pad?.buttonSouth.wasPressedThisFrame ?? false)) OpenReplacement(selectedSlot);
                if((key?.spaceKey.wasPressedThisFrame ?? false)||(pad?.buttonWest.wasPressedThisFrame ?? false)) EnterBattle();
                if(key?.qKey.wasPressedThisFrame ?? false) ChooseMap((MapId)(((int)SelectedMap+2)%3));
                if(key?.eKey.wasPressedThisFrame ?? false) ChooseMap((MapId)(((int)SelectedMap+1)%3));
                if(key?.digit1Key.wasPressedThisFrame ?? false) OpenReplacement(0);
                if(key?.digit2Key.wasPressedThisFrame ?? false) OpenReplacement(1);
                if(key?.digit3Key.wasPressedThisFrame ?? false) OpenReplacement(2);
                if(key?.digit4Key.wasPressedThisFrame ?? false) OpenReplacement(3);
                return;
            }
            if ((key?.leftArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.left.wasPressedThisFrame ?? false))
            { focus = (focus + cards.Length-1) % cards.Length; UpdateCards(); }
            if ((key?.rightArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false))
            { focus = (focus + 1) % cards.Length; UpdateCards(); }
            if ((key?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false))
            { focus=(focus+cards.Length-4)%cards.Length; UpdateCards(); }
            if ((key?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false))
            { focus=(focus+4)%cards.Length; UpdateCards(); }
            if ((key?.enterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)) Toggle(focus);
        }

        public void OpenReplacement(int slot)
        {
            if(loading || slot<0 || slot>=Formation.Party.Count || !replacementWindow) return;
            selectedSlot=slot; focus=Formation.Party[slot];
            replacementBackdrop.SetActive(true); replacementWindow.SetActive(true); Refresh();
        }
        public void CloseReplacement()
        {
            if(replacementWindow) replacementWindow.SetActive(false);
            if(replacementBackdrop) replacementBackdrop.SetActive(false);
        }

        public void Toggle(int id)
        {
            if (loading || !enter || !ReplacementOpen || !PainterRoster.Valid(id)) return;
            var party=new List<int>(Formation.Party);
            int previous=party.IndexOf(id), old=party[selectedSlot];
            party[selectedSlot]=id;
            if(previous>=0 && previous!=selectedSlot) party[previous]=old;
            if(!Formation.SetParty(party)) return;
            focus = id;
            CloseReplacement();
            Refresh();
        }

        public void EnterBattle()
        {
            if (loading || ReplacementOpen || !enter || Formation.Party.Count != PainterRoster.PartySize) return;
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
            hudRoot=root.GetComponent<RectTransform>();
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
                "아군 배치와 적 정보를 확인하세요 · 아군을 선택하면 교체 창이 열립니다.", 23, Palette.Moon);
            var maps=Panel("Map selection",.62f,.735f,.95f,.87f);
            for(int i=0;i<3;i++)
            {
                var map=(MapId)i; float x=.04f+i*.31f;
                mapButtons[i]=BattleHud.CreateButton(font,panelSprite,"Map "+i,maps,new Vector2(x,.15f),new Vector2(x+.29f,.85f),Expeditions.Get(map).Name,Palette.Moon,()=>ChooseMap(map),out var label);
                label.fontSize=24;
            }

            var overview=Panel("Party overview",.04f,.035f,.71f,.29f);
            Label("Party overview title",overview,.035f,.79f,.96f,.97f,"현재 아군 배치 · 선택해서 교체",24,Palette.Wine);
            for(int i=0;i<4;i++)
            {
                int slot=i; float left=.03f+i*.24f;
                partySlots[i]=BattleHud.CreateButton(font,panelSprite,"Formation slot "+i,overview,new Vector2(left,.28f),new Vector2(left+.225f,.76f),"",Palette.Moon,()=>OpenReplacement(slot),out partyLabels[i]);
                partyLabels[i].fontSize=19;
                worldSlots[i]=BattleHud.CreateButton(font,panelSprite,"Select formation painter "+i,root.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),"",Color.clear,()=>OpenReplacement(slot),out _);
                worldSlots[i].GetComponent<RectTransform>().sizeDelta=new Vector2(125,180);
            }
            enter=BattleHud.CreateButton(font,panelSprite,"Enter battle",overview,new Vector2(.59f,.035f),new Vector2(.97f,.23f),"출발 · Space / X",Palette.Wine,EnterBattle,out var enterLabel);
            enterLabel.color=Palette.Paper;
            Label("Overview keys",overview,.03f,.035f,.57f,.23f,"1–4 / 아군 클릭: 교체 · Q / E: 지역",17,Palette.Ink);

            replacementBackdrop=BattleHud.CreateButton(font,panelSprite,"Close replacement backdrop",root.transform,Vector2.zero,Vector2.one,"",Palette.Alpha(Palette.Ink,.65f),CloseReplacement,out _).gameObject;
            var party = Panel("Character replacement window", .08f,.14f,.92f,.86f);
            replacementWindow=party.gameObject;
            Label("Party title", party, .035f,.88f,.66f,.98f,"이 자리에 배치할 화가 선택",26,Palette.Wine);
            selection = Label("Selected party",party,.035f,.79f,.97f,.88f,"",19,Palette.Ink);
            for (int i = 0; i < cards.Length; i++)
            {
                int id=i; var hero=PainterRoster.Get(id);
                float left=.025f+(i%4)*.165f, top=.76f-((i%12)/4)*.21f;
                cards[i]=BattleHud.CreateButton(font,panelSprite,hero.Name,party,new Vector2(left,top-.19f),new Vector2(left+.155f,top),
                    "",Palette.PigmentColor(hero.Color),()=>Toggle(id),out cardLabels[i]);
                cardLabels[i].fontSize=17;
            }
            BattleHud.CreateButton(font,panelSprite,"Previous roster page",party,new Vector2(.69f,.88f),new Vector2(.78f,.98f),"이전",Palette.Moon,()=>RosterPage(-1),out var previousLabel); previousLabel.fontSize=17;
            BattleHud.CreateButton(font,panelSprite,"Next roster page",party,new Vector2(.79f,.88f),new Vector2(.88f,.98f),"다음",Palette.Moon,()=>RosterPage(1),out var nextLabel); nextLabel.fontSize=17;
            recipes=Label("Available mixes",party,.035f,.09f,.66f,.15f,"",16,Palette.Wine);
            Label("Selection keys",party,.035f,.025f,.66f,.09f,"방향키 / A: 교체 · Esc / B: 닫기 · 편성된 화가 선택 시 자리 교환",16,Palette.Ink);
            characterDetail=Label("Painter detail",party,.71f,.13f,.97f,.76f,"",20,Palette.Ink);
            BattleHud.CreateButton(font,panelSprite,"Close replacement",party,new Vector2(.91f,.88f),new Vector2(.98f,.98f),"닫기",Palette.Moon,CloseReplacement,out var closeLabel); closeLabel.fontSize=18;

            var enemy=Panel("Enemy dossier",.73f,.035f,.97f,.29f);
            Label("Expedition title",enemy,.065f,.78f,.94f,.98f,"상대 정보",24,Palette.Wine);
            mapDescription=Label("Map description",enemy,.065f,.29f,.94f,.76f,"",18,Palette.Ink);
            bossName=Label("Round boss",enemy,.065f,.05f,.94f,.28f,"",17,Palette.Wine);
            replacementBackdrop.transform.SetAsLastSibling(); replacementWindow.transform.SetAsLastSibling();
            CloseReplacement();
        }

        void LateUpdate()
        {
            if(!hudRoot || !stage || !Camera.main) return;
            for(int i=0;i<worldSlots.Length;i++) if(worldSlots[i])
            {
                var screen=Camera.main.WorldToScreenPoint(stage.PainterClickPosition(i));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot,screen,null,out var local);
                ((RectTransform)worldSlots[i].transform).anchoredPosition=local;
                worldSlots[i].interactable=!ReplacementOpen && !loading;
            }
        }

        void Refresh()
        {
            stage.SetParty(Formation.Palette,Formation.Party);
            var location=Expeditions.Get(SelectedMap);
            mapTitle.text=location.Name+" 원정 준비"; mapDescription.text=location.Description+"\n"+location.Strategy+"\n1라운드: "+EnemyRoster.Lineup(location.Id,2)+"\n2라운드: "+EnemyRoster.Lineup(location.Id,3);
            bossName.text="3라운드 · "+location.Boss;
            for(int i=0;i<3;i++) mapButtons[i].image.color=i==(int)SelectedMap ? Palette.Gold : Palette.Moon;
            UpdateCards();
            var names=new List<string>(); foreach(int id in Formation.Party) names.Add(PainterRoster.Get(id).Name);
            selection.text=ReplacementOpen ? $"교체할 자리 {selectedSlot+1} · 현재 {PainterRoster.Get(Formation.Party[selectedSlot]).Name} · 아래에서 교체할 화가를 선택하세요" : $"{Formation.Party.Count} / 4 · {string.Join(" · ",names)}";
            for(int i=0;i<Formation.Party.Count;i++)
            {
                var hero=PainterRoster.Get(Formation.Party[i]);
                partyLabels[i].text=$"{i+1} · {hero.Name}\n{Expeditions.ColorName(hero.Color)} · {hero.Role}";
                partySlots[i].image.color=Color.Lerp(Palette.PigmentColor(hero.Color),Palette.Paper,.7f);
            }
            enter.interactable = Formation.Party.Count == PainterRoster.PartySize;
            var available = new List<string>();
            foreach (var mix in CombatModel.Recipes)
                if (Formation.CanUse(mix)) available.Add(mix.Name);
            recipes.text = available.Count == 0 ? "두 화가부터 색을 섞을 수 있어요." : $"가능한 조합 · {string.Join(" / ", available)}";
        }

        public void RosterPage(int direction)
        { if(!ReplacementOpen) return; int pages=(cards.Length+11)/12; focus=((focus/12+direction+pages)%pages)*12; UpdateCards(); }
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
