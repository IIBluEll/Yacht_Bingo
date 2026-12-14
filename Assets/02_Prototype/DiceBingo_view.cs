using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiceBingo.Prototype
{
    internal sealed class ViewOptionsState
    {
        public ROLL_MODE RollMode = ROLL_MODE.MANUAL;
        public bool UseSensor = true;
        public float AnimSpeed = 1.0f;
        public bool CrtEnabled = true;
        public bool ScreenShakeEnabled = true;
        public bool SfxEnabled = true;
    }

    internal sealed class EditModalState
    {
        public EDIT_MODE Mode = EDIT_MODE.REPLACE;
        public int TargetA = 0;
        public int TargetB = 5;
        public int CandidateIndex = 0;
    }

    internal sealed class InfoModalState
    {
        public int SubTab = 0;       // 0: Relics, 1: Hands, 2: Settings
        public int CategoryFilter = -1; // -1: All, 0..5: RELIC_CATEGORY
        public int Page = 0;
    }

    internal sealed class DiceBingo_view
    {
        private const float WIDTH = 1440f;
        private const float HEIGHT = 810f;
        private const float CELL_W = 176f;
        private const float CELL_H = 114f;
        private const float BOARD_X = 350f;
        private const float BOARD_Y = 94f;
        private const float CELL_STEP_X = 190f;
        private const float CELL_STEP_Y = 126f;

        private readonly DiceBingoUiBuilder _ui;
        private readonly Canvas _canvas;
        private readonly RectTransform _safeRoot;
        private readonly RectTransform _shakeRoot;
        private readonly RawImage _vortexBgImg;
        private readonly RawImage _crtOverlayImg;
        private readonly RectTransform _popupLayer;

        // Toast
        private readonly GameObject _toastObj;
        private readonly Image _toastBorder;
        private readonly Text _toastTxt;
        private float _toastTimer;

        // Screen shake & cell bumps
        private float _shakeTimer;
        private float _shakeStrength;
        private readonly float[] _cellBumpTimers = new float[DiceBingoGame.CELL_COUNT];
        private int? _animatedScoreOverride;

        // Shared Top Header
        private readonly GameObject _headerObj;
        public PixelControl HomeLogoBtn { get; }
        private readonly Text _headerSubTxt;
        public PixelControl HeaderContextBtn { get; }
        private readonly Text _headerGoldTxt;
        public PixelControl HeaderCollectionBtn { get; }
        public PixelControl HeaderSettingsBtn { get; }

        // 01 Main Menu
        private readonly GameObject _menuRoot;
        private readonly Text _menuHighScoreTxt;
        private readonly Text _menuCollectionTxt;
        private readonly RectTransform _menuLogoCard;
        private readonly PixelDieWidget _menuFloatDie;
        private readonly RectTransform _menuFloatTile;
        public PixelControl MenuNewGameBtn { get; }
        public PixelControl MenuContinueBtn { get; }
        public PixelControl MenuCollectionBtn { get; }
        public PixelControl MenuSettingsBtn { get; }

        // 02 Set & Stake Select
        private readonly GameObject _setSelectRoot;
        public PixelControl[] SetQuickTabs { get; } = new PixelControl[6];
        public PixelControl SetPrevBtn { get; }
        public PixelControl SetNextBtn { get; }
        private readonly Image _setCupPreviewImg;
        private readonly PixelDieWidget[] _setPreviewDice = new PixelDieWidget[3];
        private readonly Text _setCodeTxt;
        private readonly Text _setStatusTxt;
        private readonly Text _setNameTxt;
        private readonly Text _setTurnsTxt;
        private readonly Text _setRerollsTxt;
        private readonly Text _setRuleTxt;
        private readonly Text _setBoardDistTxt;
        private readonly Text _setStakeSummaryTxt;
        public PixelControl StartRunBtn { get; }
        private readonly Text _stakeHeaderRuleTxt;
        public PixelControl[] StakeBtns { get; } = new PixelControl[7];

        // 03 Chapter Select (Challenge / Skip)
        private readonly GameObject _chapterRoot;
        private readonly Image[] _chapCardBorders = new Image[3];
        private readonly Image[] _chapCardFaces = new Image[3];
        private readonly Text[] _chapStatusTxts = new Text[3];
        private readonly Text[] _chapStageTxts = new Text[3];
        private readonly Text[] _chapTargetTxts = new Text[3];
        private readonly Text[] _chapRewardTxts = new Text[3];
        public PixelControl[] ChapChallengeBtns { get; } = new PixelControl[3];
        private readonly GameObject[] _chapSkipBoxes = new GameObject[2];
        private readonly Text[] _chapSkipTitleTxts = new Text[2];
        private readonly Text[] _chapSkipDescTxts = new Text[2];
        public PixelControl[] ChapSkipBtns { get; } = new PixelControl[2];
        private readonly Text _chapBossNameTxt;
        private readonly Text _chapBossRuleTxt;

        // Chapter Board Preview Modal
        private readonly GameObject _chapBoardModal;
        private readonly BingoCellWidget[] _chapPreviewCells = new BingoCellWidget[DiceBingoGame.CELL_COUNT];
        private readonly Text _chapPreviewBossHintTxt;
        public PixelControl ChapBoardCloseBtn { get; }

        // 04 In-Game
        private readonly GameObject _inGameRoot;
        private readonly Text _igScoreTxt;
        private readonly Image _igProgressFill;
        private readonly Text _igTargetTxt;
        private readonly Text _igTurnsTxt;
        private readonly Text _igBingoCountTxt;
        private readonly Image _igNoticeBorder;
        private readonly Text _igNoticeTitleTxt;
        private readonly Text _igNoticeBodyTxt;
        public BingoCellWidget[] IgCells { get; } = new BingoCellWidget[DiceBingoGame.CELL_COUNT];
        private readonly Image[] _rowLineFrames = new Image[4];
        private readonly Image[] _colLineFrames = new Image[4];
        private readonly Image[,] _diagLineMarks = new Image[2, 3];
        private readonly Text _igCellHintTxt;
        private readonly Text _igRelicCountTxt;
        public PixelControl[] IgRelicSlots { get; } = new PixelControl[DiceBingoGame.MAX_RELICS];
        private readonly Text _igItemCountTxt;
        public PixelControl[] IgItemSlots { get; } = new PixelControl[DiceBingoGame.MAX_CONSUMABLES];
        public PixelDieWidget[] IgDice { get; } = new PixelDieWidget[DiceBingoGame.DICE_COUNT];
        public PixelControl IgChanceBtn { get; }
        public PixelControl IgRollBtn { get; }
        public PixelControl IgConfirmBtn { get; }

        // 05 Roll Table Modal
        private readonly GameObject _rollModal;
        private readonly RectTransform _rollViewRect;
        private readonly EventTrigger _cupEvents;
        private readonly Text _rollTitleTxt;
        private readonly Text _rollHeldTrayTxt;
        private readonly Text _rollStatusTxt;
        private readonly Image _shakeProgressFill;
        public PixelControl QuickThrowBtn { get; }

        // 06 Cash-Out Receipt Modal
        private readonly GameObject _cashOutModal;
        private readonly Text _cashScoreSummaryTxt;
        private readonly Text _cashBaseLineTxt;
        private readonly Text _cashInvestLineTxt;
        private readonly Text _cashTurnLineTxt;
        private readonly Text _cashBossLineTxt;
        private readonly Text _cashRelicLineTxt;
        private readonly Text _cashTotalGoldTxt;
        public PixelControl CashOutConfirmBtn { get; }

        // 07 Shop
        private readonly GameObject _shopRoot;
        private readonly Text _shopGoldBigTxt;
        private readonly Text _shopVoucherTxt;
        public PixelControl[] ShopOwnedRelicSellBtns { get; } = new PixelControl[DiceBingoGame.MAX_RELICS];
        public PixelControl ShopRerollBtn { get; }
        public PixelControl ShopNextStageBtn { get; }
        private readonly Image[] _shopRelicCardBorders = new Image[3];
        private readonly Text[] _shopRelicTagTxts = new Text[3];
        private readonly Text[] _shopRelicPriceTxts = new Text[3];
        private readonly Text[] _shopRelicNameTxts = new Text[3];
        private readonly Text[] _shopRelicDescTxts = new Text[3];
        public PixelControl[] ShopRelicBuyBtns { get; } = new PixelControl[3];
        private readonly Image _shopConsBorder;
        private readonly Text _shopConsPriceTxt;
        private readonly Text _shopConsNameTxt;
        private readonly Text _shopConsDescTxt;
        public PixelControl ShopConsBuyBtn { get; }
        public PixelControl[] ShopUpgradeBtns { get; } = new PixelControl[2];
        private readonly Text[] _shopUpgradeDescTxts = new Text[2];
        public PixelControl ShopOpenReplaceBtn { get; }
        public PixelControl ShopOpenSwapBtn { get; }
        public PixelControl ShopOpenSpecialBtn { get; }
        private readonly Text _shopSpecialDescTxt;

        // 08 Board Edit Modal
        private readonly GameObject _editModal;
        private readonly Text _editCrossHintTxt;
        public BingoCellWidget[] EditBoardCells { get; } = new BingoCellWidget[DiceBingoGame.CELL_COUNT];
        public PixelControl[] EditModeTabBtns { get; } = new PixelControl[3];
        private readonly GameObject _editCandidateGroup;
        public PixelControl[] EditCandidateBtns { get; } = new PixelControl[3];
        private readonly Text _editBeforeTitleTxt;
        private readonly Text _editBeforeDetailTxt;
        private readonly Text _editArrowTxt;
        private readonly Text _editAfterTitleTxt;
        private readonly Text _editAfterDetailTxt;
        private readonly Text _editWarningTxt;
        public PixelControl EditCancelBtn { get; }
        public PixelControl EditConfirmBtn { get; }

        // 09 Collection & Settings Modal
        private readonly GameObject _infoModal;
        public PixelControl[] InfoSubTabBtns { get; } = new PixelControl[3];
        public PixelControl InfoCloseBtn { get; }
        private readonly GameObject _infoRelicsGroup;
        public PixelControl[] RelicCatFilterBtns { get; } = new PixelControl[7];
        public PixelControl RelicPrevPageBtn { get; }
        public PixelControl RelicNextPageBtn { get; }
        private readonly Text _relicPageTxt;
        private readonly Image[] _colRelicBorders = new Image[8];
        private readonly Text[] _colRelicCodeTxts = new Text[8];
        private readonly Text[] _colRelicNameTxts = new Text[8];
        private readonly Text[] _colRelicDescTxts = new Text[8];
        private readonly GameObject _infoHandsGroup;
        private readonly Text[] _colHandTitleTxts = new Text[10];
        private readonly Text[] _colHandBodyTxts = new Text[10];
        private readonly GameObject _infoSettingsGroup;
        public PixelControl OptRollModeBtn { get; }
        public PixelControl OptSensorBtn { get; }
        public PixelControl OptAnimSpeedBtn { get; }
        public PixelControl OptCrtBtn { get; }
        public PixelControl OptShakeBtn { get; }
        public PixelControl OptSfxBtn { get; }

        // 10 Run Result
        private readonly GameObject _resultRoot;
        private readonly Image _resMainBorder;
        private readonly Image _resBannerBorder;
        private readonly Image _resBannerFace;
        private readonly Text _resSubBannerTxt;
        private readonly Text _resTitleTxt;
        private readonly Text _resStageReachedTxt;
        private readonly Text _resBestScoreTxt;
        private readonly Text _resTotalBingoTxt;
        private readonly Text _resSetStakeTxt;
        private readonly Text[] _resRelicNames = new Text[DiceBingoGame.MAX_RELICS];
        private readonly Text _resUnlockTxt;
        public PixelControl ResultNewRunBtn { get; }
        public PixelControl ResultMenuBtn { get; }
        private readonly Text _resEditCountTxt;
        private readonly BingoCellWidget[] _resBoardCells = new BingoCellWidget[DiceBingoGame.CELL_COUNT];
        private readonly Text _resMostHandTxt;

        private Rect _safeArea;
        private Vector2Int _screenSize;

        public DiceBingo_view(Transform parentTrans, RenderTexture tableTexture, DiceBingoPixelKit kit)
        {
            _ui = new DiceBingoUiBuilder(kit);

            var cameraObj = new GameObject("HUD Camera", typeof(Camera));
            cameraObj.transform.SetParent(parentTrans, false);
            Camera cam = cameraObj.GetComponent<Camera>();
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = MidnightPalette.BG;

            var canvasObj = new GameObject("Midnight CRT HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(parentTrans, false);
            _canvas = canvasObj.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // Full-bleed scrolling Midnight Vortex Background
            var bgRt = new GameObject("Midnight Vortex BG", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            bgRt.SetParent(canvasObj.transform, false);
            DiceBingoUiBuilder.StretchFull(bgRt);
            _vortexBgImg = bgRt.GetComponent<RawImage>();
            _vortexBgImg.texture = kit.VortexTex;
            _vortexBgImg.raycastTarget = false;

            // Safe-area scaled 1440x810 Root + Screen-Shake child
            _safeRoot = _ui.NewRect(canvasObj.transform, "Safe Area Root", 0, 0, WIDTH, HEIGHT);
            _safeRoot.pivot = new Vector2(0.5f, 0.5f);
            _shakeRoot = _ui.NewRect(_safeRoot, "Shake Container", 0, 0, WIDTH, HEIGHT);

            // ---------- BUILD SHARED HEADER ----------
            RectTransform headerRt = _ui.NewRect(_shakeRoot, "Shared Header", 0, 0, WIDTH, 72);
            _headerObj = headerRt.gameObject;
            _ui.MakeImage(headerRt, "HeaderBg", 0, 0, WIDTH, 70, MidnightPalette.PANEL_DEEP);
            _ui.MakeImage(headerRt, "HeaderLine", 0, 70, WIDTH, 2, MidnightPalette.BORDER);
            HomeLogoBtn = _ui.MakePixelControl(headerRt, "LogoBtn", 34, 14, 152, 42, 18, 0, 3f);
            HomeLogoBtn.TitleTxt.text = "DICE BINGO";
            DiceBingoUiBuilder.Paint(HomeLogoBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);
            _headerSubTxt = _ui.MakeText(headerRt, "", 202, 14, 590, 42, 18, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            HeaderContextBtn = _ui.MakePixelControl(headerRt, "ContextBtn", 814, 14, 210, 42, 15, 0, 3f);
            RectTransform goldBox = _ui.MakePixelPanel(headerRt, "GoldChip", 1038, 14, 132, 42, MidnightPalette.PANEL, MidnightPalette.GOLD, 3f);
            _headerGoldTxt = _ui.MakeText(goldBox, "● 0 G", 8, 0, 116, 42, 18, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            HeaderCollectionBtn = _ui.MakePixelControl(headerRt, "HeaderCol", 1184, 14, 102, 42, 16, 0, 3f);
            HeaderCollectionBtn.TitleTxt.text = "도감";
            HeaderSettingsBtn = _ui.MakePixelControl(headerRt, "HeaderOpt", 1298, 14, 108, 42, 16, 0, 3f);
            HeaderSettingsBtn.TitleTxt.text = "설정";

            // ---------- 01 MAIN MENU ----------
            RectTransform menuRt = _ui.NewRect(_shakeRoot, "01_MainMenu", 0, 0, WIDTH, HEIGHT);
            _menuRoot = menuRt.gameObject;
            RectTransform verChip = _ui.MakePixelPanel(menuRt, "VerChip", 48, 28, 340, 40, MidnightPalette.PANEL, MidnightPalette.BORDER, 3f);
            _ui.MakeText(verChip, "v0.4 PROTOTYPE  ·  MIDNIGHT CRT", 12, 0, 316, 40, 14, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);
            RectTransform hiChip = _ui.MakePixelPanel(menuRt, "HiChip", 980, 28, 204, 40, MidnightPalette.PANEL, MidnightPalette.BORDER, 3f);
            _menuHighScoreTxt = _ui.MakeText(hiChip, "", 10, 0, 184, 40, 15, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            RectTransform colChip = _ui.MakePixelPanel(menuRt, "ColChip", 1198, 28, 194, 40, MidnightPalette.PANEL, MidnightPalette.BORDER, 3f);
            _menuCollectionTxt = _ui.MakeText(colChip, "", 10, 0, 174, 40, 15, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);

            _menuFloatDie = _ui.MakeDieWidget(menuRt, "MenuDie", 306, 248, 104, false);
            DiceBingoUiBuilder.PaintDie(_menuFloatDie, 6, MidnightPalette.INK, MidnightPalette.GOLD_INK, MidnightPalette.GOLD);

            _menuLogoCard = _ui.MakePixelPanel(menuRt, "LogoPlaque", 436, 206, 568, 188, MidnightPalette.PANEL, MidnightPalette.GOLD, 6f);
            _ui.MakeText(_menuLogoCard, "ROGUELITE YACHT × BINGO", 16, 22, 536, 30, 18, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);
            _ui.MakeText(_menuLogoCard, "DICE BINGO", 20, 62, 536, 98, 68, MidnightPalette.ROSE, TextAnchor.MiddleCenter, true, false);
            _ui.MakeText(_menuLogoCard, "DICE BINGO", 16, 58, 536, 98, 68, MidnightPalette.INK, TextAnchor.MiddleCenter, true, true);

            _menuFloatTile = _ui.MakePixelPanel(menuRt, "MenuBingoTile", 1030, 248, 104, 104, MidnightPalette.CYAN_BG, MidnightPalette.CYAN, 5f);
            _ui.MakeText(_menuFloatTile, "BINGO\n+100%", 6, 6, 92, 92, 20, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);

            _ui.MakeText(menuRt, "주사위를 흔들어 족보를 기록하고, 빙고 줄을 완성해 기록 점수를 한 번씩 더 터뜨리세요",
                220, 434, 1000, 36, 18, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);

            MenuNewGameBtn = _ui.MakePixelControl(menuRt, "NewGameBtn", 64, 616, 412, 120, 26, 16, 5f);
            MenuNewGameBtn.TitleTxt.text = "새 게임 시작 ▶";
            MenuNewGameBtn.SubTxt.text = "주사위 세트 및 누적 난이도 선택";

            MenuContinueBtn = _ui.MakePixelControl(menuRt, "ContinueBtn", 496, 616, 428, 120, 23, 16, 5f);
            MenuCollectionBtn = _ui.MakePixelControl(menuRt, "MenuColBtn", 944, 616, 206, 120, 23, 15, 5f);
            MenuCollectionBtn.TitleTxt.text = "도감";
            MenuCollectionBtn.SubTxt.text = "유물 · 족보 규칙";
            MenuSettingsBtn = _ui.MakePixelControl(menuRt, "MenuOptBtn", 1170, 616, 206, 120, 23, 15, 5f);
            MenuSettingsBtn.TitleTxt.text = "설정";
            MenuSettingsBtn.SubTxt.text = "굴림 · CRT 화면";

            // ---------- 02 SET & STAKE SELECT ----------
            RectTransform setRt = _ui.NewRect(_shakeRoot, "02_SetSelect", 0, 0, WIDTH, HEIGHT);
            _setSelectRoot = setRt.gameObject;
            for (int i = 0; i < 6; i++)
            {
                SetQuickTabs[i] = _ui.MakePixelControl(setRt, $"SetTab_{i}", 38 + i * 230, 88, 216, 44, 16, 0, 3f);
            }
            SetPrevBtn = _ui.MakePixelControl(setRt, "SetPrev", 38, 150, 68, 426, 28, 0, 4f);
            SetPrevBtn.TitleTxt.text = "◀";
            SetNextBtn = _ui.MakePixelControl(setRt, "SetNext", 974, 150, 68, 426, 28, 0, 4f);
            SetNextBtn.TitleTxt.text = "▶";

            RectTransform setCard = _ui.MakePixelPanel(setRt, "SetShowcase", 120, 150, 840, 426, MidnightPalette.PANEL, MidnightPalette.CELL_AVAIL_BORDER, 5f);
            RectTransform feltBox = _ui.MakePixelPanel(setCard, "SetFeltPreview", 24, 24, 272, 378, new Color32(21, 29, 74, 255), MidnightPalette.BORDER, 3f);
            RectTransform cupBox = _ui.MakePixelPanel(feltBox, "CupPreview", 76, 36, 120, 146, MidnightPalette.CELL_AVAIL, MidnightPalette.GOLD, 4f);
            _setCupPreviewImg = cupBox.Find("Border/Face").GetComponent<Image>();
            _ui.MakeText(cupBox, "CUP", 0, 0, 120, 146, 22, MidnightPalette.INK, TextAnchor.MiddleCenter, true);
            int[] sampleFaces = { 6, 5, 1 };
            for (int d = 0; d < 3; d++)
            {
                _setPreviewDice[d] = _ui.MakeDieWidget(feltBox, $"PreviewDie_{d}", 24 + d * 78, 252, 68, false);
                DiceBingoUiBuilder.PaintDie(_setPreviewDice[d], sampleFaces[d], MidnightPalette.INK, MidnightPalette.GOLD_INK, MidnightPalette.SHADOW);
            }

            _setCodeTxt = _ui.MakeText(setCard, "", 322, 30, 260, 28, 16, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _setStatusTxt = _ui.MakeText(setCard, "✓ 사용 가능", 600, 30, 212, 28, 16, MidnightPalette.CYAN, TextAnchor.MiddleRight, true);
            _setNameTxt = _ui.MakeText(setCard, "", 322, 68, 490, 52, 38, MidnightPalette.INK, TextAnchor.MiddleLeft, true);

            RectTransform turnBox = _ui.MakePixelPanel(setCard, "TurnStat", 322, 138, 236, 62, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _setTurnsTxt = _ui.MakeText(turnBox, "", 12, 0, 212, 62, 20, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            RectTransform rerollBox = _ui.MakePixelPanel(setCard, "RerollStat", 574, 138, 238, 62, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _setRerollsTxt = _ui.MakeText(rerollBox, "", 12, 0, 214, 62, 20, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);

            RectTransform ruleBox = _ui.MakePixelPanel(setCard, "SetRuleBox", 322, 218, 490, 184, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _ui.MakeText(ruleBox, "세트 고유 규칙", 18, 14, 454, 26, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _setRuleTxt = _ui.MakeText(ruleBox, "", 18, 48, 454, 120, 20, MidnightPalette.INK, TextAnchor.UpperLeft, true);

            RectTransform startPanel = _ui.MakePixelPanel(setRt, "StartRunPanel", 1056, 150, 346, 426, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(startPanel, "초기 4×4 보드 구성", 22, 24, 302, 26, 16, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _setBoardDistTxt = _ui.MakeText(startPanel, "", 22, 54, 302, 54, 19, MidnightPalette.INK, TextAnchor.UpperLeft, true);
            _ui.MakeImage(startPanel, "Div", 22, 126, 302, 2, MidnightPalette.BORDER);
            _ui.MakeText(startPanel, "선택한 난이도 제약", 22, 144, 302, 26, 16, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _setStakeSummaryTxt = _ui.MakeText(startPanel, "", 22, 176, 302, 118, 17, MidnightPalette.GOLD, TextAnchor.UpperLeft, true);
            StartRunBtn = _ui.MakePixelControl(startPanel, "StartRunBtn", 22, 314, 302, 88, 25, 0, 4f);
            StartRunBtn.TitleTxt.text = "RUN 시작 ▶";

            RectTransform stakePanel = _ui.MakePixelPanel(setRt, "StakePanel", 38, 596, 1364, 186, MidnightPalette.PANEL, MidnightPalette.BORDER, 4f);
            _ui.MakeText(stakePanel, "누적 난이도 (STAKE)  ·  상위 단계는 이전 단계의 모든 규칙을 누적 적용합니다", 22, 14, 680, 28, 16, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _stakeHeaderRuleTxt = _ui.MakeText(stakePanel, "", 710, 14, 632, 28, 16, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);
            for (int i = 0; i < 7; i++)
            {
                StakeBtns[i] = _ui.MakePixelControl(stakePanel, $"Stake_{i}", 20 + i * 191, 56, 181, 108, 19, 13, 3f);
            }

            // ---------- 03 CHAPTER SELECT ----------
            RectTransform chapRt = _ui.NewRect(_shakeRoot, "03_ChapterSelect", 0, 0, WIDTH, HEIGHT);
            _chapterRoot = chapRt.gameObject;
            for (int c = 0; c < 3; c++)
            {
                float cx = 38 + c * 463;
                bool isBossCol = c == 2;
                RectTransform colRt = _ui.MakePixelPanel(chapRt, $"StageCol_{c}", cx, 94, 438, 686,
                    isBossCol ? MidnightPalette.ROSE_BG : MidnightPalette.PANEL,
                    isBossCol ? MidnightPalette.ROSE : MidnightPalette.BORDER, 5f);
                _chapCardBorders[c] = colRt.Find("Border").GetComponent<Image>();
                _chapCardFaces[c] = colRt.Find("Border/Face").GetComponent<Image>();

                _chapStatusTxts[c] = _ui.MakeText(colRt, "", 22, 20, 220, 30, 16, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
                _chapStageTxts[c] = _ui.MakeText(colRt, "", 242, 20, 174, 30, 16, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);

                RectTransform targetBox = _ui.MakePixelPanel(colRt, "TargetBox", 22, 64, 394, 134, MidnightPalette.PANEL_DEEP, isBossCol ? MidnightPalette.ROSE : MidnightPalette.BORDER, 3f);
                _ui.MakeText(targetBox, "목표 점수", 0, 14, 394, 26, 16, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);
                _chapTargetTxts[c] = _ui.MakeText(targetBox, "", 0, 44, 394, 74, 52, isBossCol ? MidnightPalette.ROSE : MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);

                RectTransform rewBox = _ui.MakePixelPanel(colRt, "RewardBox", 22, 214, 394, 96, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
                _chapRewardTxts[c] = _ui.MakeText(rewBox, "", 16, 10, 362, 76, 16, MidnightPalette.INK, TextAnchor.MiddleLeft, true);

                if (!isBossCol)
                {
                    ChapChallengeBtns[c] = _ui.MakePixelControl(colRt, $"Challenge_{c}", 22, 330, 394, 78, 23, 0, 4f);
                    ChapChallengeBtns[c].TitleTxt.text = "스테이지 도전 ▶";

                    RectTransform skipBox = _ui.MakePixelPanel(colRt, $"SkipBox_{c}", 22, 430, 394, 226, MidnightPalette.PANEL_DEEP, MidnightPalette.CYAN, 3f);
                    _chapSkipBoxes[c] = skipBox.gameObject;
                    _chapSkipTitleTxts[c] = _ui.MakeText(skipBox, "", 16, 14, 362, 28, 17, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
                    _chapSkipDescTxts[c] = _ui.MakeText(skipBox, "", 16, 48, 362, 86, 16, MidnightPalette.INK, TextAnchor.UpperLeft, false);
                    ChapSkipBtns[c] = _ui.MakePixelControl(skipBox, $"SkipBtn_{c}", 16, 146, 362, 62, 18, 0, 3f);
                    ChapSkipBtns[c].TitleTxt.text = "스킵하고 보상 받기 ⏭";
                }
                else
                {
                    RectTransform bossRuleBox = _ui.MakePixelPanel(colRt, "BossRuleBox", 22, 330, 394, 232, new Color32(30, 12, 28, 255), MidnightPalette.ROSE, 3f);
                    _chapBossNameTxt = _ui.MakeText(bossRuleBox, "", 18, 16, 358, 34, 21, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
                    _chapBossRuleTxt = _ui.MakeText(bossRuleBox, "", 18, 58, 358, 156, 17, MidnightPalette.INK, TextAnchor.UpperLeft, false);
                    ChapChallengeBtns[2] = _ui.MakePixelControl(colRt, "BossChallenge", 22, 582, 394, 78, 23, 0, 4f);
                    ChapChallengeBtns[2].TitleTxt.text = "보스 스테이지 도전 ▶";
                }
            }

            // Chapter Board Preview Modal
            RectTransform chapModalRt = _ui.NewRect(_shakeRoot, "Modal_ChapterBoard", 0, 0, WIDTH, HEIGHT);
            _chapBoardModal = chapModalRt.gameObject;
            _ui.MakeImage(chapModalRt, "Dim", 0, 0, WIDTH, HEIGHT, MidnightPalette.DIM_OVERLAY, true);
            RectTransform cbBox = _ui.MakePixelPanel(chapModalRt, "BoardPreviewBox", 310, 96, 820, 626, MidnightPalette.PANEL, MidnightPalette.GOLD, 6f);
            _ui.MakeText(cbBox, "현재 내 4×4 빙고판 배치 (★ = 대각선 교차 칸)", 26, 20, 580, 34, 20, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            ChapBoardCloseBtn = _ui.MakePixelControl(cbBox, "ClosePreview", 682, 16, 112, 42, 16, 0, 3f);
            ChapBoardCloseBtn.TitleTxt.text = "닫기 ✕";
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                float px = 26 + (i % 4) * 194;
                float py = 74 + (i / 4) * 122;
                _chapPreviewCells[i] = _ui.MakeBingoCell(cbBox, $"PrevCell_{i}", px, py, 182, 110);
                _chapPreviewCells[i].Control.Btn.interactable = false;
            }
            _chapPreviewBossHintTxt = _ui.MakeText(cbBox, "", 26, 568, 768, 38, 16, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);

            // ---------- 04 IN-GAME ----------
            RectTransform igRt = _ui.NewRect(_shakeRoot, "04_InGame", 0, 0, WIDTH, HEIGHT);
            _inGameRoot = igRt.gameObject;

            // Left Score Panel
            RectTransform leftPanel = _ui.MakePixelPanel(igRt, "LeftScorePanel", 38, 88, 282, 542, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(leftPanel, "현재 점수", 22, 18, 238, 26, 17, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _igScoreTxt = _ui.MakeText(leftPanel, "0", 20, 44, 242, 78, 62, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            RectTransform progBg = _ui.MakePixelPanel(leftPanel, "ProgTrack", 22, 132, 238, 18, MidnightPalette.BG, MidnightPalette.BORDER, 0f);
            _igProgressFill = _ui.MakeImage(progBg, "ProgFill", 3, 3, 0, 12, MidnightPalette.CYAN);
            _ui.MakeText(leftPanel, "목표 점수", 22, 162, 110, 32, 17, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _igTargetTxt = _ui.MakeText(leftPanel, "350", 132, 160, 128, 34, 26, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);
            _ui.MakeImage(leftPanel, "LDiv1", 22, 208, 238, 2, MidnightPalette.BORDER);
            _ui.MakeText(leftPanel, "남은 턴", 22, 224, 110, 36, 18, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _igTurnsTxt = _ui.MakeText(leftPanel, "8 / 8", 120, 222, 140, 38, 28, MidnightPalette.INK, TextAnchor.MiddleRight, true);
            _ui.MakeText(leftPanel, "완성한 빙고", 22, 276, 124, 36, 18, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _igBingoCountTxt = _ui.MakeText(leftPanel, "0 줄", 136, 274, 124, 38, 28, MidnightPalette.CYAN, TextAnchor.MiddleRight, true);
            _ui.MakeImage(leftPanel, "LDiv2", 22, 328, 238, 2, MidnightPalette.BORDER);

            RectTransform noticeBox = _ui.MakePixelPanel(leftPanel, "NoticeBox", 20, 346, 242, 174, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _igNoticeBorder = noticeBox.Find("Border").GetComponent<Image>();
            _igNoticeTitleTxt = _ui.MakeText(noticeBox, "", 14, 12, 214, 26, 15, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _igNoticeBodyTxt = _ui.MakeText(noticeBox, "", 14, 42, 214, 120, 14, MidnightPalette.MUTED, TextAnchor.UpperLeft, false);

            // Center 4x4 Bingo Cells + Line Frames
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                Vector2 pos = GetBoardCellTopLeft(i);
                IgCells[i] = _ui.MakeBingoCell(igRt, $"IgCell_{i}", pos.x, pos.y, CELL_W, CELL_H);
            }
            for (int r = 0; r < 4; r++)
            {
                _rowLineFrames[r] = _ui.MakeDashedBox(igRt, $"RowLine_{r}", BOARD_X - 6, BOARD_Y - 6 + r * CELL_STEP_Y, CELL_STEP_X * 3 + CELL_W + 12, CELL_H + 12, MidnightPalette.GOLD);
                _rowLineFrames[r].enabled = false;
            }
            for (int c = 0; c < 4; c++)
            {
                _colLineFrames[c] = _ui.MakeDashedBox(igRt, $"ColLine_{c}", BOARD_X - 6 + c * CELL_STEP_X, BOARD_Y - 6, CELL_W + 12, CELL_STEP_Y * 3 + CELL_H + 12, MidnightPalette.GOLD);
                _colLineFrames[c].enabled = false;
            }
            BuildDiagonalMarkers(igRt);
            _igCellHintTxt = _ui.MakeText(igRt, "", BOARD_X, 600, 746, 30, 15, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);

            // Right Panel: Relics (5) + Consumables (2)
            RectTransform rightPanel = _ui.MakePixelPanel(igRt, "RightEquipPanel", 1120, 88, 282, 542, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(rightPanel, "보유 유물", 20, 16, 150, 28, 18, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _igRelicCountTxt = _ui.MakeText(rightPanel, "0 / 5", 172, 16, 90, 28, 16, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                float rx = 20 + (r % 3) * 84;
                float ry = 54 + (r / 3) * 118;
                IgRelicSlots[r] = _ui.MakePixelControl(rightPanel, $"RelicSlot_{r}", rx, ry, 74, 106, 13, 12, 3f);
            }
            _ui.MakeImage(rightPanel, "RDiv", 20, 308, 242, 2, MidnightPalette.BORDER);
            _ui.MakeText(rightPanel, "소비 아이템", 20, 324, 150, 28, 18, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _igItemCountTxt = _ui.MakeText(rightPanel, "0 / 2", 172, 324, 90, 28, 16, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);
            for (int it = 0; it < DiceBingoGame.MAX_CONSUMABLES; it++)
            {
                IgItemSlots[it] = _ui.MakePixelControl(rightPanel, $"ItemSlot_{it}", 20 + it * 126, 364, 116, 152, 15, 13, 3f);
            }

            // Bottom Dice & Action Dock
            RectTransform bottomPanel = _ui.MakePixelPanel(igRt, "BottomDock", 38, 646, 1364, 140, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(bottomPanel, "주사위 고정\n클릭 · 터치", 24, 30, 132, 80, 17, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            for (int d = 0; d < DiceBingoGame.DICE_COUNT; d++)
            {
                IgDice[d] = _ui.MakeDieWidget(bottomPanel, $"HoldDie_{d}", 172 + d * 102, 27, 86, true);
            }
            _ui.MakeImage(bottomPanel, "DockDiv", 698, 24, 2, 92, MidnightPalette.BORDER);
            IgChanceBtn = _ui.MakePixelControl(bottomPanel, "ChanceBtn", 722, 26, 178, 88, 19, 0, 4f);
            IgRollBtn = _ui.MakePixelControl(bottomPanel, "RollBtn", 916, 26, 200, 88, 20, 0, 4f);
            IgConfirmBtn = _ui.MakePixelControl(bottomPanel, "ConfirmBtn", 1132, 26, 208, 88, 22, 0, 4f);

            // ---------- 05 ROLL TABLE MODAL ----------
            RectTransform rollRt = _ui.NewRect(_shakeRoot, "05_RollModal", 0, 0, WIDTH, HEIGHT);
            _rollModal = rollRt.gameObject;
            _ui.MakeImage(rollRt, "Dim", 0, 0, WIDTH, HEIGHT, MidnightPalette.DIM_OVERLAY, true);
            RectTransform rollBox = _ui.MakePixelPanel(rollRt, "RollBox", 104, 52, 1232, 706, MidnightPalette.PANEL, MidnightPalette.GOLD, 6f);
            RectTransform pixelTag = _ui.MakePixelPanel(rollBox, "PixelTag", 32, 20, 210, 36, MidnightPalette.GOLD, Color.white, 2f);
            _ui.MakeText(pixelTag, "3D PIXEL TABLE", 6, 0, 198, 36, 15, MidnightPalette.GOLD_INK, TextAnchor.MiddleCenter, true, false);
            _rollTitleTxt = _ui.MakeText(rollBox, "", 258, 20, 560, 36, 22, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            RectTransform heldTray = _ui.MakePixelPanel(rollBox, "HeldTray", 834, 18, 366, 40, MidnightPalette.PANEL_DEEP, MidnightPalette.CYAN, 2f);
            _rollHeldTrayTxt = _ui.MakeText(heldTray, "", 12, 0, 342, 40, 15, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);

            RectTransform trayFrame = _ui.MakePixelPanel(rollBox, "TrayFrame", 32, 72, 1168, 514, new Color32(36, 26, 58, 255), MidnightPalette.GOLD, 4f);
            _rollViewRect = _ui.NewRect(trayFrame, "PixelTableRawImage", 10, 10, 1148, 494);
            RawImage tableRaw = _rollViewRect.gameObject.AddComponent<RawImage>();
            tableRaw.texture = tableTexture;
            _cupEvents = tableRaw.gameObject.AddComponent<EventTrigger>();

            _rollStatusTxt = _ui.MakeText(rollBox, "", 36, 602, 820, 34, 18, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            RectTransform shakeTrack = _ui.MakePixelPanel(rollBox, "ShakeTrack", 36, 646, 820, 24, MidnightPalette.BG, MidnightPalette.BORDER, 0f);
            _shakeProgressFill = _ui.MakeImage(shakeTrack, "ShakeFill", 3, 3, 0, 18, MidnightPalette.GOLD);
            QuickThrowBtn = _ui.MakePixelControl(rollBox, "QuickThrowBtn", 884, 606, 316, 68, 20, 0, 4f);
            QuickThrowBtn.TitleTxt.text = "바로 던지기  ·  Space";
            DiceBingoUiBuilder.Paint(QuickThrowBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);

            // ---------- 06 CASH-OUT MODAL ----------
            RectTransform cashRt = _ui.NewRect(_shakeRoot, "06_CashOutModal", 0, 0, WIDTH, HEIGHT);
            _cashOutModal = cashRt.gameObject;
            _ui.MakeImage(cashRt, "Dim", 0, 0, WIDTH, HEIGHT, MidnightPalette.DIM_OVERLAY, true);
            RectTransform cashBox = _ui.MakePixelPanel(cashRt, "CashBox", 380, 112, 680, 586, MidnightPalette.PANEL, MidnightPalette.CYAN, 6f);
            _ui.MakeText(cashBox, "STAGE CLEARED!", 32, 24, 340, 28, 18, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _ui.MakeText(cashBox, "스테이지 정산 영수증", 32, 54, 380, 44, 32, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _cashScoreSummaryTxt = _ui.MakeText(cashBox, "", 410, 38, 238, 56, 24, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);
            _ui.MakeImage(cashBox, "CDiv", 32, 114, 616, 2, MidnightPalette.BORDER);

            RectTransform recBox = _ui.MakePixelPanel(cashBox, "ReceiptLines", 32, 134, 616, 316, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
            _cashBaseLineTxt = _ui.MakeText(recBox, "", 24, 18, 568, 36, 18, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _cashInvestLineTxt = _ui.MakeText(recBox, "", 24, 64, 568, 36, 18, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _cashTurnLineTxt = _ui.MakeText(recBox, "", 24, 110, 568, 36, 18, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _cashBossLineTxt = _ui.MakeText(recBox, "", 24, 156, 568, 36, 18, MidnightPalette.ROSE, TextAnchor.MiddleLeft, true);
            _cashRelicLineTxt = _ui.MakeText(recBox, "", 24, 202, 568, 36, 18, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _ui.MakeImage(recBox, "RecDiv", 24, 250, 568, 2, MidnightPalette.BORDER);
            _cashTotalGoldTxt = _ui.MakeText(recBox, "", 24, 260, 568, 44, 24, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);

            CashOutConfirmBtn = _ui.MakePixelControl(cashBox, "CashOutConfirm", 32, 474, 616, 82, 24, 0, 4f);
            DiceBingoUiBuilder.Paint(CashOutConfirmBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);

            // ---------- 07 SHOP ----------
            RectTransform shopRt = _ui.NewRect(_shakeRoot, "07_Shop", 0, 0, WIDTH, HEIGHT);
            _shopRoot = shopRt.gameObject;
            RectTransform shopLeft = _ui.MakePixelPanel(shopRt, "ShopLeft", 38, 88, 294, 696, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            RectTransform shopGoldBox = _ui.MakePixelPanel(shopLeft, "ShopGoldBox", 20, 18, 254, 84, MidnightPalette.PANEL_DEEP, MidnightPalette.GOLD, 3f);
            _ui.MakeText(shopGoldBox, "보유 골드", 0, 10, 254, 22, 15, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);
            _shopGoldBigTxt = _ui.MakeText(shopGoldBox, "● 0 G", 0, 32, 254, 46, 32, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            _shopVoucherTxt = _ui.MakeText(shopLeft, "", 20, 110, 254, 46, 14, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);

            _ui.MakeText(shopLeft, "보유 유물 (클릭 시 판매)", 20, 164, 254, 24, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                ShopOwnedRelicSellBtns[r] = _ui.MakePixelControl(shopLeft, $"SellRelic_{r}", 20, 194 + r * 58, 254, 50, 15, 0, 2f);
            }
            ShopRerollBtn = _ui.MakePixelControl(shopLeft, "ShopReroll", 20, 504, 254, 72, 19, 0, 4f);
            ShopNextStageBtn = _ui.MakePixelControl(shopLeft, "ShopNext", 20, 592, 254, 84, 23, 0, 4f);
            ShopNextStageBtn.TitleTxt.text = "다음 스테이지 ▶";

            // Shop Tier 1: Relics (3) + Consumable (1)
            RectTransform tier1 = _ui.MakePixelPanel(shopRt, "ShopTier1", 350, 88, 1052, 356, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(tier1, "■ 유물 진열 (3칸) & 소비 아이템 (1칸)", 22, 14, 520, 28, 18, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _ui.MakeText(tier1, "동일 유물 중복 미등장  ·  구매 즉시 효과 적용", 540, 14, 490, 28, 15, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);
            for (int s = 0; s < 3; s++)
            {
                RectTransform card = _ui.MakePixelPanel(tier1, $"ShopRelic_{s}", 22 + s * 255, 52, 242, 284, MidnightPalette.PANEL_DEEP, MidnightPalette.CELL_AVAIL_BORDER, 3f);
                _shopRelicCardBorders[s] = card.Find("Border").GetComponent<Image>();
                _shopRelicTagTxts[s] = _ui.MakeText(card, "", 14, 12, 120, 24, 15, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
                _shopRelicPriceTxts[s] = _ui.MakeText(card, "", 134, 12, 94, 24, 17, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);
                _shopRelicNameTxts[s] = _ui.MakeText(card, "", 14, 44, 214, 32, 21, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
                _shopRelicDescTxts[s] = _ui.MakeText(card, "", 14, 84, 214, 126, 15, MidnightPalette.MUTED, TextAnchor.UpperLeft, false);
                ShopRelicBuyBtns[s] = _ui.MakePixelControl(card, $"BuyRelic_{s}", 14, 218, 214, 50, 17, 0, 3f);
            }
            RectTransform consCard = _ui.MakePixelPanel(tier1, "ShopCons", 22 + 3 * 255, 52, 242, 284, MidnightPalette.PANEL_DEEP, MidnightPalette.GOLD, 3f);
            _shopConsBorder = consCard.Find("Border").GetComponent<Image>();
            _ui.MakeText(consCard, "소비 아이템", 14, 12, 120, 24, 15, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            _shopConsPriceTxt = _ui.MakeText(consCard, "", 134, 12, 94, 24, 17, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);
            _shopConsNameTxt = _ui.MakeText(consCard, "", 14, 44, 214, 32, 21, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _shopConsDescTxt = _ui.MakeText(consCard, "", 14, 84, 214, 126, 15, MidnightPalette.MUTED, TextAnchor.UpperLeft, false);
            ShopConsBuyBtn = _ui.MakePixelControl(consCard, "BuyCons", 14, 218, 214, 50, 17, 0, 3f);

            // Shop Tier 2: Hand Upgrades (2) + Board Editing (3)
            RectTransform tier2 = _ui.MakePixelPanel(shopRt, "ShopTier2", 350, 460, 1052, 324, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(tier2, "■ 빙고판 성장 (족보 강화 2종) & 보드 편집 서비스 (3종)", 22, 14, 620, 28, 18, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _ui.MakeText(tier2, "편집 상품 클릭 시 내 보드 대상 지정 모달 오픈", 650, 14, 380, 28, 15, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);

            for (int u = 0; u < 2; u++)
            {
                RectTransform uCard = _ui.MakePixelPanel(tier2, $"UpgradeCard_{u}", 22 + u * 204, 52, 194, 252, MidnightPalette.PANEL_DEEP, MidnightPalette.CYAN, 3f);
                _shopUpgradeDescTxts[u] = _ui.MakeText(uCard, "", 12, 14, 170, 166, 15, MidnightPalette.INK, TextAnchor.UpperLeft, true);
                ShopUpgradeBtns[u] = _ui.MakePixelControl(uCard, $"BuyUp_{u}", 12, 188, 170, 50, 16, 0, 3f);
            }

            RectTransform repCard = _ui.MakePixelPanel(tier2, "ReplaceService", 430, 52, 194, 252, MidnightPalette.PANEL_DEEP, MidnightPalette.GOLD, 3f);
            _ui.MakeText(repCard, "족보 교체\n\n제시된 3개 후보 중 하나를 골라 원하는 칸의 족보 교체\n(특수 효과 유지)", 12, 14, 170, 166, 15, MidnightPalette.INK, TextAnchor.UpperLeft, false);
            ShopOpenReplaceBtn = _ui.MakePixelControl(repCard, "OpenReplace", 12, 188, 170, 50, 16, 0, 3f);

            RectTransform swapCard = _ui.MakePixelPanel(tier2, "SwapService", 634, 52, 194, 252, MidnightPalette.PANEL_DEEP, MidnightPalette.CELL_AVAIL_BORDER, 3f);
            _ui.MakeText(swapCard, "위치 교환 (상시)\n\n원하는 두 칸의 위치와 특수 효과를 통째로 맞교환\n(교차점 배치 전략)", 12, 14, 170, 166, 15, MidnightPalette.INK, TextAnchor.UpperLeft, false);
            ShopOpenSwapBtn = _ui.MakePixelControl(swapCard, "OpenSwap", 12, 188, 170, 50, 16, 0, 3f);

            RectTransform spCard = _ui.MakePixelPanel(tier2, "SpecialService", 838, 52, 194, 252, MidnightPalette.PANEL_DEEP, MidnightPalette.ROSE, 3f);
            _shopSpecialDescTxt = _ui.MakeText(spCard, "", 12, 14, 170, 166, 15, MidnightPalette.INK, TextAnchor.UpperLeft, false);
            ShopOpenSpecialBtn = _ui.MakePixelControl(spCard, "OpenSpecial", 12, 188, 170, 50, 16, 0, 3f);

            // ---------- 08 BOARD EDIT MODAL ----------
            RectTransform editRt = _ui.NewRect(_shakeRoot, "08_EditModal", 0, 0, WIDTH, HEIGHT);
            _editModal = editRt.gameObject;
            _ui.MakeImage(editRt, "Dim", 0, 0, WIDTH, HEIGHT, MidnightPalette.DIM_OVERLAY, true);
            RectTransform editBox = _ui.MakePixelPanel(editRt, "EditBox", 58, 62, 1324, 692, MidnightPalette.PANEL, MidnightPalette.GOLD, 6f);
            _ui.MakeText(editBox, "빙고판 편집소  ·  대상 칸을 클릭하세요 (취소 시 골드·상품 미소모)", 28, 18, 700, 32, 20, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            _editCrossHintTxt = _ui.MakeText(editBox, "", 28, 52, 720, 26, 15, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);

            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                float ex = 28 + (i % 4) * 184;
                float ey = 90 + (i / 4) * 144;
                EditBoardCells[i] = _ui.MakeBingoCell(editBox, $"EditCell_{i}", ex, ey, 172, 130);
            }

            RectTransform editRight = _ui.MakePixelPanel(editBox, "EditRight", 778, 22, 518, 646, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
            string[] editTabLabels = { "족보 교체", "위치 교환", "특수 칸 부여" };
            for (int m = 0; m < 3; m++)
            {
                EditModeTabBtns[m] = _ui.MakePixelControl(editRight, $"EditTab_{m}", 18 + m * 164, 18, 154, 46, 16, 0, 2f);
                EditModeTabBtns[m].TitleTxt.text = editTabLabels[m];
            }

            RectTransform candGroup = _ui.NewRect(editRight, "CandidateGroup", 18, 82, 482, 108);
            _editCandidateGroup = candGroup.gameObject;
            _ui.MakeText(candGroup, "교체할 족보 후보 선택 (야추 희귀 출현 ★)", 0, 0, 482, 26, 15, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            for (int k = 0; k < 3; k++)
            {
                EditCandidateBtns[k] = _ui.MakePixelControl(candGroup, $"Cand_{k}", k * 164, 34, 154, 66, 17, 0, 3f);
            }

            RectTransform cmpBox = _ui.MakePixelPanel(editRight, "CompareBox", 18, 206, 482, 240, MidnightPalette.PANEL, MidnightPalette.BORDER, 2f);
            _ui.MakeText(cmpBox, "변경 전 (BEFORE)", 18, 16, 190, 24, 14, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);
            _ui.MakeText(cmpBox, "변경 후 (AFTER)", 274, 16, 190, 24, 14, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);
            _editBeforeTitleTxt = _ui.MakeText(cmpBox, "", 18, 56, 190, 46, 23, MidnightPalette.INK, TextAnchor.MiddleCenter, true);
            _editBeforeDetailTxt = _ui.MakeText(cmpBox, "", 18, 108, 190, 96, 15, MidnightPalette.MUTED, TextAnchor.UpperCenter, true);
            _editArrowTxt = _ui.MakeText(cmpBox, "→", 210, 76, 62, 60, 34, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            _editAfterTitleTxt = _ui.MakeText(cmpBox, "", 274, 56, 190, 46, 23, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            _editAfterDetailTxt = _ui.MakeText(cmpBox, "", 274, 108, 190, 96, 15, MidnightPalette.CYAN, TextAnchor.UpperCenter, true);

            _editWarningTxt = _ui.MakeText(editRight, "", 18, 462, 482, 72, 15, MidnightPalette.ROSE, TextAnchor.MiddleLeft, true);
            EditCancelBtn = _ui.MakePixelControl(editRight, "EditCancel", 18, 554, 178, 72, 18, 0, 3f);
            EditCancelBtn.TitleTxt.text = "취소 (상점)";
            EditConfirmBtn = _ui.MakePixelControl(editRight, "EditConfirm", 212, 554, 288, 72, 20, 0, 4f);

            // ---------- 09 COLLECTION & SETTINGS MODAL ----------
            RectTransform infoRt = _ui.NewRect(_shakeRoot, "09_InfoModal", 0, 0, WIDTH, HEIGHT);
            _infoModal = infoRt.gameObject;
            _ui.MakeImage(infoRt, "Dim", 0, 0, WIDTH, HEIGHT, MidnightPalette.DIM_OVERLAY, true);
            RectTransform infoBox = _ui.MakePixelPanel(infoRt, "InfoBox", 74, 58, 1292, 696, MidnightPalette.PANEL, MidnightPalette.BORDER, 6f);
            string[] subTabs = { "유물 도감", "족보 & 점수 규칙", "환경 설정" };
            for (int t = 0; t < 3; t++)
            {
                InfoSubTabBtns[t] = _ui.MakePixelControl(infoBox, $"InfoTab_{t}", 26 + t * 224, 18, 212, 48, 18, 0, 3f);
                InfoSubTabBtns[t].TitleTxt.text = subTabs[t];
            }
            InfoCloseBtn = _ui.MakePixelControl(infoBox, "InfoClose", 1136, 18, 130, 48, 18, 0, 3f);
            InfoCloseBtn.TitleTxt.text = "닫기 ✕";
            _ui.MakeImage(infoBox, "InfoDiv", 26, 80, 1240, 2, MidnightPalette.BORDER);

            // Sub-view 0: Relics Collection
            RectTransform rGroup = _ui.NewRect(infoBox, "RelicsView", 26, 94, 1240, 580);
            _infoRelicsGroup = rGroup.gameObject;
            string[] catNames = { "전체", "주사위", "족보", "빙고", "규칙", "경제", "성장형" };
            for (int c = 0; c < 7; c++)
            {
                RelicCatFilterBtns[c] = _ui.MakePixelControl(rGroup, $"Cat_{c}", c * 114, 0, 104, 40, 15, 0, 2f);
                RelicCatFilterBtns[c].TitleTxt.text = catNames[c];
            }
            RelicPrevPageBtn = _ui.MakePixelControl(rGroup, "RPrev", 980, 0, 62, 40, 18, 0, 2f);
            RelicPrevPageBtn.TitleTxt.text = "◀";
            _relicPageTxt = _ui.MakeText(rGroup, "1 / 4", 1048, 0, 124, 40, 16, MidnightPalette.CYAN, TextAnchor.MiddleCenter, true);
            RelicNextPageBtn = _ui.MakePixelControl(rGroup, "RNext", 1178, 0, 62, 40, 18, 0, 2f);
            RelicNextPageBtn.TitleTxt.text = "▶";

            for (int i = 0; i < 8; i++)
            {
                float cx = (i % 4) * 314;
                float cy = 58 + (i / 4) * 260;
                RectTransform rc = _ui.MakePixelPanel(rGroup, $"ColRelic_{i}", cx, cy, 298, 242, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
                _colRelicBorders[i] = rc.Find("Border").GetComponent<Image>();
                _colRelicCodeTxts[i] = _ui.MakeText(rc, "", 16, 14, 266, 26, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
                _colRelicNameTxts[i] = _ui.MakeText(rc, "", 16, 48, 266, 36, 23, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
                _colRelicDescTxts[i] = _ui.MakeText(rc, "", 16, 94, 266, 132, 16, MidnightPalette.MUTED, TextAnchor.UpperLeft, false);
            }

            // Sub-view 1: Hands & Rules
            RectTransform hGroup = _ui.NewRect(infoBox, "HandsView", 26, 94, 1240, 580);
            _infoHandsGroup = hGroup.gameObject;
            for (int h = 0; h < 10; h++)
            {
                float hx = (h % 5) * 250;
                float hy = 12 + (h / 5) * 276;
                RectTransform hc = _ui.MakePixelPanel(hGroup, $"HandCard_{h}", hx, hy, 238, 256, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
                _colHandTitleTxts[h] = _ui.MakeText(hc, "", 14, 14, 210, 36, 20, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
                _colHandBodyTxts[h] = _ui.MakeText(hc, "", 14, 58, 210, 182, 15, MidnightPalette.INK, TextAnchor.UpperLeft, false);
            }

            // Sub-view 2: Settings
            RectTransform sGroup = _ui.NewRect(infoBox, "SettingsView", 26, 94, 1240, 580);
            _infoSettingsGroup = sGroup.gameObject;
            RectTransform sLeft = _ui.MakePixelPanel(sGroup, "SetLeft", 0, 14, 604, 540, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
            _ui.MakeText(sLeft, "■ 주사위 물리 & 게임 진행 설정", 24, 22, 556, 32, 20, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            OptRollModeBtn = MakeSettingRow(sLeft, "기본 주사위 굴림 모드 (수동 / 자동 / 빠른)", 90);
            OptSensorBtn = MakeSettingRow(sLeft, "모바일 가속도 센서 흔들기 입력", 190);
            OptAnimSpeedBtn = MakeSettingRow(sLeft, "빙고 줄 정산 연출 속도", 290);

            RectTransform sRight = _ui.MakePixelPanel(sGroup, "SetRight", 636, 14, 604, 540, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 3f);
            _ui.MakeText(sRight, "■ 미드나잇 CRT 화면 & 사운드 설정", 24, 22, 556, 32, 20, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            OptCrtBtn = MakeSettingRow(sRight, "CRT 스캔라인 & 비네팅 필터", 90);
            OptShakeBtn = MakeSettingRow(sRight, "빙고 정산 타격감 화면 흔들림", 190);
            OptSfxBtn = MakeSettingRow(sRight, "레트로 8비트 효과음 (SFX)", 290);
            _ui.MakeText(sRight, "※ 모든 칸 상태는 색상 외에 체크(✓), 잠금(🔒), 고정 태그로 함께 구분됩니다 (§15.1).",
                24, 418, 556, 80, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, false);

            // ---------- 10 RUN RESULT ----------
            RectTransform resRt = _ui.NewRect(_shakeRoot, "10_RunResult", 0, 0, WIDTH, HEIGHT);
            _resultRoot = resRt.gameObject;
            RectTransform resLeft = _ui.MakePixelPanel(resRt, "ResLeft", 38, 88, 762, 696, MidnightPalette.PANEL, MidnightPalette.CYAN, 5f);
            _resMainBorder = resLeft.Find("Border").GetComponent<Image>();

            RectTransform resBanner = _ui.MakePixelPanel(resLeft, "ResBanner", 24, 22, 714, 118, MidnightPalette.CYAN_BG, MidnightPalette.CYAN, 3f);
            _resBannerBorder = resBanner.Find("Border").GetComponent<Image>();
            _resBannerFace = resBanner.Find("Border/Face").GetComponent<Image>();
            _resSubBannerTxt = _ui.MakeText(resBanner, "", 24, 16, 420, 26, 16, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _resTitleTxt = _ui.MakeText(resBanner, "", 24, 44, 420, 58, 42, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            _resStageReachedTxt = _ui.MakeText(resBanner, "", 430, 28, 260, 64, 22, MidnightPalette.GOLD, TextAnchor.MiddleRight, true);

            RectTransform st1 = _ui.MakePixelPanel(resLeft, "ResStat1", 24, 160, 226, 108, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _ui.MakeText(st1, "최고 스테이지 점수", 14, 12, 198, 24, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _resBestScoreTxt = _ui.MakeText(st1, "0", 14, 42, 198, 52, 34, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);

            RectTransform st2 = _ui.MakePixelPanel(resLeft, "ResStat2", 268, 160, 226, 108, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _ui.MakeText(st2, "누적 완성 빙고", 14, 12, 198, 24, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _resTotalBingoTxt = _ui.MakeText(st2, "0 줄", 14, 42, 198, 52, 34, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);

            RectTransform st3 = _ui.MakePixelPanel(resLeft, "ResStat3", 512, 160, 226, 108, MidnightPalette.PANEL_DEEP, MidnightPalette.BORDER, 2f);
            _ui.MakeText(st3, "세트 · 누적 난이도", 14, 12, 198, 24, 15, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            _resSetStakeTxt = _ui.MakeText(st3, "", 14, 42, 198, 52, 20, MidnightPalette.INK, TextAnchor.MiddleLeft, true);

            _ui.MakeText(resLeft, "최종 장착 유물 조합", 24, 290, 300, 26, 16, MidnightPalette.MUTED, TextAnchor.MiddleLeft, true);
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                RectTransform rChip = _ui.MakePixelPanel(resLeft, $"ResRelic_{r}", 24 + r * 145, 324, 134, 74, MidnightPalette.CELL_AVAIL, MidnightPalette.CELL_AVAIL_BORDER, 2f);
                _resRelicNames[r] = _ui.MakeText(rChip, "—", 6, 6, 122, 62, 15, MidnightPalette.INK, TextAnchor.MiddleCenter, true);
            }

            RectTransform unlockBanner = _ui.MakePixelPanel(resLeft, "UnlockBanner", 24, 424, 714, 118, MidnightPalette.PANEL_DEEP, MidnightPalette.GOLD, 3f);
            _ui.MakeText(unlockBanner, "★ RUN 기록 & 해금 리포트", 20, 14, 674, 26, 16, MidnightPalette.GOLD, TextAnchor.MiddleLeft, true);
            _resUnlockTxt = _ui.MakeText(unlockBanner, "", 20, 46, 674, 58, 19, MidnightPalette.INK, TextAnchor.MiddleLeft, true);

            ResultNewRunBtn = _ui.MakePixelControl(resLeft, "ResNewRun", 24, 576, 350, 90, 24, 0, 4f);
            ResultNewRunBtn.TitleTxt.text = "새 RUN 시작 ▶";
            ResultMenuBtn = _ui.MakePixelControl(resLeft, "ResMenu", 392, 576, 346, 90, 22, 0, 4f);
            ResultMenuBtn.TitleTxt.text = "메인 메뉴로";

            RectTransform resRight = _ui.MakePixelPanel(resRt, "ResRight", 818, 88, 584, 696, MidnightPalette.PANEL, MidnightPalette.BORDER, 5f);
            _ui.MakeText(resRight, "■ 최종 완성 빙고판 빌드", 24, 18, 320, 32, 20, MidnightPalette.CYAN, TextAnchor.MiddleLeft, true);
            _resEditCountTxt = _ui.MakeText(resRight, "", 350, 18, 210, 32, 16, MidnightPalette.MUTED, TextAnchor.MiddleRight, true);
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                float rx = 22 + (i % 4) * 138;
                float ry = 68 + (i / 4) * 140;
                _resBoardCells[i] = _ui.MakeBingoCell(resRight, $"ResCell_{i}", rx, ry, 128, 126);
                _resBoardCells[i].Control.Btn.interactable = false;
            }
            _resMostHandTxt = _ui.MakeText(resRight, "", 24, 636, 536, 38, 17, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);

            // ---------- FLOATING POPUP LAYER & TOAST ----------
            _popupLayer = _ui.NewRect(_shakeRoot, "FloatingPopups", 0, 0, WIDTH, HEIGHT);
            RectTransform toastRt = _ui.MakePixelPanel(_shakeRoot, "ToastBanner", 370, 78, 700, 46, MidnightPalette.PANEL, MidnightPalette.GOLD, 4f);
            _toastObj = toastRt.gameObject;
            _toastBorder = toastRt.Find("Border").GetComponent<Image>();
            _toastTxt = _ui.MakeText(toastRt, "", 16, 0, 668, 46, 17, MidnightPalette.GOLD, TextAnchor.MiddleCenter, true);
            _toastObj.SetActive(false);

            // ---------- CRT SCANLINE OVERLAY (TOPMOST, NO RAYCAST) ----------
            var crtRt = new GameObject("CRT Scanlines Overlay", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            crtRt.SetParent(canvasObj.transform, false);
            DiceBingoUiBuilder.StretchFull(crtRt);
            _crtOverlayImg = crtRt.GetComponent<RawImage>();
            _crtOverlayImg.texture = kit.CrtTex;
            _crtOverlayImg.raycastTarget = false;

            FitScreen();
        }

        private PixelControl MakeSettingRow(Transform parent, string label, float y)
        {
            _ui.MakeText(parent, label, 24, y, 360, 64, 17, MidnightPalette.INK, TextAnchor.MiddleLeft, true);
            return _ui.MakePixelControl(parent, "OptBtn", 396, y + 4, 184, 56, 18, 0, 3f);
        }

        private void BuildDiagonalMarkers(Transform parent)
        {
            for (int diag = 0; diag < 2; diag++)
            {
                int line = 8 + diag;
                int[] cells = DiceBingoGame.GetLineCells(line);
                for (int m = 0; m < 3; m++)
                {
                    Vector2 c1 = GetBoardCellCenter(cells[m]);
                    Vector2 c2 = GetBoardCellCenter(cells[m + 1]);
                    Vector2 mid = (c1 + c2) * 0.5f;
                    Vector2 dir = c2 - c1;
                    Image mark = _ui.MakeImage(parent, $"DiagMark_{diag}_{m}", mid.x - 14f, mid.y - 4f, 28f, 8f, MidnightPalette.GOLD);
                    mark.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    mark.rectTransform.anchoredPosition = new Vector2(mid.x, -mid.y);
                    mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg);
                    mark.enabled = false;
                    _diagLineMarks[diag, m] = mark;
                }
            }
        }

        private static Vector2 GetBoardCellTopLeft(int cell) =>
            new(BOARD_X + (cell % 4) * CELL_STEP_X, BOARD_Y + (cell / 4) * CELL_STEP_Y);

        public static Vector2 GetBoardCellCenter(int cell) =>
            GetBoardCellTopLeft(cell) + new Vector2(CELL_W * 0.5f, CELL_H * 0.5f);

        public void FitScreen()
        {
            Rect safeArea = Screen.safeArea;
            Vector2Int size = new(Screen.width, Screen.height);
            if (_screenSize == size && _safeArea == safeArea) return;

            _safeArea = safeArea;
            _screenSize = size;
            _canvas.scaleFactor = Mathf.Max(0.01f, Mathf.Min(safeArea.width / WIDTH, safeArea.height / HEIGHT));
            Vector2 center = new(safeArea.center.x / Mathf.Max(1, size.x), safeArea.center.y / Mathf.Max(1, size.y));
            _safeRoot.anchorMin = center;
            _safeRoot.anchorMax = center;
            _safeRoot.anchoredPosition = Vector2.zero;
        }

        public void BindCup(Action<PointerEventData> press, Action<PointerEventData> drag, Action<PointerEventData> release)
        {
            BindCupEvent(EventTriggerType.PointerDown, press);
            BindCupEvent(EventTriggerType.Drag, drag);
            BindCupEvent(EventTriggerType.PointerUp, release);
            BindCupEvent(EventTriggerType.EndDrag, release);
        }

        private void BindCupEvent(EventTriggerType type, Action<PointerEventData> callback)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(data => callback((PointerEventData)data));
            _cupEvents.triggers.Add(entry);
        }

        public Vector2 GetTablePoint(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rollViewRect, data.position, data.pressEventCamera, out Vector2 local);
            return Rect.PointToNormalized(_rollViewRect.rect, local);
        }

        public float GetDragDistance(PointerEventData data) => data.delta.magnitude / _canvas.scaleFactor;

        public void ShowToast(string message, Color? accent = null)
        {
            if (string.IsNullOrEmpty(message)) return;
            Color col = accent ?? MidnightPalette.GOLD;
            _toastBorder.color = col;
            _toastTxt.color = col;
            _toastTxt.text = message;
            _toastObj.SetActive(true);
            _toastTimer = 2.15f;
        }

        public void SetAnimatedScoreOverride(int? score) => _animatedScoreOverride = score;

        public void BumpCell(int cellIndex)
        {
            if (cellIndex is >= 0 and < DiceBingoGame.CELL_COUNT)
            {
                _cellBumpTimers[cellIndex] = 0.26f;
            }
        }

        public void SpawnCellPopup(int cellIndex, string text, Color bg, Color fg)
        {
            Vector2 pos = cellIndex is >= 0 and < DiceBingoGame.CELL_COUNT
                ? GetBoardCellCenter(cellIndex) + new Vector2(0f, -24f)
                : new Vector2(720f, 340f);
            _ui.SpawnFloatingPopup(_popupLayer, pos, text, bg, fg);
        }

        public void TriggerScreenShake(float strength, bool enabled)
        {
            if (!enabled) return;
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
            _shakeTimer = 0.20f;
        }

        public void TickAnimations(float unscaledTime, float unscaledDelta, bool crtEnabled)
        {
            // Scrolling Balatro-style Midnight Vortex UV
            if (_vortexBgImg != null)
            {
                float u = Mathf.Floor(unscaledTime * 12f) / 12f * 0.014f;
                float v = Mathf.Floor(unscaledTime * 12f) / 12f * 0.009f;
                _vortexBgImg.uvRect = new Rect(u, v, 1.5f, 1.5f);
            }
            if (_crtOverlayImg != null && _crtOverlayImg.enabled != crtEnabled)
            {
                _crtOverlayImg.enabled = crtEnabled;
            }

            // Stepped pixel idle float on Main Menu logo & Relics
            float stepT = Mathf.Floor(unscaledTime * 8f) / 8f;
            if (_menuRoot.activeSelf)
            {
                float logoTilt = Mathf.Sin(stepT * 1.9f) * 1.6f;
                float logoBob = Mathf.Round(Mathf.Sin(stepT * 2.2f) * 4f);
                _menuLogoCard.localRotation = Quaternion.Euler(0f, 0f, logoTilt);
                _menuLogoCard.anchoredPosition = new Vector2(436f, -206f + logoBob);
                _menuFloatDie.Control.RectTrans.anchoredPosition = new Vector2(306f, -248f + Mathf.Round(Mathf.Sin(stepT * 2.5f + 1.1f) * 5f));
                _menuFloatTile.anchoredPosition = new Vector2(1030f, -248f + Mathf.Round(Mathf.Sin(stepT * 2.5f + 2.4f) * 5f));
            }

            if (_inGameRoot.activeSelf)
            {
                for (int r = 0; r < IgRelicSlots.Length; r++)
                {
                    PixelControl slot = IgRelicSlots[r];
                    float bob = slot.Btn.interactable ? Mathf.Round(Mathf.Sin(stepT * 2.4f + r * 0.9f) * 2.5f) : 0f;
                    slot.RectTrans.anchoredPosition = slot.BaseAnchoredPos + new Vector2(0f, bob);
                }

                // Blinking dashed gold line frames for upcoming Bingo
                float blinkAlpha = (((int)(unscaledTime * 3.5f) & 1) == 0) ? 1f : 0.45f;
                UpdateBlinkingAlpha(_rowLineFrames, blinkAlpha);
                UpdateBlinkingAlpha(_colLineFrames, blinkAlpha);

                // Cell bump spring
                for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
                {
                    if (_cellBumpTimers[i] > 0f)
                    {
                        _cellBumpTimers[i] = Mathf.Max(0f, _cellBumpTimers[i] - unscaledDelta);
                        float p = 1f - (_cellBumpTimers[i] / 0.26f);
                        float sc = p < 0.45f ? Mathf.Lerp(1f, 1.13f, p / 0.45f) : Mathf.Lerp(1.13f, 1f, (p - 0.45f) / 0.55f);
                        float rot = p < 0.5f ? -2.2f * (1f - p) : 0f;
                        IgCells[i].Control.RectTrans.localScale = Vector3.one * sc;
                        IgCells[i].Control.RectTrans.localRotation = Quaternion.Euler(0f, 0f, rot);
                    }
                    else
                    {
                        IgCells[i].Control.RectTrans.localScale = Vector3.one;
                        IgCells[i].Control.RectTrans.localRotation = Quaternion.identity;
                    }
                }
            }

            // Screen shake
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - unscaledDelta);
                float ox = Mathf.Round(UnityEngine.Random.Range(-1f, 1f) * _shakeStrength);
                float oy = Mathf.Round(UnityEngine.Random.Range(-1f, 1f) * _shakeStrength);
                _shakeRoot.anchoredPosition = new Vector2(ox, oy);
                if (_shakeTimer <= 0f)
                {
                    _shakeStrength = 0f;
                    _shakeRoot.anchoredPosition = Vector2.zero;
                }
            }

            // Toast timer
            if (_toastTimer > 0f)
            {
                _toastTimer -= unscaledDelta;
                if (_toastTimer <= 0f)
                {
                    _toastObj.SetActive(false);
                }
            }

            _ui.TickPopups(unscaledDelta);
        }

        private static void UpdateBlinkingAlpha(Image[] frames, float blinkAlpha)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                if (!frames[i].enabled) continue;
                Color c = frames[i].color;
                // Only blink Gold upcoming lines; keep Cyan completed lines solid
                bool isGold = Mathf.Abs(c.r - MidnightPalette.GOLD.r) < 0.05f && Mathf.Abs(c.g - MidnightPalette.GOLD.g) < 0.05f;
                c.a = isGold ? blinkAlpha : 0.92f;
                frames[i].color = c;
            }
        }

        public void ShowRollStatus(string title, string status, float progress, bool canQuickThrow)
        {
            _rollTitleTxt.text = title;
            _rollStatusTxt.text = status;
            _shakeProgressFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 814f * Mathf.Clamp01(progress));
            QuickThrowBtn.SetActive(canQuickThrow);
        }

        // ---------- MASTER DRAW ----------
        public void Draw(DiceBingoGame game, APP_SCREEN screen, MODAL_STATE modal,
            int pickedSetIdx, int pickedStakeIdx, int? selectedCell, string pendingTargetPrompt,
            EditModalState editState, InfoModalState infoState, ViewOptionsState opts, bool busy)
        {
            _headerObj.SetActive(screen != APP_SCREEN.MAIN_MENU);
            _menuRoot.SetActive(screen == APP_SCREEN.MAIN_MENU);
            _setSelectRoot.SetActive(screen == APP_SCREEN.SET_SELECT);
            _chapterRoot.SetActive(screen == APP_SCREEN.CHAPTER_SELECT);
            _inGameRoot.SetActive(screen == APP_SCREEN.IN_GAME);
            _shopRoot.SetActive(screen == APP_SCREEN.SHOP);
            _resultRoot.SetActive(screen == APP_SCREEN.RUN_RESULT);

            _chapBoardModal.SetActive(modal == MODAL_STATE.CHAPTER_BOARD);
            _rollModal.SetActive(modal == MODAL_STATE.ROLL_TABLE);
            _cashOutModal.SetActive(modal == MODAL_STATE.CASH_OUT);
            _boardEditModalSet(modal == MODAL_STATE.BOARD_EDIT);
            _infoModal.SetActive(modal is MODAL_STATE.COLLECTION or MODAL_STATE.SETTINGS);

            if (screen != APP_SCREEN.MAIN_MENU)
            {
                DrawHeader(game, screen, opts);
            }

            switch (screen)
            {
                case APP_SCREEN.MAIN_MENU:
                    DrawMainMenu(game);
                    break;
                case APP_SCREEN.SET_SELECT:
                    DrawSetSelect(pickedSetIdx, pickedStakeIdx);
                    break;
                case APP_SCREEN.CHAPTER_SELECT:
                    DrawChapterSelect(game);
                    break;
                case APP_SCREEN.IN_GAME:
                    DrawInGame(game, selectedCell, pendingTargetPrompt, busy);
                    break;
                case APP_SCREEN.SHOP:
                    DrawShop(game);
                    break;
                case APP_SCREEN.RUN_RESULT:
                    DrawRunResult(game);
                    break;
            }

            if (modal == MODAL_STATE.CHAPTER_BOARD) DrawChapterBoardModal(game);
            if (modal == MODAL_STATE.ROLL_TABLE) DrawRollHeldTray(game);
            if (modal == MODAL_STATE.CASH_OUT) DrawCashOutModal(game);
            if (modal == MODAL_STATE.BOARD_EDIT) DrawBoardEditModal(game, editState);
            if (modal is MODAL_STATE.COLLECTION or MODAL_STATE.SETTINGS) DrawInfoModal(game, infoState, opts);
        }

        private void _boardEditModalSet(bool active)
        {
            if (_editModal.activeSelf != active) _editModal.SetActive(active);
        }

        private void DrawHeader(DiceBingoGame game, APP_SCREEN screen, ViewOptionsState opts)
        {
            _headerGoldTxt.text = $"● {game.Gold} G";
            DiceBingoUiBuilder.Paint(HeaderCollectionBtn, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.PANEL, MidnightPalette.INK);
            DiceBingoUiBuilder.Paint(HeaderSettingsBtn, MidnightPalette.BORDER, MidnightPalette.PANEL, MidnightPalette.INK);

            switch (screen)
            {
                case APP_SCREEN.SET_SELECT:
                    _headerSubTxt.text = "새 RUN 준비  ·  주사위 세트 및 누적 난이도 선택";
                    HeaderContextBtn.SetActive(false);
                    break;
                case APP_SCREEN.CHAPTER_SELECT:
                    _headerSubTxt.text = $"챕터 0{game.ChapterIndex + 1} 안내  ·  {game.ActiveSet.NameKo}  ·  {game.ActiveStake.NameKo}";
                    HeaderContextBtn.SetActive(true);
                    HeaderContextBtn.TitleTxt.text = "내 빙고판 확인";
                    DiceBingoUiBuilder.Paint(HeaderContextBtn, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.CELL_AVAIL, MidnightPalette.INK);
                    break;
                case APP_SCREEN.IN_GAME:
                    _headerSubTxt.text = $"CH.0{game.ChapterIndex + 1} / ST.0{game.StageInChapter + 1} {(game.IsBossStage ? "[보스]" : "")}  ·  {game.ActiveSet.NameKo}  ·  {game.ActiveStake.NameKo}";
                    HeaderContextBtn.SetActive(true);
                    string modeKo = opts.RollMode switch { ROLL_MODE.MANUAL => "수동", ROLL_MODE.AUTO => "자동", _ => "빠른" };
                    HeaderContextBtn.TitleTxt.text = $"굴림 모드 · {modeKo}";
                    DiceBingoUiBuilder.Paint(HeaderContextBtn, MidnightPalette.BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK);
                    break;
                case APP_SCREEN.SHOP:
                    _headerSubTxt.text = $"상점 & 빙고판 편집소  ·  다음: ST.0{Mathf.Min(9, game.Stage + 2)}";
                    HeaderContextBtn.SetActive(game.FreeEditVouchers > 0 || game.FreeRelicVouchers > 0);
                    HeaderContextBtn.TitleTxt.text = $"티켓 보유 ({game.FreeRelicVouchers + game.FreeEditVouchers})";
                    DiceBingoUiBuilder.Paint(HeaderContextBtn, MidnightPalette.CYAN, MidnightPalette.CYAN_BG, MidnightPalette.CYAN);
                    break;
                default:
                    _headerSubTxt.text = "RUN 결과 리포트";
                    HeaderContextBtn.SetActive(false);
                    break;
            }
        }

        private void DrawMainMenu(DiceBingoGame game)
        {
            _menuHighScoreTxt.text = $"최고 점수  {game.BestProfileScore:N0}";
            _menuCollectionTxt.text = $"유물 도감  {game.DiscoveredRelicCount} / {DiceBingoCatalog.RELICS.Length}";

            DiceBingoUiBuilder.Paint(MenuNewGameBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK, MidnightPalette.GOLD_INK);
            DiceBingoUiBuilder.Paint(MenuCollectionBtn, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.PANEL, MidnightPalette.INK, MidnightPalette.MUTED);
            DiceBingoUiBuilder.Paint(MenuSettingsBtn, MidnightPalette.BORDER, MidnightPalette.PANEL, MidnightPalette.INK, MidnightPalette.MUTED);

            MenuContinueBtn.Btn.interactable = game.HasActiveRun;
            if (game.HasActiveRun)
            {
                MenuContinueBtn.TitleTxt.text = "이어하기 (RUN 진행 중)";
                MenuContinueBtn.SubTxt.text = $"CH.0{game.ChapterIndex + 1} / ST.0{game.StageInChapter + 1} · {game.ActiveSet.NameKo} · {game.Gold}G";
                DiceBingoUiBuilder.Paint(MenuContinueBtn, MidnightPalette.CYAN, MidnightPalette.CYAN_BG, MidnightPalette.CYAN, MidnightPalette.INK);
            }
            else
            {
                MenuContinueBtn.TitleTxt.text = "이어하기";
                MenuContinueBtn.SubTxt.text = "진행 중인 RUN 데이터가 없습니다";
                DiceBingoUiBuilder.Paint(MenuContinueBtn, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.MUTED, MidnightPalette.MUTED);
            }
        }

        private void DrawSetSelect(int setIdx, int stakeIdx)
        {
            DiceSetDef s = DiceBingoCatalog.SETS[setIdx];
            StakeDef st = DiceBingoCatalog.STAKES[stakeIdx];

            for (int i = 0; i < 6; i++)
            {
                bool active = i == setIdx;
                SetQuickTabs[i].TitleTxt.text = DiceBingoCatalog.SETS[i].NameKo.Replace(" 세트", "");
                DiceBingoUiBuilder.Paint(SetQuickTabs[i],
                    active ? MidnightPalette.GOLD : MidnightPalette.BORDER,
                    active ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL_DEEP,
                    active ? MidnightPalette.GOLD : MidnightPalette.INK);
            }

            DiceBingoUiBuilder.Paint(SetPrevBtn, MidnightPalette.BORDER, MidnightPalette.PANEL, MidnightPalette.INK);
            DiceBingoUiBuilder.Paint(SetNextBtn, MidnightPalette.BORDER, MidnightPalette.PANEL, MidnightPalette.INK);

            _setCupPreviewImg.color = s.CupColor;
            int[] sampleFaces = { 6, 5, 1 };
            for (int d = 0; d < 3; d++)
            {
                DiceBingoUiBuilder.PaintDie(_setPreviewDice[d], sampleFaces[d], s.DieColor, s.PipColor, MidnightPalette.SHADOW);
            }

            _setCodeTxt.text = $"{s.Code}  ·  {s.ColorKo}";
            _setStatusTxt.text = "✓ 선택 가능";
            _setNameTxt.text = s.NameKo;
            _setTurnsTxt.text = $"스테이지 턴  {s.BaseTurns}회";
            _setRerollsTxt.text = $"턴당 재굴림  {s.BaseRerolls}회";
            _setRuleTxt.text = s.RuleKo;

            _setBoardDistTxt.text = stakeIdx >= 4
                ? "플래티넘+ 적용:\n쉬움 4칸 · 보통 6칸 · 어려움 6칸"
                : "클래식 생성:\n쉬움 6칸 · 보통 6칸 · 어려움 4칸";
            _setStakeSummaryTxt.text = $"[{st.NameKo} 난이도]\n{st.DescKo}";
            DiceBingoUiBuilder.Paint(StartRunBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);

            _stakeHeaderRuleTxt.text = $"현재 적용: [{st.NameKo}] — {st.DescKo}";
            _stakeHeaderRuleTxt.color = st.Color;
            for (int i = 0; i < 7; i++)
            {
                StakeDef item = DiceBingoCatalog.STAKES[i];
                bool selected = i == stakeIdx;
                bool included = i <= stakeIdx;
                StakeBtns[i].TitleTxt.text = i == 0 ? "기본" : $"★ {item.NameKo}";
                StakeBtns[i].SubTxt.text = included ? (selected ? "선택됨" : "누적 포함") : "미적용";
                DiceBingoUiBuilder.Paint(StakeBtns[i],
                    selected ? item.Color : (included ? MidnightPalette.CELL_AVAIL_BORDER : MidnightPalette.BORDER),
                    selected ? MidnightPalette.CELL_AVAIL : (included ? MidnightPalette.PANEL : MidnightPalette.PANEL_DEEP),
                    selected ? item.Color : (included ? MidnightPalette.INK : MidnightPalette.MUTED),
                    included ? MidnightPalette.INK : MidnightPalette.MUTED);
            }
        }

        private void DrawChapterSelect(DiceBingoGame game)
        {
            int chapBase = game.ChapterIndex * 3;
            int curInChap = game.StageInChapter;
            BossDef boss = DiceBingoCatalog.GetBoss(game.CurrentChapterBoss);

            for (int c = 0; c < 3; c++)
            {
                int stageIdx = chapBase + c;
                bool isCurrent = c == curInChap;
                bool isPast = c < curInChap;
                bool isBoss = c == 2;

                _chapStatusTxts[c].text = isCurrent ? "▶ 현재 스테이지" : (isPast ? "✓ 통과 완료" : "대기 중");
                _chapStatusTxts[c].color = isCurrent ? MidnightPalette.GOLD : (isPast ? MidnightPalette.CYAN : MidnightPalette.MUTED);
                _chapStageTxts[c].text = isBoss ? $"ST.0{stageIdx + 1} / 필수 보스" : $"ST.0{stageIdx + 1} / {(c == 0 ? "일반" : "상급 일반")}";
                _chapTargetTxts[c].text = game.ComputeStageTarget(stageIdx).ToString("N0");

                int baseClearG = game.SetIndex == 4 ? 4 : 5;
                int maxTurnG = game.StakeIndex >= 2 ? 2 : 3;
                _chapRewardTxts[c].text = isBoss
                    ? $"보스 클리어 보상: +{baseClearG + 3}G (보스 +3G 포함)\n남은 턴 보너스: +1G/턴 (최대 {maxTurnG}G)"
                    : $"클리어 보상: +{baseClearG}G & 상점 방문\n남은 턴 보너스: +1G/턴 (최대 {maxTurnG}G)";

                _chapCardBorders[c].color = isCurrent ? MidnightPalette.GOLD : (isBoss ? MidnightPalette.ROSE : MidnightPalette.BORDER);
                _chapCardFaces[c].color = isBoss ? MidnightPalette.ROSE_BG : (isCurrent ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL);

                ChapChallengeBtns[c].Btn.interactable = isCurrent;
                DiceBingoUiBuilder.Paint(ChapChallengeBtns[c],
                    isCurrent ? Color.white : MidnightPalette.BORDER,
                    isCurrent ? MidnightPalette.GOLD : MidnightPalette.CELL_IDLE,
                    isCurrent ? MidnightPalette.GOLD_INK : MidnightPalette.MUTED);

                if (!isBoss)
                {
                    SKIP_REWARD sk = game.GetStageSkipReward(stageIdx);
                    SkipRewardDef skDef = DiceBingoCatalog.GetSkip(sk);
                    _chapSkipTitleTxts[c].text = $"스킵 보상 [{skDef.Code} {skDef.NameKo}]";
                    _chapSkipDescTxts[c].text = skDef.DescKo + "\n(스킵 시 골드·상점 생략)";
                    ChapSkipBtns[c].Btn.interactable = isCurrent;
                    DiceBingoUiBuilder.Paint(ChapSkipBtns[c],
                        isCurrent ? MidnightPalette.CYAN : MidnightPalette.BORDER,
                        isCurrent ? MidnightPalette.CYAN_BG : MidnightPalette.PANEL_DEEP,
                        isCurrent ? MidnightPalette.CYAN : MidnightPalette.MUTED);
                }
            }

            _chapBossNameTxt.text = $"⚠ [{boss.Code}] {boss.NameKo}";
            _chapBossRuleTxt.text = boss.DescKo + "\n\n※ 보스 스테이지는 스킵할 수 없습니다.";
        }

        private void DrawChapterBoardModal(DiceBingoGame game)
        {
            DiceBingoUiBuilder.Paint(ChapBoardCloseBtn, MidnightPalette.BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK);
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                DrawStaticBoardCell(_chapPreviewCells[i], game.GetHand(i, true), game.GetHandLevel(game.GetHand(i, true)),
                    game.GetSpecial(i, true), DiceBingoGame.IsDiagonalCell(i), false, false);
            }
            BossDef boss = DiceBingoCatalog.GetBoss(game.CurrentChapterBoss);
            _chapPreviewBossHintTxt.text = $"이번 챕터 보스 [{boss.NameKo}]: {boss.DescKo}";
        }

        private void DrawInGame(DiceBingoGame game, int? selectedCell, string pendingTargetPrompt, bool busy)
        {
            bool interactive = !busy && game.Status == STAGE_STATUS.PLAYING;
            bool targetingDie = !string.IsNullOrEmpty(pendingTargetPrompt);
            CellPreview preview = default;
            bool hasPreview = selectedCell.HasValue && game.TryPreview(selectedCell.Value, out preview);
            bool hasChance = game.TryPreview(DiceBingoGame.CHANCE, out CellPreview chancePreview);

            int shownScore = _animatedScoreOverride ?? game.StageScore;
            _igScoreTxt.text = shownScore.ToString("N0");
            _igTargetTxt.text = game.Target.ToString("N0");
            _igProgressFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 232f * Mathf.Clamp01((float)shownScore / Mathf.Max(1, game.Target)));
            _igTurnsTxt.text = $"{game.TurnsLeft} / {game.MaxTurns}";
            _igBingoCountTxt.text = $"{game.CompletedLineCount} 줄";

            // Left Bottom Notice / Boss / Buff Box
            if (targetingDie)
            {
                _igNoticeBorder.color = MidnightPalette.ROSE;
                _igNoticeTitleTxt.color = MidnightPalette.ROSE;
                _igNoticeTitleTxt.text = "▶ 대상 주사위 선택";
                _igNoticeBodyTxt.text = pendingTargetPrompt + "\n(같은 슬롯을 다시 누르면 취소)";
            }
            else if (game.IsBossStage)
            {
                BossDef boss = DiceBingoCatalog.GetBoss(game.ActiveBoss);
                _igNoticeBorder.color = MidnightPalette.ROSE;
                _igNoticeTitleTxt.color = MidnightPalette.ROSE;
                _igNoticeTitleTxt.text = $"⚠ 보스: {boss.NameKo}";
                _igNoticeBodyTxt.text = boss.DescKo;
            }
            else if (game.TurnBonusBase > 0 || game.TurnBonusMult > 0)
            {
                _igNoticeBorder.color = MidnightPalette.GOLD;
                _igNoticeTitleTxt.color = MidnightPalette.GOLD;
                _igNoticeTitleTxt.text = "★ 이번 턴 버프 활성";
                _igNoticeBodyTxt.text = $"추가 기본 점수 +{game.TurnBonusBase}\n추가 족보 배율 +{game.TurnBonusMult}";
            }
            else
            {
                _igNoticeBorder.color = MidnightPalette.BORDER;
                _igNoticeTitleTxt.color = MidnightPalette.CYAN;
                _igNoticeTitleTxt.text = "v0.4 빙고 정산 규칙";
                _igNoticeBodyTxt.text = "빙고 한 줄을 완성할 때마다 그 줄 네 칸에 기록된 점수를 한 번씩 더 받습니다.";
            }

            // 4x4 Bingo Cells (strictly v0.4 display rule: hand name + single score!)
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                BingoCellWidget w = IgCells[i];
                HAND hand = game.GetHand(i);
                HandDef hDef = DiceBingoCatalog.GetHand(hand);
                int lv = game.GetHandLevel(hand);
                SPECIAL_CELL sp = game.GetSpecial(i);
                bool activated = game.IsCellActivated(i);
                bool sealedCell = game.IsCellSealed(i);
                bool avail = game.TryPreview(i, out CellPreview cellPrev);
                bool isSel = hasPreview && selectedCell == i;

                w.Control.Btn.interactable = interactive && !targetingDie && avail;
                w.Control.TitleTxt.text = lv > 1 ? $"{hDef.ShortKo} L{lv}" : hDef.ShortKo;

                if (sp != SPECIAL_CELL.NONE && !isSel)
                {
                    SpecialCellDef spDef = DiceBingoCatalog.GetSpecial(sp);
                    w.BadgeObj.SetActive(true);
                    w.BadgeImg.color = spDef.BadgeColor;
                    w.BadgeTxt.text = spDef.BadgeKo;
                    w.BadgeTxt.color = spDef.BadgeColor == MidnightPalette.GOLD ? MidnightPalette.GOLD_INK : Color.white;
                }
                else
                {
                    w.BadgeObj.SetActive(false);
                }

                if (isSel)
                {
                    w.CornerTxt.text = "▶";
                    w.CornerTxt.color = MidnightPalette.GOLD_INK;
                    w.Control.SubTxt.text = cellPrev.GainedScore.ToString("N0");
                    DiceBingoUiBuilder.Paint(w.Control, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK, MidnightPalette.GOLD_INK);
                }
                else if (activated)
                {
                    w.CornerTxt.text = "✓";
                    w.CornerTxt.color = MidnightPalette.CYAN;
                    w.Control.SubTxt.text = game.GetCellScore(i).ToString("N0");
                    DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.CYAN, MidnightPalette.CYAN_BG, MidnightPalette.INK, MidnightPalette.CYAN);
                }
                else if (sealedCell)
                {
                    w.CornerTxt.text = "🔒";
                    w.CornerTxt.color = MidnightPalette.ROSE;
                    w.Control.SubTxt.text = "봉인";
                    DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.ROSE, MidnightPalette.ROSE_BG, MidnightPalette.ROSE, MidnightPalette.ROSE);
                }
                else if (avail)
                {
                    w.CornerTxt.text = DiceBingoGame.IsDiagonalCell(i) ? "★" : "";
                    w.CornerTxt.color = MidnightPalette.MUTED;
                    w.Control.SubTxt.text = cellPrev.GainedScore.ToString("N0");
                    DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.CELL_AVAIL, MidnightPalette.INK, MidnightPalette.GOLD);
                }
                else
                {
                    w.CornerTxt.text = DiceBingoGame.IsDiagonalCell(i) ? "★" : "";
                    w.CornerTxt.color = new Color(0.55f, 0.6f, 0.85f, 0.45f);
                    w.Control.SubTxt.text = "";
                    DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.CELL_IDLE_BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.MUTED, MidnightPalette.MUTED);
                }
            }

            // 10 Bingo Lines Highlight (Completed = Cyan, Upcoming on Selection = Blinking Gold)
            int upcomingMask = hasPreview ? preview.UpcomingLinesMask : 0;
            for (int r = 0; r < 4; r++)
            {
                bool comp = DiceBingoGame.Contains(game.CompletedLines, r);
                bool up = DiceBingoGame.Contains(upcomingMask, r);
                _rowLineFrames[r].enabled = comp || up;
                _rowLineFrames[r].color = up ? MidnightPalette.GOLD : MidnightPalette.CYAN;
            }
            for (int c = 0; c < 4; c++)
            {
                int line = 4 + c;
                bool comp = DiceBingoGame.Contains(game.CompletedLines, line);
                bool up = DiceBingoGame.Contains(upcomingMask, line);
                _colLineFrames[c].enabled = comp || up;
                _colLineFrames[c].color = up ? MidnightPalette.GOLD : MidnightPalette.CYAN;
            }
            for (int d = 0; d < 2; d++)
            {
                int line = 8 + d;
                bool comp = DiceBingoGame.Contains(game.CompletedLines, line);
                bool up = DiceBingoGame.Contains(upcomingMask, line);
                for (int m = 0; m < 3; m++)
                {
                    _diagLineMarks[d, m].enabled = comp || up;
                    _diagLineMarks[d, m].color = up ? MidnightPalette.GOLD : MidnightPalette.CYAN;
                }
            }

            // Bottom 1-line subtle info strip
            if (hasPreview && selectedCell.Value >= 0)
            {
                int cIdx = selectedCell.Value;
                HandDef hd = DiceBingoCatalog.GetHand(game.GetHand(cIdx));
                int lv = game.GetHandLevel(hd.Hand);
                SPECIAL_CELL sp = game.GetSpecial(cIdx);
                string spTxt = sp != SPECIAL_CELL.NONE ? $"  ·  특수 칸 [{DiceBingoCatalog.GetSpecial(sp).NameKo}]: {DiceBingoCatalog.GetSpecial(sp).DescKo}" : "";
                _igCellHintTxt.text = $"[{hd.NameKo} Lv.{lv}] {hd.RuleKo}{spTxt}";
            }
            else if (hasPreview && selectedCell.Value == DiceBingoGame.CHANCE)
            {
                _igCellHintTxt.text = "[Chance] 전체 주사위 눈 합계의 절반(내림)만 획득하며 빙고 칸을 채우지 않습니다.";
            }
            else
            {
                _igCellHintTxt.text = game.HasRolled
                    ? "기록할 칸을 선택하세요  ·  완성될 빙고 줄만 골드 점선으로 강조됩니다"
                    : "[굴리기] 버튼을 눌러 3D 픽셀 테이블에서 주사위를 투척하세요";
            }

            // Right Panel: Relics (5) & Consumables (2)
            _igRelicCountTxt.text = $"{game.Relics.Count} / {DiceBingoGame.MAX_RELICS}";
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                PixelControl slot = IgRelicSlots[r];
                if (r < game.Relics.Count)
                {
                    RelicInstance rel = game.Relics[r];
                    RelicDef def = rel.Def;
                    Color rarCol = MidnightPalette.RarityColor(def.Rarity);
                    slot.Btn.interactable = interactive;
                    slot.TitleTxt.text = def.NameKo;
                    if (def.MaxGrowth > 0)
                    {
                        slot.SubTxt.text = $"+{rel.Growth}";
                    }
                    else if (def.IsManual)
                    {
                        slot.SubTxt.text = rel.UsedThisStage ? "소모됨" : "[사용]";
                    }
                    else
                    {
                        slot.SubTxt.text = def.ShortTag;
                    }
                    DiceBingoUiBuilder.Paint(slot, rarCol, MidnightPalette.CELL_AVAIL, MidnightPalette.INK,
                        (def.IsManual && !rel.UsedThisStage) ? MidnightPalette.GOLD : rarCol);
                }
                else
                {
                    slot.Btn.interactable = false;
                    slot.TitleTxt.text = "+";
                    slot.SubTxt.text = "빈 슬롯";
                    DiceBingoUiBuilder.Paint(slot, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.MUTED, MidnightPalette.MUTED);
                }
            }

            _igItemCountTxt.text = $"{game.Consumables.Count} / {DiceBingoGame.MAX_CONSUMABLES}";
            for (int it = 0; it < DiceBingoGame.MAX_CONSUMABLES; it++)
            {
                PixelControl slot = IgItemSlots[it];
                if (it < game.Consumables.Count)
                {
                    ConsumableDef def = DiceBingoCatalog.GetConsumable(game.Consumables[it]);
                    bool usable = game.CanUseConsumable(it);
                    slot.Btn.interactable = interactive && usable;
                    slot.TitleTxt.text = def.NameKo;
                    slot.SubTxt.text = usable ? $"[사용]\n{def.ShortTag}" : def.ShortTag;
                    DiceBingoUiBuilder.Paint(slot, MidnightPalette.GOLD, MidnightPalette.CELL_IDLE, MidnightPalette.INK, MidnightPalette.GOLD);
                }
                else
                {
                    slot.Btn.interactable = false;
                    slot.TitleTxt.text = "+";
                    slot.SubTxt.text = "비어 있음";
                    DiceBingoUiBuilder.Paint(slot, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.MUTED, MidnightPalette.MUTED);
                }
            }

            // Bottom 5 Pixel Dice
            DiceSetDef activeSet = game.ActiveSet;
            for (int d = 0; d < DiceBingoGame.DICE_COUNT; d++)
            {
                PixelDieWidget dw = IgDice[d];
                int val = game.GetDie(d);
                bool held = DiceBingoGame.Contains(game.HeldDice, d);
                bool used = hasPreview && selectedCell != DiceBingoGame.CHANCE && DiceBingoGame.Contains(preview.DiceMask, d);

                dw.Control.Btn.interactable = interactive && game.HasRolled;
                float lift = held ? 6f : 0f;
                dw.Control.RectTrans.anchoredPosition = dw.Control.BaseAnchoredPos + new Vector2(0f, lift);

                Color borderCol = targetingDie ? MidnightPalette.ROSE
                    : used ? MidnightPalette.GOLD
                    : held ? MidnightPalette.CYAN
                    : MidnightPalette.BORDER;
                Color faceCol = val == 0 ? MidnightPalette.PANEL_DEEP : activeSet.DieColor;
                DiceBingoUiBuilder.PaintDie(dw, val, faceCol, activeSet.PipColor, borderCol);

                dw.TopTagObj.SetActive(val > 0 && (targetingDie || used));
                if (targetingDie)
                {
                    dw.TopTagImg.color = MidnightPalette.ROSE;
                    dw.TopTagTxt.color = Color.white;
                    dw.TopTagTxt.text = "선택";
                }
                else if (used)
                {
                    dw.TopTagImg.color = MidnightPalette.GOLD;
                    dw.TopTagTxt.color = MidnightPalette.GOLD_INK;
                    dw.TopTagTxt.text = "유효";
                }

                dw.BottomTagObj.SetActive(val > 0 && held);
            }

            // Bottom Action Buttons
            IgChanceBtn.Btn.interactable = interactive && !targetingDie && hasChance;
            IgChanceBtn.TitleTxt.text = hasChance ? $"Chance +{chancePreview.GainedScore}" : "Chance";
            bool chanceSelected = hasPreview && selectedCell == DiceBingoGame.CHANCE;
            DiceBingoUiBuilder.Paint(IgChanceBtn,
                chanceSelected ? Color.white : MidnightPalette.BORDER,
                chanceSelected ? MidnightPalette.GOLD : MidnightPalette.CELL_IDLE,
                chanceSelected ? MidnightPalette.GOLD_INK : MidnightPalette.INK);

            bool canRoll = interactive && !targetingDie && game.CanRoll;
            IgRollBtn.Btn.interactable = canRoll;
            IgRollBtn.TitleTxt.text = busy ? "굴리는 중..." : (!game.HasRolled ? "굴리기 ▶" : $"재굴림 ({game.RerollsLeft})");
            bool firstRollHighlight = canRoll && !game.HasRolled;
            DiceBingoUiBuilder.Paint(IgRollBtn,
                firstRollHighlight ? Color.white : (canRoll ? MidnightPalette.CELL_AVAIL_BORDER : MidnightPalette.BORDER),
                firstRollHighlight ? MidnightPalette.GOLD : (canRoll ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL_DEEP),
                firstRollHighlight ? MidnightPalette.GOLD_INK : (canRoll ? MidnightPalette.INK : MidnightPalette.MUTED));

            bool canConfirm = interactive && !targetingDie && hasPreview;
            IgConfirmBtn.Btn.interactable = canConfirm;
            IgConfirmBtn.TitleTxt.text = "족보 확정 ▶";
            DiceBingoUiBuilder.Paint(IgConfirmBtn,
                canConfirm ? Color.white : MidnightPalette.BORDER,
                canConfirm ? MidnightPalette.GOLD : MidnightPalette.PANEL_DEEP,
                canConfirm ? MidnightPalette.GOLD_INK : MidnightPalette.MUTED);
        }

        private void DrawRollHeldTray(DiceBingoGame game)
        {
            if (!game.HasRolled || game.HeldDice == 0)
            {
                _rollHeldTrayTxt.text = "고정 주사위 없음 (5개 전체 투척)";
                return;
            }
            string list = "";
            for (int d = 0; d < DiceBingoGame.DICE_COUNT; d++)
            {
                if (DiceBingoGame.Contains(game.HeldDice, d))
                {
                    list += $" [D{d + 1}:{game.GetDie(d)}]";
                }
            }
            _rollHeldTrayTxt.text = "고정 보관:" + list;
        }

        private void DrawCashOutModal(DiceBingoGame game)
        {
            CashOutReceipt r = game.LastReceipt;
            if (r == null) return;
            _cashScoreSummaryTxt.text = $"{game.StageScore:N0} / {game.Target:N0} 점";
            _cashBaseLineTxt.text = $"기본 스테이지 클리어 보상  ......................  +{r.BaseGold} G";
            _cashInvestLineTxt.text = r.InvestmentGold > 0
                ? $"스킵 [선행 투자] 보너스  ........................  +{r.InvestmentGold} G"
                : "스킵 투자 보너스  ...............................  +0 G";
            _cashTurnLineTxt.text = $"남은 턴 보너스 ({game.TurnsLeft}턴 남음)  .....................  +{r.TurnBonusGold} G";
            _cashBossLineTxt.text = r.BossBonusGold > 0
                ? $"챕터 보스 격파 보너스  ..........................  +{r.BossBonusGold} G"
                : "보스 격파 보너스 (일반 스테이지)  ...............  +0 G";
            _cashRelicLineTxt.text = $"경제 유물 보너스  ...............................  +{r.RelicBonusGold} G";
            _cashTotalGoldTxt.text = $"이번 스테이지 정산 합계   ● +{r.TotalGold} G";
            CashOutConfirmBtn.TitleTxt.text = $"정산 받기 (+{r.TotalGold}G) · 상점 입장 ▶";
        }

        private void DrawShop(DiceBingoGame game)
        {
            _shopGoldBigTxt.text = $"● {game.Gold} G";
            var vList = new List<string>();
            if (game.FreeRelicVouchers > 0) vList.Add($"일반유물 무료×{game.FreeRelicVouchers}");
            if (game.FreeEditVouchers > 0) vList.Add($"무료교체×{game.FreeEditVouchers}");
            if (game.HasRelic(RELIC_ID.BARGAIN) && !game.ShopUsedBargain) vList.Add("[흥정] 첫편집 -1G");
            _shopVoucherTxt.text = vList.Count > 0 ? string.Join(" · ", vList) : "보유 할인권 없음";

            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                PixelControl btn = ShopOwnedRelicSellBtns[r];
                if (r < game.Relics.Count)
                {
                    RelicInstance rel = game.Relics[r];
                    btn.Btn.interactable = true;
                    btn.TitleTxt.text = $"{rel.Def.NameKo}  [판매 +{rel.SellValue}G]";
                    DiceBingoUiBuilder.Paint(btn, MidnightPalette.RarityColor(rel.Def.Rarity), MidnightPalette.CELL_IDLE, MidnightPalette.INK);
                }
                else
                {
                    btn.Btn.interactable = false;
                    btn.TitleTxt.text = "— 빈 유물 슬롯 —";
                    DiceBingoUiBuilder.Paint(btn, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.MUTED);
                }
            }

            int rerollCost = game.GetShopRerollPrice();
            ShopRerollBtn.TitleTxt.text = rerollCost == 0 ? "상품 갱신 (무료!) ↻" : $"상품 갱신 ({rerollCost}G) ↻";
            ShopRerollBtn.Btn.interactable = game.Gold >= rerollCost;
            DiceBingoUiBuilder.Paint(ShopRerollBtn, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.CELL_AVAIL, MidnightPalette.INK);
            DiceBingoUiBuilder.Paint(ShopNextStageBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);

            // 3 Relic offers
            for (int s = 0; s < 3; s++)
            {
                ShopRelicOffer offer = game.ShopRelics[s];
                RelicDef def = DiceBingoCatalog.GetRelic(offer.Id);
                Color rarCol = MidnightPalette.RarityColor(def.Rarity);
                int price = game.GetShopRelicPrice(s);
                _shopRelicCardBorders[s].color = offer.Sold ? MidnightPalette.BORDER : rarCol;
                _shopRelicTagTxts[s].text = def.Rarity switch { RELIC_RARITY.LEGENDARY => "전설 L", RELIC_RARITY.RARE => "희귀 R", _ => "일반 C" };
                _shopRelicTagTxts[s].color = rarCol;
                _shopRelicPriceTxts[s].text = offer.Sold ? "품절" : (price == 0 ? "무료!" : $"{price}G");
                _shopRelicNameTxts[s].text = def.NameKo;
                _shopRelicDescTxts[s].text = $"[{DiceBingoCatalog.CategoryKo(def.Category)}]\n{def.DescKo}";

                bool canBuy = !offer.Sold && game.Gold >= price && game.Relics.Count < DiceBingoGame.MAX_RELICS;
                ShopRelicBuyBtns[s].Btn.interactable = !offer.Sold;
                ShopRelicBuyBtns[s].TitleTxt.text = offer.Sold ? "구매 완료" : (price == 0 ? "무료 획득" : $"구매 ({price}G)");
                DiceBingoUiBuilder.Paint(ShopRelicBuyBtns[s],
                    offer.Sold ? MidnightPalette.BORDER : rarCol,
                    canBuy ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL_DEEP,
                    offer.Sold ? MidnightPalette.MUTED : MidnightPalette.INK);
            }

            // Consumable offer
            ConsumableDef cDef = DiceBingoCatalog.GetConsumable(game.ShopConsumable.Id);
            int cPrice = game.GetShopConsumablePrice();
            _shopConsBorder.color = game.ShopConsumable.Sold ? MidnightPalette.BORDER : MidnightPalette.GOLD;
            _shopConsPriceTxt.text = game.ShopConsumable.Sold ? "품절" : $"{cPrice}G";
            _shopConsNameTxt.text = cDef.NameKo;
            _shopConsDescTxt.text = cDef.DescKo;
            ShopConsBuyBtn.Btn.interactable = !game.ShopConsumable.Sold;
            ShopConsBuyBtn.TitleTxt.text = game.ShopConsumable.Sold ? "구매 완료" : $"구매 ({cPrice}G)";
            DiceBingoUiBuilder.Paint(ShopConsBuyBtn,
                game.ShopConsumable.Sold ? MidnightPalette.BORDER : MidnightPalette.GOLD,
                !game.ShopConsumable.Sold && game.Gold >= cPrice ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL_DEEP,
                game.ShopConsumable.Sold ? MidnightPalette.MUTED : MidnightPalette.INK);

            // 2 Hand Upgrades
            int upPrice = game.GetShopUpgradePrice();
            for (int u = 0; u < 2; u++)
            {
                ShopHandUpgradeOffer up = game.ShopUpgrades[u];
                HandDef hd = DiceBingoCatalog.GetHand(up.Hand);
                int curLv = game.GetHandLevel(up.Hand);
                _shopUpgradeDescTxts[u].text = $"족보 강화  ·  {upPrice}G\n\n[{hd.NameKo}]\nLv.{curLv} → Lv.{Mathf.Min(5, curLv + 1)}\n\n기본 점수 +5 / 배율 +1\n(보드 내 모든 동일 족보 적용)";
                ShopUpgradeBtns[u].Btn.interactable = !up.Sold && curLv < DiceBingoGame.MAX_HAND_LEVEL;
                ShopUpgradeBtns[u].TitleTxt.text = up.Sold ? "강화 완료" : $"강화 ({upPrice}G)";
                DiceBingoUiBuilder.Paint(ShopUpgradeBtns[u],
                    up.Sold ? MidnightPalette.BORDER : MidnightPalette.CYAN,
                    !up.Sold && game.Gold >= upPrice ? MidnightPalette.CYAN_BG : MidnightPalette.PANEL_DEEP,
                    up.Sold ? MidnightPalette.MUTED : MidnightPalette.CYAN);
            }

            // 3 Board Edit Services
            int repPrice = game.GetBoardEditPrice(EDIT_MODE.REPLACE);
            ShopOpenReplaceBtn.Btn.interactable = !game.ShopReplaceSold;
            ShopOpenReplaceBtn.TitleTxt.text = game.ShopReplaceSold ? "교체 소진됨" : (repPrice == 0 ? "무료 교체 ▶" : $"대상 선택 ({repPrice}G) ▶");
            DiceBingoUiBuilder.Paint(ShopOpenReplaceBtn, game.ShopReplaceSold ? MidnightPalette.BORDER : MidnightPalette.GOLD, MidnightPalette.CELL_AVAIL, MidnightPalette.GOLD);

            int swapPrice = game.GetBoardEditPrice(EDIT_MODE.SWAP);
            ShopOpenSwapBtn.TitleTxt.text = $"두 칸 선택 ({swapPrice}G) ▶";
            DiceBingoUiBuilder.Paint(ShopOpenSwapBtn, MidnightPalette.CELL_AVAIL_BORDER, MidnightPalette.CELL_AVAIL, MidnightPalette.INK);

            SpecialCellDef spOffer = DiceBingoCatalog.GetSpecial(game.ShopSpecialOffer);
            int spPrice = game.GetBoardEditPrice(EDIT_MODE.SPECIAL);
            _shopSpecialDescTxt.text = $"특수 칸 부여\n\n진열 인장: [{spOffer.NameKo}]\n{spOffer.DescKo}";
            ShopOpenSpecialBtn.Btn.interactable = !game.ShopSpecialSold;
            ShopOpenSpecialBtn.TitleTxt.text = game.ShopSpecialSold ? "인장 소진됨" : $"부여 칸 선택 ({spPrice}G) ▶";
            DiceBingoUiBuilder.Paint(ShopOpenSpecialBtn, game.ShopSpecialSold ? MidnightPalette.BORDER : MidnightPalette.ROSE, MidnightPalette.CELL_AVAIL, MidnightPalette.ROSE);
        }

        private void DrawBoardEditModal(DiceBingoGame game, EditModalState state)
        {
            int targetA = Mathf.Clamp(state.TargetA, 0, DiceBingoGame.CELL_COUNT - 1);
            int targetB = Mathf.Clamp(state.TargetB, 0, DiceBingoGame.CELL_COUNT - 1);
            bool diagA = DiceBingoGame.IsDiagonalCell(targetA);
            _editCrossHintTxt.text = $"선택 칸 #{targetA + 1}: {(diagA ? "가로 + 세로 + 대각선 (3줄 소속 핵심 칸 ★)" : "가로 + 세로 (2줄 소속)")}";

            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                bool selA = i == targetA;
                bool selB = state.Mode == EDIT_MODE.SWAP && i == targetB;
                HAND h = game.GetHand(i, true);
                DrawStaticBoardCell(EditBoardCells[i], h, game.GetHandLevel(h), game.GetSpecial(i, true),
                    DiceBingoGame.IsDiagonalCell(i), selA, selB);
                EditBoardCells[i].Control.Btn.interactable = true;
            }

            for (int m = 0; m < 3; m++)
            {
                bool active = (int)state.Mode == m;
                DiceBingoUiBuilder.Paint(EditModeTabBtns[m],
                    active ? MidnightPalette.GOLD : MidnightPalette.BORDER,
                    active ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL,
                    active ? MidnightPalette.GOLD : MidnightPalette.MUTED);
            }

            _editCandidateGroup.SetActive(state.Mode == EDIT_MODE.REPLACE);
            HAND curHandA = game.GetHand(targetA, true);
            SPECIAL_CELL curSpA = game.GetSpecial(targetA, true);

            if (state.Mode == EDIT_MODE.REPLACE)
            {
                for (int k = 0; k < 3; k++)
                {
                    HandDef cand = DiceBingoCatalog.GetHand(game.ShopReplaceCandidates[k]);
                    bool active = state.CandidateIndex == k;
                    EditCandidateBtns[k].TitleTxt.text = cand.ShortKo;
                    DiceBingoUiBuilder.Paint(EditCandidateBtns[k],
                        active ? MidnightPalette.GOLD : MidnightPalette.BORDER,
                        active ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL,
                        cand.Hand == HAND.YACHT ? MidnightPalette.GOLD : MidnightPalette.INK);
                }
                HAND nextHand = game.ShopReplaceCandidates[Mathf.Clamp(state.CandidateIndex, 0, 2)];
                _editBeforeTitleTxt.text = DiceBingoCatalog.GetHand(curHandA).ShortKo;
                _editBeforeDetailTxt.text = $"Lv.{game.GetHandLevel(curHandA)}\n{(curSpA != SPECIAL_CELL.NONE ? $"특수: {DiceBingoCatalog.GetSpecial(curSpA).NameKo}" : "일반 칸")}";
                _editArrowTxt.text = "→";
                _editAfterTitleTxt.text = DiceBingoCatalog.GetHand(nextHand).ShortKo;
                _editAfterDetailTxt.text = $"Lv.{game.GetHandLevel(nextHand)}\n{(curSpA != SPECIAL_CELL.NONE ? $"특수: {DiceBingoCatalog.GetSpecial(curSpA).NameKo} (유지)" : "일반 칸")}";
                _editWarningTxt.text = curHandA == nextHand ? "⚠ 동일 족보로는 교체할 수 없습니다." : "※ 족보를 교체해도 칸에 부여된 특수 효과는 유지됩니다.";
            }
            else if (state.Mode == EDIT_MODE.SWAP)
            {
                HAND curHandB = game.GetHand(targetB, true);
                SPECIAL_CELL curSpB = game.GetSpecial(targetB, true);
                _editBeforeTitleTxt.text = $"#{targetA + 1} {DiceBingoCatalog.GetHand(curHandA).ShortKo}";
                _editBeforeDetailTxt.text = $"Lv.{game.GetHandLevel(curHandA)}\n{(curSpA != SPECIAL_CELL.NONE ? DiceBingoCatalog.GetSpecial(curSpA).NameKo : "특수 없음")}";
                _editArrowTxt.text = "⇄";
                _editAfterTitleTxt.text = $"#{targetB + 1} {DiceBingoCatalog.GetHand(curHandB).ShortKo}";
                _editAfterDetailTxt.text = $"Lv.{game.GetHandLevel(curHandB)}\n{(curSpB != SPECIAL_CELL.NONE ? DiceBingoCatalog.GetSpecial(curSpB).NameKo : "특수 없음")}";
                _editWarningTxt.text = "※ 좌측 보드에서 맞바꿀 두 칸을 순서대로 클릭하세요.";
            }
            else
            {
                SpecialCellDef offer = DiceBingoCatalog.GetSpecial(game.ShopSpecialOffer);
                _editBeforeTitleTxt.text = DiceBingoCatalog.GetHand(curHandA).ShortKo;
                _editBeforeDetailTxt.text = curSpA != SPECIAL_CELL.NONE ? $"기존: [{DiceBingoCatalog.GetSpecial(curSpA).NameKo}]" : "기존 특수 효과 없음";
                _editArrowTxt.text = "→";
                _editAfterTitleTxt.text = $"[{offer.NameKo}] 장착";
                _editAfterDetailTxt.text = offer.DescKo;
                _editWarningTxt.text = curSpA != SPECIAL_CELL.NONE
                    ? $"⚠ 주의: 기존 [{DiceBingoCatalog.GetSpecial(curSpA).NameKo}] 효과는 덮어써져 사라집니다!"
                    : "※ 부여한 특수 칸 효과는 이번 Run 종료까지 유지됩니다.";
            }

            DiceBingoUiBuilder.Paint(EditCancelBtn, MidnightPalette.BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK);
            int price = game.GetBoardEditPrice(state.Mode);
            bool soldOut = (state.Mode == EDIT_MODE.REPLACE && game.ShopReplaceSold) || (state.Mode == EDIT_MODE.SPECIAL && game.ShopSpecialSold);
            EditConfirmBtn.Btn.interactable = !soldOut;
            EditConfirmBtn.TitleTxt.text = soldOut ? "이번 상점 소진됨" : (price == 0 ? "편집 확정 (무료권) ▶" : $"편집 확정 ({price}G) ▶");
            DiceBingoUiBuilder.Paint(EditConfirmBtn, soldOut ? MidnightPalette.BORDER : Color.white, soldOut ? MidnightPalette.PANEL : MidnightPalette.GOLD, soldOut ? MidnightPalette.MUTED : MidnightPalette.GOLD_INK);
        }

        private static void DrawStaticBoardCell(BingoCellWidget w, HAND hand, int lv, SPECIAL_CELL sp, bool isDiag, bool selGold, bool selCyan)
        {
            HandDef hd = DiceBingoCatalog.GetHand(hand);
            w.Control.TitleTxt.text = hd.ShortKo;
            w.Control.SubTxt.text = $"Lv.{lv}";
            w.CornerTxt.text = isDiag ? "★" : "";
            w.CornerTxt.color = selGold ? MidnightPalette.GOLD_INK : MidnightPalette.MUTED;

            if (sp != SPECIAL_CELL.NONE && !selGold)
            {
                SpecialCellDef spDef = DiceBingoCatalog.GetSpecial(sp);
                w.BadgeObj.SetActive(true);
                w.BadgeImg.color = spDef.BadgeColor;
                w.BadgeTxt.text = spDef.BadgeKo;
                w.BadgeTxt.color = spDef.BadgeColor == MidnightPalette.GOLD ? MidnightPalette.GOLD_INK : Color.white;
            }
            else
            {
                w.BadgeObj.SetActive(false);
            }

            if (selGold)
            {
                DiceBingoUiBuilder.Paint(w.Control, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK, MidnightPalette.GOLD_INK);
            }
            else if (selCyan)
            {
                DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.CYAN, MidnightPalette.CYAN_BG, MidnightPalette.INK, MidnightPalette.CYAN);
            }
            else
            {
                DiceBingoUiBuilder.Paint(w.Control, MidnightPalette.CELL_IDLE_BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK, MidnightPalette.CYAN);
            }
        }

        private void DrawInfoModal(DiceBingoGame game, InfoModalState state, ViewOptionsState opts)
        {
            for (int t = 0; t < 3; t++)
            {
                bool active = state.SubTab == t;
                DiceBingoUiBuilder.Paint(InfoSubTabBtns[t],
                    active ? Color.white : MidnightPalette.BORDER,
                    active ? MidnightPalette.GOLD : MidnightPalette.PANEL_DEEP,
                    active ? MidnightPalette.GOLD_INK : MidnightPalette.INK);
            }
            DiceBingoUiBuilder.Paint(InfoCloseBtn, MidnightPalette.BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK);

            _infoRelicsGroup.SetActive(state.SubTab == 0);
            _infoHandsGroup.SetActive(state.SubTab == 1);
            _infoSettingsGroup.SetActive(state.SubTab == 2);

            if (state.SubTab == 0)
            {
                for (int c = 0; c < 7; c++)
                {
                    bool active = (c == 0 && state.CategoryFilter == -1) || (c > 0 && state.CategoryFilter == c - 1);
                    DiceBingoUiBuilder.Paint(RelicCatFilterBtns[c],
                        active ? MidnightPalette.GOLD : MidnightPalette.BORDER,
                        active ? MidnightPalette.CELL_AVAIL : MidnightPalette.PANEL_DEEP,
                        active ? MidnightPalette.GOLD : MidnightPalette.INK);
                }

                var filtered = new List<RelicDef>();
                foreach (RelicDef r in DiceBingoCatalog.RELICS)
                {
                    if (state.CategoryFilter == -1 || (int)r.Category == state.CategoryFilter)
                    {
                        filtered.Add(r);
                    }
                }
                int totalPages = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / 8f));
                int page = Mathf.Clamp(state.Page, 0, totalPages - 1);
                _relicPageTxt.text = $"{page + 1} / {totalPages}  ({game.DiscoveredRelicCount}/{DiceBingoCatalog.RELICS.Length})";
                DiceBingoUiBuilder.Paint(RelicPrevPageBtn, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.INK);
                DiceBingoUiBuilder.Paint(RelicNextPageBtn, MidnightPalette.BORDER, MidnightPalette.PANEL_DEEP, MidnightPalette.INK);

                for (int i = 0; i < 8; i++)
                {
                    int idx = page * 8 + i;
                    bool exists = idx < filtered.Count;
                    _colRelicBorders[i].transform.parent.gameObject.SetActive(exists);
                    if (!exists) continue;

                    RelicDef def = filtered[idx];
                    bool found = game.IsRelicDiscovered(def.Id);
                    Color rarCol = MidnightPalette.RarityColor(def.Rarity);
                    _colRelicBorders[i].color = found ? rarCol : MidnightPalette.BORDER;
                    _colRelicCodeTxts[i].text = $"{def.Code} · {DiceBingoCatalog.CategoryKo(def.Category)} · {def.Rarity}";
                    _colRelicNameTxts[i].text = found ? def.NameKo : "🔒 미발견 유물";
                    _colRelicNameTxts[i].color = found ? MidnightPalette.INK : MidnightPalette.MUTED;
                    _colRelicDescTxts[i].text = found ? def.DescKo : "상점 진열 또는 획득 시 도감에 기록됩니다.";
                }
            }
            else if (state.SubTab == 1)
            {
                for (int h = 0; h < 10; h++)
                {
                    HandDef hd = DiceBingoCatalog.HANDS[h];
                    int lv = game.HasActiveRun ? game.GetHandLevel(hd.Hand) : 1;
                    int curMult = hd.BaseMult + (lv - 1);
                    int curAdd = (lv - 1) * 5;
                    _colHandTitleTxts[h].text = $"{hd.NameKo}  (Lv.{lv})";
                    _colHandBodyTxts[h].text = $"{hd.RuleKo}\n\n현재 배율: ×{curMult}{(curAdd > 0 ? $" (+{curAdd})" : "")}\nLv.1 범위: {hd.RangeKo}점";
                }
            }
            else
            {
                string modeKo = opts.RollMode switch { ROLL_MODE.MANUAL => "수동 (직접 흔들기)", ROLL_MODE.AUTO => "자동 흔들기", _ => "빠른 굴림" };
                OptRollModeBtn.TitleTxt.text = modeKo;
                DiceBingoUiBuilder.Paint(OptRollModeBtn, MidnightPalette.GOLD, MidnightPalette.CELL_AVAIL, MidnightPalette.GOLD);

                PaintToggleBtn(OptSensorBtn, opts.UseSensor);
                OptAnimSpeedBtn.TitleTxt.text = $"{opts.AnimSpeed:0.0}x 속도";
                DiceBingoUiBuilder.Paint(OptAnimSpeedBtn, MidnightPalette.CYAN, MidnightPalette.CELL_AVAIL, MidnightPalette.CYAN);

                PaintToggleBtn(OptCrtBtn, opts.CrtEnabled);
                PaintToggleBtn(OptShakeBtn, opts.ScreenShakeEnabled);
                PaintToggleBtn(OptSfxBtn, opts.SfxEnabled);
            }
        }

        private static void PaintToggleBtn(PixelControl btn, bool on)
        {
            btn.TitleTxt.text = on ? "ON (켜짐)" : "OFF (꺼짐)";
            DiceBingoUiBuilder.Paint(btn,
                on ? MidnightPalette.CYAN : MidnightPalette.BORDER,
                on ? MidnightPalette.CYAN_BG : MidnightPalette.PANEL,
                on ? MidnightPalette.CYAN : MidnightPalette.MUTED);
        }

        private void DrawRunResult(DiceBingoGame game)
        {
            bool won = game.RunWon;
            Color accent = won ? MidnightPalette.CYAN : MidnightPalette.ROSE;
            _resMainBorder.color = accent;
            _resBannerBorder.color = accent;
            _resBannerFace.color = won ? MidnightPalette.CYAN_BG : MidnightPalette.ROSE_BG;
            _resSubBannerTxt.color = accent;
            _resSubBannerTxt.text = won ? "FINAL BOSS CLEARED!" : "OUT OF TURNS...";
            _resTitleTxt.text = won ? "RUN 승리!" : "RUN 실패";
            _resStageReachedTxt.text = $"CH.0{game.ChapterIndex + 1} / ST.0{game.StageInChapter + 1}\n({game.Stage + 1} / {DiceBingoGame.STAGE_COUNT} 스테이지)";

            _resBestScoreTxt.text = game.RunBestStageScore.ToString("N0");
            _resTotalBingoTxt.text = $"{game.RunTotalBingos} 줄";
            _resSetStakeTxt.text = $"{game.ActiveSet.NameKo.Replace(" 세트", "")} · {game.ActiveStake.NameKo}";

            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                _resRelicNames[r].text = r < game.Relics.Count ? game.Relics[r].Def.NameKo : "—";
                _resRelicNames[r].color = r < game.Relics.Count ? MidnightPalette.INK : MidnightPalette.MUTED;
            }
            _resUnlockTxt.text = string.IsNullOrEmpty(game.LastUnlockMessage)
                ? "이번 RUN 데이터가 프로필에 기록되었습니다."
                : game.LastUnlockMessage;

            DiceBingoUiBuilder.Paint(ResultNewRunBtn, Color.white, MidnightPalette.GOLD, MidnightPalette.GOLD_INK);
            DiceBingoUiBuilder.Paint(ResultMenuBtn, MidnightPalette.BORDER, MidnightPalette.CELL_IDLE, MidnightPalette.INK);

            _resEditCountTxt.text = $"보드 편집 {game.RunEditCount}회 반영";
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                HAND h = game.GetHand(i, true);
                DrawStaticBoardCell(_resBoardCells[i], h, game.GetHandLevel(h), game.GetSpecial(i, true),
                    DiceBingoGame.IsDiagonalCell(i), false, false);
            }
            HAND most = game.GetMostUsedHand(out int uses);
            _resMostHandTxt.text = uses > 0
                ? $"가장 많이 확정한 주력 족보: [{DiceBingoCatalog.GetHand(most).NameKo}] ({uses}회)"
                : "확정한 족보 기록 없음";
        }
    }
}
