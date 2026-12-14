using UnityEngine;

namespace DiceBingo.Prototype
{
    internal enum APP_SCREEN
    {
        MAIN_MENU,
        SET_SELECT,
        CHAPTER_SELECT,
        IN_GAME,
        SHOP,
        RUN_RESULT
    }

    internal enum MODAL_STATE
    {
        NONE,
        CHAPTER_BOARD,
        ROLL_TABLE,
        CASH_OUT,
        BOARD_EDIT,
        COLLECTION,
        SETTINGS
    }

    internal enum ROLL_MODE
    {
        MANUAL,
        AUTO,
        FAST
    }

    internal enum HAND
    {
        ONE_PAIR,
        TWO_PAIR,
        THREE_KIND,
        FOUR_KIND,
        FULL_HOUSE,
        SHORT_STRAIGHT,
        LONG_STRAIGHT,
        YACHT,
        HIGH,
        LOW
    }

    internal enum STAGE_STATUS
    {
        PLAYING,
        CLEARED,
        FAILED
    }

    internal enum SPECIAL_CELL
    {
        NONE,
        GOLD,
        AMPLIFY,
        CROSS,
        LUCKY,
        ECHO,
        BONUS
    }

    internal enum RELIC_RARITY
    {
        COMMON,
        RARE,
        LEGENDARY
    }

    internal enum RELIC_CATEGORY
    {
        DICE,
        HAND,
        BINGO,
        RULE,
        ECONOMY,
        GROWTH
    }

    internal enum RELIC_ID
    {
        LITTLE_GIANT,
        HEXAHEDRON,
        INVERSION,
        ODD_BLESSING,
        EVEN_BLESSING,
        IMPERFECTION,
        UNDERDOG,
        TWINS,
        STRAIGHT_EDGE,
        PERFECTIONIST,
        COLLECTOR,
        TEMPERANCE,
        ROW_ALIGN,
        COL_ALIGN,
        DIAG_LAW,
        CORNERSTONE,
        CENTER_AXIS,
        FIRST_STEP,
        JOY_OF_BINGO,
        OVERTIME,
        FINE_TUNE,
        ONE_MORE,
        SAVER,
        QUICK_DEAL,
        BARGAIN,
        FREE_REFRESH,
        SNOWBALL,
        COMPLETIONIST,
        RESEARCHER
    }

    internal enum CONSUMABLE_ID
    {
        PLUS_ONE,
        MINUS_ONE,
        FLIP_FACE,
        EXTRA_REROLL,
        EXTRA_TURN,
        FOCUS_SCORE,
        AMP_MULT
    }

    internal enum EDIT_MODE
    {
        REPLACE,
        SWAP,
        SPECIAL
    }

    internal enum SKIP_REWARD
    {
        FREE_RELIC,
        LEVEL_UP,
        FREE_EDIT,
        EXTRA_TURN,
        RARE_GUARANTEE,
        INVESTMENT
    }

    internal enum BOSS_TYPE
    {
        NONE,
        SEALER,
        DISRUPTOR,
        LINE_JUDGE,
        TIME_KEEPER,
        GREED_JUDGE,
        CENTER_CONTROLLER,
        GREED_KING
    }

    internal static class MidnightPalette
    {
        // Theme #1: Midnight CRT Indigo Palette
        public static readonly Color BG = new Color32(13, 16, 38, 255);               // #0D1026
        public static readonly Color PANEL = new Color32(22, 28, 64, 255);            // #161C40
        public static readonly Color PANEL_DEEP = new Color32(16, 21, 51, 255);       // #101533
        public static readonly Color BORDER = new Color32(52, 64, 133, 255);          // #344085
        public static readonly Color CELL_IDLE = new Color32(29, 37, 84, 255);        // #1D2554
        public static readonly Color CELL_IDLE_BORDER = new Color32(50, 63, 130, 255);// #323F82
        public static readonly Color CELL_AVAIL = new Color32(42, 54, 122, 255);      // #2A367A
        public static readonly Color CELL_AVAIL_BORDER = new Color32(123, 143, 247, 255); // #7B8FF7
        public static readonly Color INK = new Color32(244, 241, 234, 255);           // #F4F1EA
        public static readonly Color MUTED = new Color32(140, 152, 214, 255);         // #8C98D6
        public static readonly Color GOLD = new Color32(255, 182, 39, 255);           // #FFB627
        public static readonly Color GOLD_BG = new Color32(74, 54, 24, 255);          // Warm dark amber
        public static readonly Color GOLD_INK = new Color32(17, 19, 40, 255);         // #111328
        public static readonly Color CYAN = new Color32(60, 234, 200, 255);           // #3CEAC8
        public static readonly Color CYAN_BG = new Color32(23, 61, 82, 255);          // #173D52
        public static readonly Color ROSE = new Color32(255, 77, 121, 255);           // #FF4D79
        public static readonly Color ROSE_BG = new Color32(56, 24, 48, 255);          // #381830
        public static readonly Color PURPLE = new Color32(165, 139, 255, 255);        // #A58BFF
        public static readonly Color SHADOW = new Color32(5, 7, 19, 242);             // #050713
        public static readonly Color DIM_OVERLAY = new Color32(5, 7, 18, 224);

        public static Color RarityColor(RELIC_RARITY rarity) => rarity switch
        {
            RELIC_RARITY.LEGENDARY => ROSE,
            RELIC_RARITY.RARE => CYAN,
            _ => CELL_AVAIL_BORDER
        };
    }

    internal sealed class DiceSetDef
    {
        public string Code { get; }
        public string NameKo { get; }
        public string NameEn { get; }
        public string ColorKo { get; }
        public int BaseTurns { get; }
        public int BaseRerolls { get; }
        public Color DieColor { get; }
        public Color PipColor { get; }
        public Color CupColor { get; }
        public string RuleKo { get; }
        public string UnlockKo { get; }
        public bool DefaultUnlocked { get; }

        public DiceSetDef(string code, string nameKo, string nameEn, string colorKo, int turns, int rerolls,
            Color dieColor, Color pipColor, Color cupColor, string ruleKo, string unlockKo, bool defaultUnlocked = true)
        {
            Code = code;
            NameKo = nameKo;
            NameEn = nameEn;
            ColorKo = colorKo;
            BaseTurns = turns;
            BaseRerolls = rerolls;
            DieColor = dieColor;
            PipColor = pipColor;
            CupColor = cupColor;
            RuleKo = ruleKo;
            UnlockKo = unlockKo;
            DefaultUnlocked = defaultUnlocked;
        }
    }

    internal sealed class StakeDef
    {
        public string NameKo { get; }
        public string NameEn { get; }
        public Color Color { get; }
        public string DescKo { get; }

        public StakeDef(string nameKo, string nameEn, Color color, string descKo)
        {
            NameKo = nameKo;
            NameEn = nameEn;
            Color = color;
            DescKo = descKo;
        }
    }

    internal sealed class HandDef
    {
        public HAND Hand { get; }
        public string NameKo { get; }
        public string ShortKo { get; }
        public string NameEn { get; }
        public string RuleKo { get; }
        public int BaseMult { get; }
        public string RangeKo { get; }

        public HandDef(HAND hand, string nameKo, string shortKo, string nameEn, string ruleKo, int baseMult, string rangeKo)
        {
            Hand = hand;
            NameKo = nameKo;
            ShortKo = shortKo;
            NameEn = nameEn;
            RuleKo = ruleKo;
            BaseMult = baseMult;
            RangeKo = rangeKo;
        }
    }

    internal sealed class SpecialCellDef
    {
        public SPECIAL_CELL Type { get; }
        public string NameKo { get; }
        public string BadgeKo { get; }
        public string DescKo { get; }
        public Color BadgeColor { get; }

        public SpecialCellDef(SPECIAL_CELL type, string nameKo, string badgeKo, string descKo, Color badgeColor)
        {
            Type = type;
            NameKo = nameKo;
            BadgeKo = badgeKo;
            DescKo = descKo;
            BadgeColor = badgeColor;
        }
    }

    internal sealed class RelicDef
    {
        public RELIC_ID Id { get; }
        public string Code { get; }
        public string NameKo { get; }
        public RELIC_CATEGORY Category { get; }
        public RELIC_RARITY Rarity { get; }
        public string ShortTag { get; }
        public string DescKo { get; }
        public bool IsManual { get; }
        public bool NeedsDieTarget { get; }
        public int MaxGrowth { get; }

        public int Price => Rarity switch
        {
            RELIC_RARITY.LEGENDARY => 9,
            RELIC_RARITY.RARE => 6,
            _ => 4
        };

        public RelicDef(RELIC_ID id, string code, string nameKo, RELIC_CATEGORY category, RELIC_RARITY rarity,
            string shortTag, string descKo, bool isManual = false, bool needsDieTarget = false, int maxGrowth = 0)
        {
            Id = id;
            Code = code;
            NameKo = nameKo;
            Category = category;
            Rarity = rarity;
            ShortTag = shortTag;
            DescKo = descKo;
            IsManual = isManual;
            NeedsDieTarget = needsDieTarget;
            MaxGrowth = maxGrowth;
        }
    }

    internal sealed class ConsumableDef
    {
        public CONSUMABLE_ID Id { get; }
        public string NameKo { get; }
        public string ShortTag { get; }
        public string DescKo { get; }
        public int Price { get; }
        public bool NeedsDieTarget { get; }
        public bool RequireRolled { get; }

        public ConsumableDef(CONSUMABLE_ID id, string nameKo, string shortTag, string descKo, int price, bool needsDieTarget, bool requireRolled)
        {
            Id = id;
            NameKo = nameKo;
            ShortTag = shortTag;
            DescKo = descKo;
            Price = price;
            NeedsDieTarget = needsDieTarget;
            RequireRolled = requireRolled;
        }
    }

    internal sealed class BossDef
    {
        public BOSS_TYPE Type { get; }
        public string Code { get; }
        public string NameKo { get; }
        public string DescKo { get; }

        public BossDef(BOSS_TYPE type, string code, string nameKo, string descKo)
        {
            Type = type;
            Code = code;
            NameKo = nameKo;
            DescKo = descKo;
        }
    }

    internal sealed class SkipRewardDef
    {
        public SKIP_REWARD Type { get; }
        public string Code { get; }
        public string NameKo { get; }
        public string DescKo { get; }

        public SkipRewardDef(SKIP_REWARD type, string code, string nameKo, string descKo)
        {
            Type = type;
            Code = code;
            NameKo = nameKo;
            DescKo = descKo;
        }
    }

    internal static class DiceBingoCatalog
    {
        public static readonly DiceSetDef[] SETS =
        {
            new("S01", "클래식 세트", "Classic Set", "아이보리", 8, 2,
                new Color32(244, 241, 234, 255), new Color32(17, 19, 40, 255), new Color32(52, 64, 138, 255),
                "기본 규칙 (스테이지 8턴 · 매 턴 재굴림 2회)", "기본 제공", true),
            new("S02", "집중 세트", "Focus Set", "코발트 블루", 7, 3,
                new Color32(106, 156, 255, 255), new Color32(12, 18, 44, 255), new Color32(31, 61, 145, 255),
                "진행 턴 7회 (-1) · 매 턴 재굴림 3회 (+1)", "첫 챕터 보스 클리어 시 해금", true),
            new("S03", "속전속결 세트", "Blitz Set", "크림슨 레드", 9, 1,
                new Color32(255, 98, 128, 255), new Color32(26, 8, 18, 255), new Color32(118, 30, 62, 255),
                "진행 턴 9회 (+1) · 매 턴 재굴림 1회 (-1)", "한 스테이지에서 기본 빙고 2줄 완성", true),
            new("S04", "역전 세트", "Inversion Set", "미스틱 퍼플", 8, 2,
                new Color32(186, 152, 255, 255), new Color32(22, 13, 48, 255), new Color32(72, 42, 130, 255),
                "일반 족보의 점수용 눈을 (7 - 실제 눈)으로 계산", "로우 누적 30회 확정", true),
            new("S05", "황금 세트", "Golden Set", "앰버 골드", 8, 2,
                new Color32(255, 198, 76, 255), new Color32(34, 20, 6, 255), new Color32(130, 86, 20, 255),
                "초기 골드 +5G · 스테이지 기본 클리어 보상 -1G", "보유 골드 30G 달성", true),
            new("S06", "절제 세트", "Temperance Set", "에메랄드 그린", 8, 1,
                new Color32(76, 232, 174, 255), new Color32(8, 34, 24, 255), new Color32(24, 96, 76, 255),
                "재굴림 1회 · 재굴림 없이 족보 확정 시 족보 배율 +2", "재굴림 없이 스테이지 클리어", true)
        };

        public static readonly StakeDef[] STAKES =
        {
            new("기본", "Basic", MidnightPalette.MUTED, "기본 규칙 (추가 제약 없음)"),
            new("브론즈", "Bronze", new Color32(222, 142, 92, 255), "모든 스테이지 목표 점수 +10%"),
            new("실버", "Silver", new Color32(198, 208, 235, 255), "남은 턴 골드 보상 최대 2G (기존 3G)"),
            new("골드", "Gold", MidnightPalette.GOLD, "유료 진열 상품 및 편집 서비스 가격 +1G"),
            new("플래티넘", "Platinum", MidnightPalette.CYAN, "초기 보드 난이도 변경 (쉬움 4 / 보통 6 / 어려움 6)"),
            new("다이아몬드", "Diamond", new Color32(108, 184, 255, 255), "보스 스테이지 목표 점수 추가 +10%"),
            new("마스터", "Master", MidnightPalette.ROSE, "모든 스테이지 목표 점수 추가 +20% (누적 최고 난이도)")
        };

        public static readonly HandDef[] HANDS =
        {
            new(HAND.ONE_PAIR, "원 페어", "원 페어", "One Pair", "동일한 눈 2개의 합", 2, "4~24"),
            new(HAND.TWO_PAIR, "투 페어", "투 페어", "Two Pair", "서로 다른 눈 두 쌍의 합", 3, "18~66"),
            new(HAND.THREE_KIND, "쓰리 카드", "쓰리 카드", "Three of a Kind", "동일한 눈 3개의 합", 4, "12~72"),
            new(HAND.FOUR_KIND, "포 카드", "포 카드", "Four of a Kind", "동일한 눈 4개의 합", 6, "24~144"),
            new(HAND.FULL_HOUSE, "풀 하우스", "풀 하우스", "Full House", "서로 다른 눈 3개 + 2개 전체 합", 5, "35~140"),
            new(HAND.SHORT_STRAIGHT, "숏 스트레이트", "숏 ST", "Short Straight", "연속된 서로 다른 눈 4개의 합", 5, "50~90"),
            new(HAND.LONG_STRAIGHT, "롱 스트레이트", "롱 ST", "Long Straight", "연속된 서로 다른 눈 5개의 합", 8, "120~160"),
            new(HAND.YACHT, "야추", "야추 ★", "Yacht", "동일한 눈 5개의 합 (상점 희귀 출현)", 12, "60~360"),
            new(HAND.HIGH, "하이", "하이", "High", "전체 눈 합 ≥ 20일 때 전체 합", 1, "20~30"),
            new(HAND.LOW, "로우", "로우", "Low", "전체 눈 합 ≤ 15일 때 (35 - 전체 합)", 1, "20~30")
        };

        public static readonly SpecialCellDef[] SPECIAL_CELLS =
        {
            new(SPECIAL_CELL.NONE, "일반", "", "특수 효과 없음", MidnightPalette.BORDER),
            new(SPECIAL_CELL.GOLD, "황금", "+2G", "정상 확정 시 골드 +2G 획득", MidnightPalette.GOLD),
            new(SPECIAL_CELL.AMPLIFY, "증폭", "×1.5", "해당 칸의 족보 점수 ×1.5", MidnightPalette.ROSE),
            new(SPECIAL_CELL.CROSS, "교차", "교차", "이 칸이 포함된 기본 빙고 정산마다 기록 점수 추가 지급", MidnightPalette.CYAN),
            new(SPECIAL_CELL.LUCKY, "행운", "행운", "정상 확정 시 25% 확률로 골드 +5G", MidnightPalette.GOLD),
            new(SPECIAL_CELL.ECHO, "메아리", "메아리", "유효 주사위 기본 점수 합을 한 번 더 합산", MidnightPalette.PURPLE),
            new(SPECIAL_CELL.BONUS, "보너스", "+15", "해당 칸 기본 점수 +15", MidnightPalette.CYAN)
        };

        public static readonly RelicDef[] RELICS =
        {
            new(RELIC_ID.LITTLE_GIANT, "R-D01", "작은 거인", RELIC_CATEGORY.DICE, RELIC_RARITY.COMMON, "1→8", "일반 족보 점수 계산에서 실제 눈 1을 8로 계산"),
            new(RELIC_ID.HEXAHEDRON, "R-D02", "육면체", RELIC_CATEGORY.DICE, RELIC_RARITY.COMMON, "6마다+6", "유효 주사위의 실제 눈 6마다 기본 점수 +6"),
            new(RELIC_ID.INVERSION, "R-D03", "역전", RELIC_CATEGORY.DICE, RELIC_RARITY.RARE, "7-눈", "일반 족보의 점수용 눈을 (7 - 실제 눈)으로 계산"),
            new(RELIC_ID.ODD_BLESSING, "R-D04", "홀수의 축복", RELIC_CATEGORY.DICE, RELIC_RARITY.RARE, "홀수배율+1", "유효 홀수 주사위마다 족보 배율 +1"),
            new(RELIC_ID.EVEN_BLESSING, "R-D05", "짝수의 축복", RELIC_CATEGORY.DICE, RELIC_RARITY.RARE, "짝수×2", "일반 족보의 유효 짝수 주사위 점수용 눈 2배"),
            new(RELIC_ID.IMPERFECTION, "R-D06", "불완전함", RELIC_CATEGORY.DICE, RELIC_RARITY.COMMON, "잔여합산", "일반 족보의 미사용 주사위 실제 눈도 기본 점수에 추가"),

            new(RELIC_ID.UNDERDOG, "R-H01", "약자의 반란", RELIC_CATEGORY.HAND, RELIC_RARITY.COMMON, "페어배율+3", "원 페어 족보 배율 +3"),
            new(RELIC_ID.TWINS, "R-H02", "쌍둥이", RELIC_CATEGORY.HAND, RELIC_RARITY.COMMON, "투페어+15", "투 페어 기본 점수 +15"),
            new(RELIC_ID.STRAIGHT_EDGE, "R-H03", "직선주의자", RELIC_CATEGORY.HAND, RELIC_RARITY.COMMON, "ST배율+2", "숏/롱 스트레이트 족보 배율 +2"),
            new(RELIC_ID.PERFECTIONIST, "R-H04", "완벽주의자", RELIC_CATEGORY.HAND, RELIC_RARITY.LEGENDARY, "4K·야추×2", "포 카드 또는 야추의 족보 점수 ×2"),
            new(RELIC_ID.COLLECTOR, "R-H05", "수집가", RELIC_CATEGORY.HAND, RELIC_RARITY.COMMON, "첫종류+10", "스테이지에서 처음 확정한 종류의 족보 기본 점수 +10"),
            new(RELIC_ID.TEMPERANCE, "R-H07", "절제", RELIC_CATEGORY.HAND, RELIC_RARITY.COMMON, "노리롤+3", "재굴림 없이 정상 족보 확정 시 족보 배율 +3"),

            new(RELIC_ID.ROW_ALIGN, "R-B01", "가로 정렬", RELIC_CATEGORY.BINGO, RELIC_RARITY.RARE, "가로+50%", "가로줄의 기본 빙고 보상 +50%"),
            new(RELIC_ID.COL_ALIGN, "R-B12", "수직 정렬", RELIC_CATEGORY.BINGO, RELIC_RARITY.RARE, "세로+50%", "세로줄의 기본 빙고 보상 +50%"),
            new(RELIC_ID.DIAG_LAW, "R-B02", "대각선 법칙", RELIC_CATEGORY.BINGO, RELIC_RARITY.RARE, "대각+50%", "대각선의 기본 빙고 보상 +50%"),
            new(RELIC_ID.CORNERSTONE, "R-B03", "모서리", RELIC_CATEGORY.BINGO, RELIC_RARITY.COMMON, "모서리+10", "네 모서리 칸을 직접 완성할 때 기본 점수 +10"),
            new(RELIC_ID.CENTER_AXIS, "R-B04", "중심축", RELIC_CATEGORY.BINGO, RELIC_RARITY.COMMON, "중앙배율+1", "중앙 2×2 칸을 직접 완성할 때 족보 배율 +1"),
            new(RELIC_ID.FIRST_STEP, "R-B05", "첫걸음", RELIC_CATEGORY.BINGO, RELIC_RARITY.RARE, "첫줄+100%", "스테이지 첫 기본 빙고 한 줄의 기본 보상 +100%"),
            new(RELIC_ID.JOY_OF_BINGO, "R-B15", "완성의 기쁨", RELIC_CATEGORY.BINGO, RELIC_RARITY.LEGENDARY, "첫빙고+60", "스테이지 최초 기본 빙고 완성 시 누적 점수 +60"),

            new(RELIC_ID.OVERTIME, "R-M01", "연장전", RELIC_CATEGORY.RULE, RELIC_RARITY.RARE, "리롤+1", "매 턴 기본 재굴림 횟수 +1"),
            new(RELIC_ID.FINE_TUNE, "R-M03", "미세 조정", RELIC_CATEGORY.RULE, RELIC_RARITY.COMMON, "눈+1(수동)", "스테이지당 1회, 선택한 주사위 눈 +1 (6이면 1로 순환)", true, true),
            new(RELIC_ID.ONE_MORE, "R-M09", "한 번 더", RELIC_CATEGORY.RULE, RELIC_RARITY.COMMON, "리롤+1(수동)", "스테이지당 1회, 현재 턴에 재굴림 +1 즉시 충전", true, false),

            new(RELIC_ID.SAVER, "R-E01", "저축왕", RELIC_CATEGORY.ECONOMY, RELIC_RARITY.COMMON, "이자+1~5G", "클리어 정산 시 보유 골드 5G당 +1G (최대 +5G)"),
            new(RELIC_ID.QUICK_DEAL, "R-E02", "재빠른 거래", RELIC_CATEGORY.ECONOMY, RELIC_RARITY.COMMON, "3턴남김+2G", "남은 턴이 3 이상인 상태로 클리어 시 +2G"),
            new(RELIC_ID.BARGAIN, "R-E04", "흥정", RELIC_CATEGORY.ECONOMY, RELIC_RARITY.RARE, "첫편집-1G", "상점마다 첫 유료 빙고판 편집 가격 -1G (최소 1G)"),
            new(RELIC_ID.FREE_REFRESH, "R-E05", "무료 갱신", RELIC_CATEGORY.ECONOMY, RELIC_RARITY.COMMON, "첫갱신0G", "상점마다 첫 상품 갱신 무료"),

            new(RELIC_ID.SNOWBALL, "R-G01", "눈덩이", RELIC_CATEGORY.GROWTH, RELIC_RARITY.COMMON, "빙고당+3", "기본 빙고 한 줄 완성마다 자체 기본 점수 +3 (최대 +60)", false, false, 60),
            new(RELIC_ID.COMPLETIONIST, "R-G05", "완성주의자", RELIC_CATEGORY.GROWTH, RELIC_RARITY.COMMON, "확정당+1", "정상 확정으로 칸을 채울 때마다 자체 기본 점수 +1 (최대 +60)", false, false, 60),
            new(RELIC_ID.RESEARCHER, "R-G04", "연구원", RELIC_CATEGORY.GROWTH, RELIC_RARITY.COMMON, "강화당+5", "족보 레벨업마다 자체 기본 점수 +5 (최대 +60)", false, false, 60)
        };

        public static readonly ConsumableDef[] CONSUMABLES =
        {
            new(CONSUMABLE_ID.PLUS_ONE, "증가 주사위", "눈 +1", "굴림 후 선택한 주사위 하나의 눈을 +1 (최대 6)", 3, true, true),
            new(CONSUMABLE_ID.MINUS_ONE, "감소 주사위", "눈 -1", "굴림 후 선택한 주사위 하나의 눈을 -1 (최소 1)", 3, true, true),
            new(CONSUMABLE_ID.FLIP_FACE, "반전 거울", "7 - 눈", "굴림 후 선택한 주사위 하나의 눈을 (7 - 눈)으로 반전", 3, true, true),
            new(CONSUMABLE_ID.EXTRA_REROLL, "재도전 인장", "재굴림+1", "현재 턴의 재굴림 횟수 +1", 3, false, false),
            new(CONSUMABLE_ID.EXTRA_TURN, "모래시계", "남은턴+1", "현재 스테이지 남은 턴 +1", 5, false, false),
            new(CONSUMABLE_ID.FOCUS_SCORE, "집중 주문", "기본+15", "이번 턴 일반 족보 기본 점수 +15", 3, false, true),
            new(CONSUMABLE_ID.AMP_MULT, "증폭 주문", "배율+2", "이번 턴 일반 족보 배율 +2", 3, false, true)
        };

        public static readonly BossDef[] BOSSES =
        {
            new(BOSS_TYPE.NONE, "—", "일반 스테이지", "특수 보스 규칙 없음"),
            new(BOSS_TYPE.SEALER, "P01", "봉인자", "스테이지 시작 시 무작위 2칸 봉인 (선택 및 활성화 불가)"),
            new(BOSS_TYPE.DISRUPTOR, "P02", "방해자", "매 턴 기본 재굴림 횟수 -1 (최소 0)"),
            new(BOSS_TYPE.LINE_JUDGE, "P03", "직선의 심판자", "대각선 빙고는 100%, 가로·세로 빙고는 기록 합계의 50%만 지급"),
            new(BOSS_TYPE.TIME_KEEPER, "P04", "시간 관리자", "스테이지 시작 시 진행 가능 턴 -2 (최소 1)"),
            new(BOSS_TYPE.GREED_JUDGE, "P05", "탐욕의 심판자", "이미 확정한 종류의 족보는 이후 개별 점수 50%"),
            new(BOSS_TYPE.CENTER_CONTROLLER, "P08", "중앙 통제자", "중앙 2×2 칸 정상 확정 시 개별 점수 50%"),
            new(BOSS_TYPE.GREED_KING, "P10", "탐욕의 왕", "족보 점수 ×1.5로 기록하되, 모든 기본 빙고 줄 보상은 50%만 지급")
        };

        public static readonly SkipRewardDef[] SKIP_REWARDS =
        {
            new(SKIP_REWARD.FREE_RELIC, "SK01", "유물 교환권", "다음 상점에서 진열된 일반 유물 1개 무료 구매"),
            new(SKIP_REWARD.LEVEL_UP, "SK02", "성장 기회", "현재 보드 내 Lv.5 미만 족보 중 무작위 1종 즉시 레벨업"),
            new(SKIP_REWARD.FREE_EDIT, "SK03", "무료 편집권", "다음 상점에서 족보 교체 서비스 1회 무료"),
            new(SKIP_REWARD.EXTRA_TURN, "SK04", "추가 기회", "다음 실제 도전 스테이지의 진행 턴 +1"),
            new(SKIP_REWARD.RARE_GUARANTEE, "SK05", "희귀한 발견", "다음 상점 첫 진열에 희귀(R) 유물 1개 이상 보장"),
            new(SKIP_REWARD.INVESTMENT, "SK06", "선행 투자", "다음 실제 도전 스테이지 클리어 기본 보상 +5G")
        };

        public static HandDef GetHand(HAND hand) => HANDS[(int)hand];
        public static SpecialCellDef GetSpecial(SPECIAL_CELL type) => SPECIAL_CELLS[(int)type];
        public static RelicDef GetRelic(RELIC_ID id) => RELICS[(int)id];
        public static ConsumableDef GetConsumable(CONSUMABLE_ID id) => CONSUMABLES[(int)id];
        public static BossDef GetBoss(BOSS_TYPE type) => BOSSES[(int)type];
        public static SkipRewardDef GetSkip(SKIP_REWARD type) => SKIP_REWARDS[(int)type];

        public static string CategoryKo(RELIC_CATEGORY cat) => cat switch
        {
            RELIC_CATEGORY.DICE => "주사위",
            RELIC_CATEGORY.HAND => "족보",
            RELIC_CATEGORY.BINGO => "빙고",
            RELIC_CATEGORY.RULE => "규칙",
            RELIC_CATEGORY.ECONOMY => "경제",
            RELIC_CATEGORY.GROWTH => "성장형",
            _ => "기타"
        };
    }
}
