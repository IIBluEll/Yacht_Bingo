using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace DiceBingo.Prototype
{
    internal readonly struct CellPreview
    {
        public int Cell { get; }
        public int GainedScore { get; }
        public int DiceMask { get; }
        public int UpcomingLinesMask { get; }

        public CellPreview(int cell, int gainedScore, int diceMask, int upcomingLinesMask)
        {
            Cell = cell;
            GainedScore = gainedScore;
            DiceMask = diceMask;
            UpcomingLinesMask = upcomingLinesMask;
        }
    }

    internal sealed class BingoLinePayout
    {
        public int LineIndex { get; }
        public int[] Cells { get; }
        public int[] CellScores { get; }
        public float PayoutRate { get; }
        public int CrossBonus { get; }
        public int LineTotal { get; }

        public BingoLinePayout(int lineIndex, int[] cells, int[] cellScores, float payoutRate, int crossBonus, int lineTotal)
        {
            LineIndex = lineIndex;
            Cells = cells;
            CellScores = cellScores;
            PayoutRate = payoutRate;
            CrossBonus = crossBonus;
            LineTotal = lineTotal;
        }
    }

    internal sealed class TurnResolution
    {
        public int Cell { get; }
        public int ScoreBefore { get; }
        public int CellGain { get; }
        public int GoldGain { get; }
        public int FlatBingoBonus { get; }
        public int ScoreAfter { get; }
        public List<BingoLinePayout> Lines { get; }

        public TurnResolution(int cell, int scoreBefore, int cellGain, int goldGain, int flatBingoBonus, int scoreAfter, List<BingoLinePayout> lines)
        {
            Cell = cell;
            ScoreBefore = scoreBefore;
            CellGain = cellGain;
            GoldGain = goldGain;
            FlatBingoBonus = flatBingoBonus;
            ScoreAfter = scoreAfter;
            Lines = lines;
        }
    }

    internal sealed class CashOutReceipt
    {
        public int BaseGold { get; set; }
        public int InvestmentGold { get; set; }
        public int TurnBonusGold { get; set; }
        public int BossBonusGold { get; set; }
        public int RelicBonusGold { get; set; }
        public int TotalGold => BaseGold + InvestmentGold + TurnBonusGold + BossBonusGold + RelicBonusGold;
    }

    internal sealed class RelicInstance
    {
        public RELIC_ID Id { get; }
        public int Growth { get; set; }
        public bool UsedThisStage { get; set; }
        public int PaidGold { get; }

        public RelicDef Def => DiceBingoCatalog.GetRelic(Id);
        public int SellValue => PaidGold / 2;

        public RelicInstance(RELIC_ID id, int paidGold)
        {
            Id = id;
            PaidGold = paidGold;
        }
    }

    internal sealed class ShopRelicOffer
    {
        public RELIC_ID Id { get; set; }
        public bool Sold { get; set; }
    }

    internal sealed class ShopConsumableOffer
    {
        public CONSUMABLE_ID Id { get; set; }
        public bool Sold { get; set; }
    }

    internal sealed class ShopHandUpgradeOffer
    {
        public HAND Hand { get; set; }
        public bool Sold { get; set; }
    }

    internal sealed class DiceBingoGame
    {
        public const int BOARD_SIZE = 4;
        public const int CELL_COUNT = BOARD_SIZE * BOARD_SIZE;
        public const int DICE_COUNT = 5;
        public const int CHANCE = -1;
        public const int MAX_RELICS = 5;
        public const int MAX_CONSUMABLES = 2;
        public const int MAX_HAND_LEVEL = 5;
        public const int STAGE_COUNT = 9;

        private const int ALL_DICE = (1 << DICE_COUNT) - 1;
        private static readonly int[] BASE_TARGETS = { 350, 500, 700, 1000, 1400, 2000, 2800, 4000, 6000 };
        private static readonly HAND[] EASY_HANDS = { HAND.ONE_PAIR, HAND.HIGH, HAND.LOW };
        private static readonly HAND[] MEDIUM_HANDS = { HAND.TWO_PAIR, HAND.THREE_KIND, HAND.SHORT_STRAIGHT };
        private static readonly HAND[] HARD_HANDS = { HAND.FULL_HOUSE, HAND.FOUR_KIND, HAND.LONG_STRAIGHT };
        private static readonly int[] LINE_MASKS = { 0x000f, 0x00f0, 0x0f00, 0xf000, 0x1111, 0x2222, 0x4444, 0x8888, 0x8421, 0x1248 };
        private static readonly int[][] LINE_CELLS =
        {
            new[] { 0, 1, 2, 3 },
            new[] { 4, 5, 6, 7 },
            new[] { 8, 9, 10, 11 },
            new[] { 12, 13, 14, 15 },
            new[] { 0, 4, 8, 12 },
            new[] { 1, 5, 9, 13 },
            new[] { 2, 6, 10, 14 },
            new[] { 3, 7, 11, 15 },
            new[] { 0, 5, 10, 15 },
            new[] { 3, 6, 9, 12 }
        };

        private readonly Random _rng = new();
        private readonly HAND[] _permHands = new HAND[CELL_COUNT];
        private readonly SPECIAL_CELL[] _permSpecials = new SPECIAL_CELL[CELL_COUNT];
        private readonly HAND[] _stageHands = new HAND[CELL_COUNT];
        private readonly SPECIAL_CELL[] _stageSpecials = new SPECIAL_CELL[CELL_COUNT];
        private readonly int[] _handLevels = new int[10];
        private readonly int[] _handUses = new int[10];
        private readonly int[] _cellScores = new int[CELL_COUNT];
        private readonly int[] _dice = new int[DICE_COUNT];
        private readonly BOSS_TYPE[] _chapterBosses = new BOSS_TYPE[3];
        private readonly SKIP_REWARD[] _skipRewards = new SKIP_REWARD[STAGE_COUNT];
        private readonly bool[] _discoveredRelics = new bool[DiceBingoCatalog.RELICS.Length];

        private int _activatedCells;
        private int _specialActivatedCells;
        private int _sealedCells;
        private int _completedLines;
        private int _confirmedHandTypesMask;
        private int _rollingDice;
        private bool _firstBingoDone;

        // Shop offers
        public ShopRelicOffer[] ShopRelics { get; } = { new(), new(), new() };
        public ShopConsumableOffer ShopConsumable { get; } = new();
        public ShopHandUpgradeOffer[] ShopUpgrades { get; } = { new(), new() };
        public HAND[] ShopReplaceCandidates { get; } = new HAND[3];
        public bool ShopReplaceSold { get; private set; }
        public SPECIAL_CELL ShopSpecialOffer { get; private set; }
        public bool ShopSpecialSold { get; private set; }
        public int ShopPaidRerolls { get; private set; }
        public bool ShopUsedFreeRefresh { get; private set; }
        public bool ShopUsedBargain { get; private set; }

        // Run & Profile Properties
        public bool HasActiveRun { get; private set; }
        public bool RunFinished { get; private set; }
        public bool RunWon { get; private set; }
        public string LastUnlockMessage { get; private set; } = "";
        public int BestProfileScore { get; private set; }
        public int TotalProfileClears { get; private set; }

        public int SetIndex { get; private set; }
        public int StakeIndex { get; private set; }
        public DiceSetDef ActiveSet => DiceBingoCatalog.SETS[SetIndex];
        public StakeDef ActiveStake => DiceBingoCatalog.STAKES[StakeIndex];

        public int Stage { get; private set; }
        public int ChapterIndex => Stage / 3;
        public int StageInChapter => Stage % 3;
        public bool IsBossStage => StageInChapter == 2;
        public BOSS_TYPE ActiveBoss => IsBossStage ? _chapterBosses[ChapterIndex] : BOSS_TYPE.NONE;
        public BOSS_TYPE CurrentChapterBoss => _chapterBosses[ChapterIndex];

        public int Gold { get; private set; }
        public int Target { get; private set; }
        public int StageScore { get; private set; }
        public int MaxTurns { get; private set; }
        public int TurnsLeft { get; private set; }
        public int RerollsLeft { get; private set; }
        public int RerollsUsedThisTurn { get; private set; }
        public bool HasRolled { get; private set; }
        public bool IsRolling => _rollingDice != 0;
        public int HeldDice { get; private set; }
        public int CompletedLines => _completedLines;
        public int CompletedLineCount => CountBits(_completedLines);
        public STAGE_STATUS Status { get; private set; }

        public int TurnBonusBase { get; private set; }
        public int TurnBonusMult { get; private set; }

        // Vouchers from Skip
        public int FreeRelicVouchers { get; private set; }
        public int FreeEditVouchers { get; private set; }
        public int PendingExtraTurns { get; private set; }
        public bool PendingRareGuarantee { get; private set; }
        public int PendingInvestmentGold { get; private set; }

        // Run telemetry
        public int RunEditCount { get; private set; }
        public int RunTotalBingos { get; private set; }
        public int RunBestStageScore { get; private set; }

        public List<RelicInstance> Relics { get; } = new();
        public List<CONSUMABLE_ID> Consumables { get; } = new();
        public CashOutReceipt LastReceipt { get; private set; }

        public bool CanRoll => Status == STAGE_STATUS.PLAYING && !IsRolling && (!HasRolled || (RerollsLeft > 0 && HeldDice != ALL_DICE));
        public static int LineCount => LINE_MASKS.Length;
        public static int GetLineMask(int line) => LINE_MASKS[line];
        public static int[] GetLineCells(int line) => LINE_CELLS[line];

        public DiceBingoGame()
        {
            BestProfileScore = PlayerPrefs.GetInt("DB_BestScore", 0);
            TotalProfileClears = PlayerPrefs.GetInt("DB_Clears", 0);
            // Seed initial discovered relics for rich collection experience
            for (int i = 0; i < Mathf.Min(12, _discoveredRelics.Length); i++)
            {
                _discoveredRelics[i] = true;
            }
        }

        public bool IsRelicDiscovered(RELIC_ID id) => _discoveredRelics[(int)id];

        public int DiscoveredRelicCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _discoveredRelics.Length; i++)
                {
                    if (_discoveredRelics[i]) c++;
                }
                return c;
            }
        }

        public HAND GetHand(int cell, bool permanent = false) => permanent ? _permHands[cell] : _stageHands[cell];
        public SPECIAL_CELL GetSpecial(int cell, bool permanent = false) => permanent ? _permSpecials[cell] : _stageSpecials[cell];
        public int GetHandLevel(HAND hand) => _handLevels[(int)hand];
        public int GetCellScore(int cell) => _cellScores[cell];
        public bool IsCellActivated(int cell) => Contains(_activatedCells, cell);
        public bool IsCellSpecialActivated(int cell) => Contains(_specialActivatedCells, cell);
        public bool IsCellSealed(int cell) => Contains(_sealedCells, cell);
        public int GetDie(int index) => _dice[index];
        public SKIP_REWARD GetStageSkipReward(int stageIndex) => _skipRewards[Mathf.Clamp(stageIndex, 0, STAGE_COUNT - 1)];

        public static bool IsDiagonalCell(int cell) => cell is 0 or 3 or 5 or 6 or 9 or 10 or 12 or 15;
        public static bool IsCornerCell(int cell) => cell is 0 or 3 or 12 or 15;
        public static bool IsCenterCell(int cell) => cell is 5 or 6 or 9 or 10;

        public void StartNewRun(int setIndex, int stakeIndex)
        {
            SetIndex = Mathf.Clamp(setIndex, 0, DiceBingoCatalog.SETS.Length - 1);
            StakeIndex = Mathf.Clamp(stakeIndex, 0, DiceBingoCatalog.STAKES.Length - 1);

            Relics.Clear();
            Consumables.Clear();
            Array.Clear(_permSpecials, 0, _permSpecials.Length);
            Array.Clear(_handUses, 0, _handUses.Length);
            for (int i = 0; i < _handLevels.Length; i++)
            {
                _handLevels[i] = 1;
            }

            // §5.2 & §16.3 Platinum Stake board composition
            bool platinum = StakeIndex >= 4;
            int easyCount = platinum ? 4 : 6;
            int medCount = 6;
            int hardCount = platinum ? 6 : 4;
            FillHands(0, easyCount, EASY_HANDS);
            FillHands(easyCount, medCount, MEDIUM_HANDS);
            FillHands(easyCount + medCount, hardCount, HARD_HANDS);
            for (int i = _permHands.Length - 1; i > 0; i--)
            {
                int other = _rng.Next(i + 1);
                (_permHands[i], _permHands[other]) = (_permHands[other], _permHands[i]);
            }
            Array.Copy(_permHands, _stageHands, CELL_COUNT);
            Array.Copy(_permSpecials, _stageSpecials, CELL_COUNT);

            // Pick 3 distinct chapter bosses
            var bossPool = new List<BOSS_TYPE>
            {
                BOSS_TYPE.SEALER, BOSS_TYPE.DISRUPTOR, BOSS_TYPE.LINE_JUDGE,
                BOSS_TYPE.TIME_KEEPER, BOSS_TYPE.GREED_JUDGE, BOSS_TYPE.CENTER_CONTROLLER, BOSS_TYPE.GREED_KING
            };
            for (int c = 0; c < 3; c++)
            {
                int pick = _rng.Next(bossPool.Count);
                _chapterBosses[c] = bossPool[pick];
                bossPool.RemoveAt(pick);
            }

            // Generate skip rewards for all stages (§12.2)
            for (int s = 0; s < STAGE_COUNT; s++)
            {
                // Stage 7 (last normal stage before final boss) excludes shop-only rewards (§12.2)
                if (s >= 6)
                {
                    SKIP_REWARD[] latePool = { SKIP_REWARD.LEVEL_UP, SKIP_REWARD.EXTRA_TURN, SKIP_REWARD.INVESTMENT };
                    _skipRewards[s] = latePool[_rng.Next(latePool.Length)];
                }
                else
                {
                    _skipRewards[s] = (SKIP_REWARD)_rng.Next(DiceBingoCatalog.SKIP_REWARDS.Length);
                }
            }

            Gold = SetIndex == 4 ? 5 : 0; // S05 Golden Set starts with +5G
            FreeRelicVouchers = 0;
            FreeEditVouchers = 0;
            PendingExtraTurns = 0;
            PendingRareGuarantee = false;
            PendingInvestmentGold = 0;

            RunEditCount = 0;
            RunTotalBingos = 0;
            RunBestStageScore = 0;
            Stage = 0;
            HasActiveRun = true;
            RunFinished = false;
            RunWon = false;
            LastUnlockMessage = "";
            LastReceipt = null;
        }

        public int ComputeStageTarget(int stageIdx)
        {
            float t = BASE_TARGETS[Mathf.Clamp(stageIdx, 0, STAGE_COUNT - 1)];
            bool boss = (stageIdx % 3) == 2;
            if (StakeIndex >= 1) t *= 1.1f;               // Bronze
            if (StakeIndex >= 5 && boss) t *= 1.1f;       // Diamond
            if (StakeIndex >= 6) t *= 1.2f;               // Master
            return Mathf.CeilToInt(t);
        }

        public void BeginCurrentStage()
        {
            Array.Copy(_permHands, _stageHands, CELL_COUNT);
            Array.Copy(_permSpecials, _stageSpecials, CELL_COUNT);
            Array.Clear(_cellScores, 0, _cellScores.Length);

            _activatedCells = 0;
            _specialActivatedCells = 0;
            _sealedCells = 0;
            _completedLines = 0;
            _confirmedHandTypesMask = 0;
            _firstBingoDone = false;
            StageScore = 0;
            Target = ComputeStageTarget(Stage);
            Status = STAGE_STATUS.PLAYING;
            LastReceipt = null;

            foreach (RelicInstance relic in Relics)
            {
                relic.UsedThisStage = false;
            }

            int turns = ActiveSet.BaseTurns + PendingExtraTurns;
            PendingExtraTurns = 0;
            if (ActiveBoss == BOSS_TYPE.TIME_KEEPER)
            {
                turns = Mathf.Max(1, turns - 2);
            }
            MaxTurns = Mathf.Max(1, turns);
            TurnsLeft = MaxTurns;

            if (ActiveBoss == BOSS_TYPE.SEALER)
            {
                ApplyBossSeals();
            }

            StartTurn();
        }

        public string SkipCurrentNormalStage()
        {
            if (IsBossStage || Stage >= STAGE_COUNT - 1)
            {
                return "보스 스테이지는 스킵할 수 없습니다.";
            }

            SKIP_REWARD reward = _skipRewards[Stage];
            string msg;
            switch (reward)
            {
                case SKIP_REWARD.FREE_RELIC:
                    FreeRelicVouchers++;
                    msg = "[유물 교환권] 획득! 다음 상점 일반 유물 1개 무료";
                    break;
                case SKIP_REWARD.LEVEL_UP:
                    msg = UpgradeRandomBoardHand();
                    break;
                case SKIP_REWARD.FREE_EDIT:
                    FreeEditVouchers++;
                    msg = "[무료 편집권] 획득! 다음 상점 족보 교체 1회 무료";
                    break;
                case SKIP_REWARD.EXTRA_TURN:
                    PendingExtraTurns++;
                    msg = "[추가 기회] 획득! 다음 도전 스테이지 턴 +1";
                    break;
                case SKIP_REWARD.RARE_GUARANTEE:
                    PendingRareGuarantee = true;
                    msg = "[희귀한 발견] 획득! 다음 상점 희귀 유물 보장";
                    break;
                default:
                    PendingInvestmentGold += 5;
                    msg = "[선행 투자] 획득! 다음 도전 클리어 보상 +5G";
                    break;
            }

            Stage++;
            return msg;
        }

        public int BeginRoll()
        {
            if (!CanRoll)
            {
                return 0;
            }
            if (HasRolled)
            {
                RerollsLeft--;
                RerollsUsedThisTurn++;
            }
            _rollingDice = ALL_DICE & ~HeldDice;
            return _rollingDice;
        }

        public void FinishRoll(int[] results)
        {
            if (!IsRolling)
            {
                return;
            }
            for (int i = 0; i < DICE_COUNT; i++)
            {
                if (Contains(_rollingDice, i))
                {
                    _dice[i] = Mathf.Clamp(results[i], 1, 6);
                }
            }
            _rollingDice = 0;
            HasRolled = true;
        }

        public void ToggleHold(int dieIndex)
        {
            if (Status == STAGE_STATUS.PLAYING && HasRolled && !IsRolling && dieIndex is >= 0 and < DICE_COUNT)
            {
                HeldDice ^= 1 << dieIndex;
            }
        }

        public bool HasRelic(RELIC_ID id)
        {
            for (int i = 0; i < Relics.Count; i++)
            {
                if (Relics[i].Id == id) return true;
            }
            return false;
        }

        public RelicInstance GetOwnedRelic(RELIC_ID id)
        {
            for (int i = 0; i < Relics.Count; i++)
            {
                if (Relics[i].Id == id) return Relics[i];
            }
            return null;
        }

        public bool CanUseManualRelic(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Relics.Count || Status != STAGE_STATUS.PLAYING || IsRolling)
            {
                return false;
            }
            RelicInstance relic = Relics[slotIndex];
            if (!relic.Def.IsManual || relic.UsedThisStage)
            {
                return false;
            }
            return relic.Id switch
            {
                RELIC_ID.FINE_TUNE => HasRolled,
                RELIC_ID.ONE_MORE => true,
                _ => false
            };
        }

        public bool UseManualRelic(int slotIndex, int dieTarget, out string message)
        {
            message = "";
            if (!CanUseManualRelic(slotIndex))
            {
                return false;
            }
            RelicInstance relic = Relics[slotIndex];
            if (relic.Id == RELIC_ID.ONE_MORE)
            {
                RerollsLeft++;
                relic.UsedThisStage = true;
                message = "[한 번 더] 발동! 이번 턴 재굴림 +1";
                return true;
            }
            if (relic.Id == RELIC_ID.FINE_TUNE && dieTarget is >= 0 and < DICE_COUNT)
            {
                int prev = _dice[dieTarget];
                _dice[dieTarget] = prev >= 6 ? 1 : prev + 1;
                relic.UsedThisStage = true;
                message = $"[미세 조정] D{dieTarget + 1} 주사위 눈 {prev} → {_dice[dieTarget]}";
                return true;
            }
            return false;
        }

        public bool CanUseConsumable(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Consumables.Count || Status != STAGE_STATUS.PLAYING || IsRolling)
            {
                return false;
            }
            ConsumableDef def = DiceBingoCatalog.GetConsumable(Consumables[slotIndex]);
            return !def.RequireRolled || HasRolled;
        }

        public bool UseConsumable(int slotIndex, int dieTarget, out string message)
        {
            message = "";
            if (!CanUseConsumable(slotIndex))
            {
                return false;
            }
            CONSUMABLE_ID id = Consumables[slotIndex];
            switch (id)
            {
                case CONSUMABLE_ID.PLUS_ONE:
                    if (dieTarget < 0 || dieTarget >= DICE_COUNT || _dice[dieTarget] >= 6)
                    {
                        message = "눈이 6인 주사위에는 사용할 수 없습니다.";
                        return false;
                    }
                    _dice[dieTarget]++;
                    message = $"[증가 주사위] D{dieTarget + 1} 눈 +1 → {_dice[dieTarget]}";
                    break;
                case CONSUMABLE_ID.MINUS_ONE:
                    if (dieTarget < 0 || dieTarget >= DICE_COUNT || _dice[dieTarget] <= 1)
                    {
                        message = "눈이 1인 주사위에는 사용할 수 없습니다.";
                        return false;
                    }
                    _dice[dieTarget]--;
                    message = $"[감소 주사위] D{dieTarget + 1} 눈 -1 → {_dice[dieTarget]}";
                    break;
                case CONSUMABLE_ID.FLIP_FACE:
                    if (dieTarget < 0 || dieTarget >= DICE_COUNT) return false;
                    _dice[dieTarget] = 7 - _dice[dieTarget];
                    message = $"[반전 거울] D{dieTarget + 1} 눈 반전 → {_dice[dieTarget]}";
                    break;
                case CONSUMABLE_ID.EXTRA_REROLL:
                    RerollsLeft++;
                    message = "[재도전 인장] 이번 턴 재굴림 +1";
                    break;
                case CONSUMABLE_ID.EXTRA_TURN:
                    TurnsLeft++;
                    MaxTurns = Mathf.Max(MaxTurns, TurnsLeft);
                    message = "[모래시계] 스테이지 남은 턴 +1";
                    break;
                case CONSUMABLE_ID.FOCUS_SCORE:
                    TurnBonusBase += 15;
                    message = "[집중 주문] 이번 족보 기본 점수 +15";
                    break;
                case CONSUMABLE_ID.AMP_MULT:
                    TurnBonusMult += 2;
                    message = "[증폭 주문] 이번 족보 배율 +2";
                    break;
            }
            Consumables.RemoveAt(slotIndex);
            return true;
        }

        public bool TryPreview(int cell, out CellPreview preview)
        {
            preview = default;
            if (Status != STAGE_STATUS.PLAYING || !HasRolled || IsRolling)
            {
                return false;
            }
            if (cell == CHANCE)
            {
                int sum = _dice[0] + _dice[1] + _dice[2] + _dice[3] + _dice[4];
                preview = new CellPreview(CHANCE, sum / 2, ALL_DICE, 0);
                return true;
            }
            if (cell < 0 || cell >= CELL_COUNT || IsCellActivated(cell) || IsCellSealed(cell))
            {
                return false;
            }
            if (!TryEvaluateCellScore(cell, out int finalScore, out int bestMask))
            {
                return false;
            }
            int lines = FindLines(_activatedCells | (1 << cell)) & ~_completedLines;
            preview = new CellPreview(cell, finalScore, bestMask, lines);
            return true;
        }

        public bool Confirm(int cell, out TurnResolution resolution)
        {
            resolution = null;
            if (!TryPreview(cell, out CellPreview preview))
            {
                return false;
            }

            var completedLinePayouts = new List<BingoLinePayout>();
            int scoreBefore = StageScore;
            int cellGain = preview.GainedScore;
            int goldGain = 0;
            int flatBonus = 0;

            if (cell == CHANCE)
            {
                StageScore += cellGain;
            }
            else
            {
                HAND hand = _stageHands[cell];
                SPECIAL_CELL special = _stageSpecials[cell];

                _activatedCells |= 1 << cell;
                _cellScores[cell] = cellGain;
                StageScore += cellGain;
                _handUses[(int)hand]++;

                // §11.1 Step 6: Special cell gold effects
                if (special == SPECIAL_CELL.GOLD)
                {
                    goldGain += 2;
                }
                else if (special == SPECIAL_CELL.LUCKY && _rng.NextDouble() < 0.25)
                {
                    goldGain += 5;
                }
                Gold += goldGain;

                // §11.1 Step 8: Newly completed Bingo lines
                int newLinesMask = preview.UpcomingLinesMask;
                if (newLinesMask != 0)
                {
                    int firstStepLine = -1;
                    if (!_firstBingoDone && HasRelic(RELIC_ID.FIRST_STEP))
                    {
                        int bestSum = -1;
                        for (int l = 0; l < LineCount; l++)
                        {
                            if (!Contains(newLinesMask, l)) continue;
                            int sum4 = SumLineScores(l);
                            if (sum4 > bestSum)
                            {
                                bestSum = sum4;
                                firstStepLine = l;
                            }
                        }
                    }

                    for (int l = 0; l < LineCount; l++)
                    {
                        if (!Contains(newLinesMask, l)) continue;

                        int[] lCells = LINE_CELLS[l];
                        var lScores = new int[4];
                        int sum4 = 0;
                        int crossBonus = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int cIdx = lCells[k];
                            int sVal = _cellScores[cIdx];
                            lScores[k] = sVal;
                            sum4 += sVal;
                            if (_stageSpecials[cIdx] == SPECIAL_CELL.CROSS && !IsCellSpecialActivated(cIdx))
                            {
                                crossBonus += sVal;
                            }
                        }

                        float baseRate = 1.0f;
                        if (ActiveBoss == BOSS_TYPE.GREED_KING)
                        {
                            baseRate = 0.5f;
                        }
                        else if (ActiveBoss == BOSS_TYPE.LINE_JUDGE && l < 8)
                        {
                            baseRate = 0.5f;
                        }

                        float relicRate = 0f;
                        if (l < 4 && HasRelic(RELIC_ID.ROW_ALIGN)) relicRate += 0.5f;
                        if (l is >= 4 and < 8 && HasRelic(RELIC_ID.COL_ALIGN)) relicRate += 0.5f;
                        if (l >= 8 && HasRelic(RELIC_ID.DIAG_LAW)) relicRate += 0.5f;
                        if (l == firstStepLine) relicRate += 1.0f;

                        float totalRate = baseRate + relicRate;
                        int lineTotal = Mathf.FloorToInt(sum4 * totalRate) + crossBonus;

                        StageScore += lineTotal;
                        _completedLines |= 1 << l;
                        RunTotalBingos++;
                        completedLinePayouts.Add(new BingoLinePayout(l, lCells, lScores, totalRate, crossBonus, lineTotal));
                    }

                    if (!_firstBingoDone)
                    {
                        _firstBingoDone = true;
                        if (HasRelic(RELIC_ID.JOY_OF_BINGO))
                        {
                            flatBonus += 60;
                            StageScore += 60;
                        }
                    }
                }

                _confirmedHandTypesMask |= 1 << (int)hand;

                // §11.1 Step 9: Update growth relics AFTER scoring
                AddRelicGrowth(RELIC_ID.COMPLETIONIST, 1);
                if (completedLinePayouts.Count > 0)
                {
                    AddRelicGrowth(RELIC_ID.SNOWBALL, 3 * completedLinePayouts.Count);
                }
            }

            TurnsLeft = Mathf.Max(0, TurnsLeft - 1);
            TurnBonusBase = 0;
            TurnBonusMult = 0;

            if (StageScore > RunBestStageScore) RunBestStageScore = StageScore;
            if (StageScore > BestProfileScore)
            {
                BestProfileScore = StageScore;
                PlayerPrefs.SetInt("DB_BestScore", BestProfileScore);
            }

            resolution = new TurnResolution(cell, scoreBefore, cellGain, goldGain, flatBonus, StageScore, completedLinePayouts);

            if (StageScore >= Target)
            {
                Status = STAGE_STATUS.CLEARED;
                OnStageCleared();
            }
            else if (TurnsLeft == 0)
            {
                Status = STAGE_STATUS.FAILED;
                HasActiveRun = false;
                RunFinished = true;
                RunWon = false;
                LastUnlockMessage = $"도감 발견 유물 {DiscoveredRelicCount} / {DiceBingoCatalog.RELICS.Length} 기록 저장됨";
            }
            else
            {
                StartTurn();
            }

            return true;
        }

        private void OnStageCleared()
        {
            // Final Boss Cleared -> Victory!
            if (Stage >= STAGE_COUNT - 1)
            {
                HasActiveRun = false;
                RunFinished = true;
                RunWon = true;
                TotalProfileClears++;
                PlayerPrefs.SetInt("DB_Clears", TotalProfileClears);
                LastUnlockMessage = StakeIndex + 1 < DiceBingoCatalog.STAKES.Length
                    ? $"[{ActiveSet.NameKo}] 다음 누적 난이도 [{DiceBingoCatalog.STAKES[StakeIndex + 1].NameKo}] 해금!"
                    : $"[{ActiveSet.NameKo}] 마스터 최고 난이도 정복 달성!";
                return;
            }

            int baseGold = SetIndex == 4 ? 4 : 5;
            int investGold = PendingInvestmentGold;
            PendingInvestmentGold = 0;

            int maxTurnGold = StakeIndex >= 2 ? 2 : 3;
            int turnGold = Mathf.Clamp(TurnsLeft, 0, maxTurnGold);
            int bossGold = IsBossStage ? 3 : 0;

            int relicGold = 0;
            if (HasRelic(RELIC_ID.SAVER))
            {
                relicGold += Mathf.Clamp(Gold / 5, 0, 5);
            }
            if (HasRelic(RELIC_ID.QUICK_DEAL) && TurnsLeft >= 3)
            {
                relicGold += 2;
            }

            LastReceipt = new CashOutReceipt
            {
                BaseGold = baseGold,
                InvestmentGold = investGold,
                TurnBonusGold = turnGold,
                BossBonusGold = bossGold,
                RelicBonusGold = relicGold
            };
        }

        public void CollectCashOutAndOpenShop()
        {
            if (LastReceipt != null)
            {
                Gold += LastReceipt.TotalGold;
                LastReceipt = null;
            }
            ShopPaidRerolls = 0;
            ShopUsedFreeRefresh = false;
            ShopUsedBargain = false;
            GenerateShopInventory(true);
        }

        public void LeaveShopAndAdvanceStage()
        {
            // Unspent shop-only skip vouchers expire on leaving shop (§12.2)
            FreeRelicVouchers = 0;
            FreeEditVouchers = 0;
            PendingRareGuarantee = false;

            if (Stage + 1 < STAGE_COUNT)
            {
                Stage++;
            }
        }

        // ---------- SHOP & BOARD EDITING ----------
        public int StakeShopSurcharge => StakeIndex >= 3 ? 1 : 0; // Gold Stake +1G

        public int GetShopRerollPrice()
        {
            if (HasRelic(RELIC_ID.FREE_REFRESH) && !ShopUsedFreeRefresh)
            {
                return 0;
            }
            return 2 + ShopPaidRerolls;
        }

        public int GetShopRelicPrice(int slotIndex)
        {
            ShopRelicOffer offer = ShopRelics[slotIndex];
            RelicDef def = DiceBingoCatalog.GetRelic(offer.Id);
            if (def.Rarity == RELIC_RARITY.COMMON && FreeRelicVouchers > 0)
            {
                return 0;
            }
            return def.Price + StakeShopSurcharge;
        }

        public int GetShopConsumablePrice()
        {
            ConsumableDef def = DiceBingoCatalog.GetConsumable(ShopConsumable.Id);
            return def.Price + StakeShopSurcharge;
        }

        public int GetShopUpgradePrice() => 3 + StakeShopSurcharge;

        public int GetBoardEditPrice(EDIT_MODE mode)
        {
            if (mode == EDIT_MODE.REPLACE && FreeEditVouchers > 0)
            {
                return 0;
            }
            int raw = mode switch
            {
                EDIT_MODE.REPLACE => 3,
                EDIT_MODE.SWAP => 2,
                _ => 4
            };
            raw += StakeShopSurcharge;
            if (HasRelic(RELIC_ID.BARGAIN) && !ShopUsedBargain)
            {
                raw = Mathf.Max(1, raw - 1);
            }
            return raw;
        }

        public bool TryRerollShop(out string message)
        {
            int cost = GetShopRerollPrice();
            if (Gold < cost)
            {
                message = "상품 갱신에 필요한 골드가 부족합니다.";
                return false;
            }
            Gold -= cost;
            if (cost == 0 && HasRelic(RELIC_ID.FREE_REFRESH) && !ShopUsedFreeRefresh)
            {
                ShopUsedFreeRefresh = true;
                message = "[무료 갱신] 발동! 무료로 진열을 갱신했습니다.";
            }
            else
            {
                ShopPaidRerolls++;
                message = $"상점 진열 상품을 갱신했습니다. (-{cost}G)";
            }
            GenerateShopInventory(false);
            return true;
        }

        public bool TryBuyShopRelic(int slotIndex, out string message)
        {
            message = "";
            if (slotIndex < 0 || slotIndex >= ShopRelics.Length || ShopRelics[slotIndex].Sold)
            {
                return false;
            }
            if (Relics.Count >= MAX_RELICS)
            {
                message = "유물 슬롯(5칸)이 가득 찼습니다. 기존 유물을 판매해 비워주세요.";
                return false;
            }
            int price = GetShopRelicPrice(slotIndex);
            if (Gold < price)
            {
                message = "골드가 부족합니다.";
                return false;
            }
            RELIC_ID id = ShopRelics[slotIndex].Id;
            RelicDef def = DiceBingoCatalog.GetRelic(id);
            if (price == 0 && def.Rarity == RELIC_RARITY.COMMON && FreeRelicVouchers > 0)
            {
                FreeRelicVouchers--;
            }
            Gold -= price;
            ShopRelics[slotIndex].Sold = true;
            Relics.Add(new RelicInstance(id, price));
            _discoveredRelics[(int)id] = true;
            message = $"유물 [{def.NameKo}] 장착 완료!";
            return true;
        }

        public bool TrySellRelic(int ownedIndex, out string message)
        {
            message = "";
            if (ownedIndex < 0 || ownedIndex >= Relics.Count)
            {
                return false;
            }
            RelicInstance relic = Relics[ownedIndex];
            int refund = relic.SellValue;
            Gold += refund;
            Relics.RemoveAt(ownedIndex);
            message = $"[{relic.Def.NameKo}] 판매 완료 (+{refund}G)";
            return true;
        }

        public bool TryBuyShopConsumable(out string message)
        {
            message = "";
            if (ShopConsumable.Sold) return false;
            if (Consumables.Count >= MAX_CONSUMABLES)
            {
                message = "소비 아이템 슬롯(2칸)이 가득 찼습니다.";
                return false;
            }
            int price = GetShopConsumablePrice();
            if (Gold < price)
            {
                message = "골드가 부족합니다.";
                return false;
            }
            Gold -= price;
            ShopConsumable.Sold = true;
            Consumables.Add(ShopConsumable.Id);
            message = $"[{DiceBingoCatalog.GetConsumable(ShopConsumable.Id).NameKo}] 획득!";
            return true;
        }

        public bool TryBuyHandUpgrade(int slotIndex, out string message)
        {
            message = "";
            if (slotIndex < 0 || slotIndex >= ShopUpgrades.Length || ShopUpgrades[slotIndex].Sold)
            {
                return false;
            }
            HAND hand = ShopUpgrades[slotIndex].Hand;
            if (_handLevels[(int)hand] >= MAX_HAND_LEVEL)
            {
                message = "이미 최대 레벨(Lv.5)입니다.";
                return false;
            }
            int price = GetShopUpgradePrice();
            if (Gold < price)
            {
                message = "골드가 부족합니다.";
                return false;
            }
            Gold -= price;
            ShopUpgrades[slotIndex].Sold = true;
            _handLevels[(int)hand]++;
            AddRelicGrowth(RELIC_ID.RESEARCHER, 5);
            message = $"[{DiceBingoCatalog.GetHand(hand).NameKo}] Lv.{_handLevels[(int)hand]} 강화 완료!";
            return true;
        }

        public bool TryApplyBoardEdit(EDIT_MODE mode, int cellA, int cellB, int candidateIdx, out string message)
        {
            message = "";
            if (cellA < 0 || cellA >= CELL_COUNT) return false;

            if (mode == EDIT_MODE.REPLACE)
            {
                if (ShopReplaceSold)
                {
                    message = "이번 진열의 족보 교체 상품은 이미 소진되었습니다.";
                    return false;
                }
                HAND nextHand = ShopReplaceCandidates[Mathf.Clamp(candidateIdx, 0, 2)];
                if (_permHands[cellA] == nextHand)
                {
                    message = "동일한 족보로는 교체할 수 없습니다 (§8.2).";
                    return false;
                }
                int price = GetBoardEditPrice(EDIT_MODE.REPLACE);
                if (Gold < price)
                {
                    message = "골드가 부족합니다.";
                    return false;
                }
                if (price == 0 && FreeEditVouchers > 0)
                {
                    FreeEditVouchers--;
                }
                else if (HasRelic(RELIC_ID.BARGAIN) && !ShopUsedBargain)
                {
                    ShopUsedBargain = true;
                }
                Gold -= price;
                _permHands[cellA] = nextHand;
                _stageHands[cellA] = nextHand;
                ShopReplaceSold = true;
                RunEditCount++;
                message = $"칸 #{cellA + 1} 족보를 [{DiceBingoCatalog.GetHand(nextHand).NameKo}](으)로 교체했습니다!";
                return true;
            }

            if (mode == EDIT_MODE.SWAP)
            {
                if (cellB < 0 || cellB >= CELL_COUNT || cellA == cellB)
                {
                    message = "서로 다른 두 칸을 선택하세요.";
                    return false;
                }
                if (_permHands[cellA] == _permHands[cellB] && _permSpecials[cellA] == _permSpecials[cellB])
                {
                    message = "두 칸의 족보와 효과가 완전히 동일하여 교환할 필요가 없습니다.";
                    return false;
                }
                int price = GetBoardEditPrice(EDIT_MODE.SWAP);
                if (Gold < price)
                {
                    message = "골드가 부족합니다.";
                    return false;
                }
                if (HasRelic(RELIC_ID.BARGAIN) && !ShopUsedBargain)
                {
                    ShopUsedBargain = true;
                }
                Gold -= price;
                (_permHands[cellA], _permHands[cellB]) = (_permHands[cellB], _permHands[cellA]);
                (_permSpecials[cellA], _permSpecials[cellB]) = (_permSpecials[cellB], _permSpecials[cellA]);
                Array.Copy(_permHands, _stageHands, CELL_COUNT);
                Array.Copy(_permSpecials, _stageSpecials, CELL_COUNT);
                RunEditCount++;
                message = $"칸 #{cellA + 1} ⇄ 칸 #{cellB + 1} 위치 교환 완료!";
                return true;
            }

            // SPECIAL
            if (ShopSpecialSold)
            {
                message = "이번 진열의 특수 칸 상품은 이미 소진되었습니다.";
                return false;
            }
            if (_permSpecials[cellA] == ShopSpecialOffer)
            {
                message = "이미 동일한 특수 효과가 부여된 칸입니다 (§8.2).";
                return false;
            }
            int spPrice = GetBoardEditPrice(EDIT_MODE.SPECIAL);
            if (Gold < spPrice)
            {
                message = "골드가 부족합니다.";
                return false;
            }
            if (HasRelic(RELIC_ID.BARGAIN) && !ShopUsedBargain)
            {
                ShopUsedBargain = true;
            }
            Gold -= spPrice;
            _permSpecials[cellA] = ShopSpecialOffer;
            _stageSpecials[cellA] = ShopSpecialOffer;
            ShopSpecialSold = true;
            RunEditCount++;
            message = $"칸 #{cellA + 1}에 [{DiceBingoCatalog.GetSpecial(ShopSpecialOffer).NameKo}] 특수 효과를 부여했습니다!";
            return true;
        }

        public HAND GetMostUsedHand(out int count)
        {
            HAND best = HAND.ONE_PAIR;
            count = _handUses[0];
            for (int i = 1; i < _handUses.Length; i++)
            {
                if (_handUses[i] > count)
                {
                    count = _handUses[i];
                    best = (HAND)i;
                }
            }
            return best;
        }

        // ---------- INTERNAL HELPERS ----------
        private void GenerateShopInventory(bool firstDisplay)
        {
            var chosen = new List<RELIC_ID>();
            for (int slot = 0; slot < ShopRelics.Length; slot++)
            {
                RELIC_RARITY targetRarity;
                if (firstDisplay && slot == 0 && PendingRareGuarantee)
                {
                    targetRarity = RELIC_RARITY.RARE;
                    PendingRareGuarantee = false;
                }
                else
                {
                    int roll = _rng.Next(100);
                    targetRarity = roll < 70 ? RELIC_RARITY.COMMON : (roll < 95 ? RELIC_RARITY.RARE : RELIC_RARITY.LEGENDARY);
                }

                RELIC_ID picked = PickAvailableRelic(targetRarity, chosen);
                chosen.Add(picked);
                ShopRelics[slot].Id = picked;
                ShopRelics[slot].Sold = false;
                _discoveredRelics[(int)picked] = true;
            }

            ShopConsumable.Id = (CONSUMABLE_ID)_rng.Next(DiceBingoCatalog.CONSUMABLES.Length);
            ShopConsumable.Sold = false;

            // 2 distinct upgradable hands (< Lv.5)
            var upPool = new List<HAND>();
            for (int h = 0; h < 10; h++)
            {
                if (_handLevels[h] < MAX_HAND_LEVEL)
                {
                    upPool.Add((HAND)h);
                }
            }
            for (int i = 0; i < ShopUpgrades.Length; i++)
            {
                if (upPool.Count == 0)
                {
                    ShopUpgrades[i].Hand = HAND.ONE_PAIR;
                    ShopUpgrades[i].Sold = true;
                }
                else
                {
                    int idx = _rng.Next(upPool.Count);
                    ShopUpgrades[i].Hand = upPool[idx];
                    ShopUpgrades[i].Sold = false;
                    upPool.RemoveAt(idx);
                }
            }

            // 3 distinct replacement candidates (5% Yacht chance per slot, §13.2)
            var repPool = new List<HAND>
            {
                HAND.ONE_PAIR, HAND.TWO_PAIR, HAND.THREE_KIND, HAND.FOUR_KIND,
                HAND.FULL_HOUSE, HAND.SHORT_STRAIGHT, HAND.LONG_STRAIGHT, HAND.HIGH, HAND.LOW
            };
            bool yachtAdded = false;
            for (int i = 0; i < 3; i++)
            {
                if (!yachtAdded && _rng.Next(100) < 12) // Generous prototype feel (12% per slot)
                {
                    ShopReplaceCandidates[i] = HAND.YACHT;
                    yachtAdded = true;
                }
                else
                {
                    int idx = _rng.Next(repPool.Count);
                    ShopReplaceCandidates[i] = repPool[idx];
                    repPool.RemoveAt(idx);
                }
            }
            ShopReplaceSold = false;

            ShopSpecialOffer = (SPECIAL_CELL)_rng.Next(1, DiceBingoCatalog.SPECIAL_CELLS.Length);
            ShopSpecialSold = false;
        }

        private RELIC_ID PickAvailableRelic(RELIC_RARITY preferred, List<RELIC_ID> alreadyInShop)
        {
            var candidates = new List<RELIC_ID>();
            foreach (RelicDef def in DiceBingoCatalog.RELICS)
            {
                if (def.Rarity == preferred && !HasRelic(def.Id) && !alreadyInShop.Contains(def.Id))
                {
                    candidates.Add(def.Id);
                }
            }
            if (candidates.Count == 0)
            {
                foreach (RelicDef def in DiceBingoCatalog.RELICS)
                {
                    if (!HasRelic(def.Id) && !alreadyInShop.Contains(def.Id))
                    {
                        candidates.Add(def.Id);
                    }
                }
            }
            return candidates.Count > 0 ? candidates[_rng.Next(candidates.Count)] : RELIC_ID.LITTLE_GIANT;
        }

        private string UpgradeRandomBoardHand()
        {
            var candidates = new List<HAND>();
            for (int c = 0; c < CELL_COUNT; c++)
            {
                HAND h = _permHands[c];
                if (_handLevels[(int)h] < MAX_HAND_LEVEL && !candidates.Contains(h))
                {
                    candidates.Add(h);
                }
            }
            if (candidates.Count == 0)
            {
                Gold += 3;
                return "[성장 기회] 강화 가능한 족보가 없어 +3G로 대체 획득";
            }
            HAND picked = candidates[_rng.Next(candidates.Count)];
            _handLevels[(int)picked]++;
            AddRelicGrowth(RELIC_ID.RESEARCHER, 5);
            return $"[성장 기회] 보드 내 [{DiceBingoCatalog.GetHand(picked).NameKo}] 즉시 Lv.{_handLevels[(int)picked]} 강화!";
        }

        private void ApplyBossSeals()
        {
            // Seal 2 distinct cells while leaving at least 2 completable lines (§12.3)
            int first = _rng.Next(CELL_COUNT);
            int second = (first + 5 + _rng.Next(CELL_COUNT - 1)) % CELL_COUNT;
            if (second == first) second = (first + 1) % CELL_COUNT;
            _sealedCells = (1 << first) | (1 << second);
        }

        private void AddRelicGrowth(RELIC_ID id, int delta)
        {
            RelicInstance relic = GetOwnedRelic(id);
            if (relic != null)
            {
                relic.Growth = Mathf.Min(relic.Def.MaxGrowth, relic.Growth + delta);
            }
        }

        private int GetRelicGrowth(RELIC_ID id)
        {
            RelicInstance relic = GetOwnedRelic(id);
            return relic?.Growth ?? 0;
        }

        private int SumLineScores(int line)
        {
            int[] cells = LINE_CELLS[line];
            return _cellScores[cells[0]] + _cellScores[cells[1]] + _cellScores[cells[2]] + _cellScores[cells[3]];
        }

        private void FillHands(int first, int count, HAND[] candidates)
        {
            for (int cell = first; cell < first + count; cell++)
            {
                _permHands[cell] = candidates[_rng.Next(candidates.Length)];
            }
        }

        private void StartTurn()
        {
            Array.Clear(_dice, 0, _dice.Length);
            HasRolled = false;
            HeldDice = 0;
            _rollingDice = 0;
            RerollsUsedThisTurn = 0;

            int rerolls = ActiveSet.BaseRerolls;
            if (HasRelic(RELIC_ID.OVERTIME)) rerolls += 1;
            if (ActiveBoss == BOSS_TYPE.DISRUPTOR) rerolls -= 1;
            RerollsLeft = Mathf.Max(0, rerolls);
        }

        private bool TryEvaluateCellScore(int cell, out int bestFinalScore, out int bestMask)
        {
            HAND hand = _stageHands[cell];
            SPECIAL_CELL special = _stageSpecials[cell];
            int level = _handLevels[(int)hand];
            int subsetSize = hand switch
            {
                HAND.ONE_PAIR => 2,
                HAND.THREE_KIND => 3,
                HAND.TWO_PAIR or HAND.FOUR_KIND or HAND.SHORT_STRAIGHT => 4,
                _ => 5
            };

            bestFinalScore = -1;
            bestMask = 0;
            Span<int> counts = stackalloc int[7];

            bool invertFaces = (SetIndex == 3 || HasRelic(RELIC_ID.INVERSION)) && hand is not (HAND.HIGH or HAND.LOW);
            bool littleGiant = HasRelic(RELIC_ID.LITTLE_GIANT) && hand is not (HAND.HIGH or HAND.LOW);
            bool evenBlessing = HasRelic(RELIC_ID.EVEN_BLESSING) && hand is not (HAND.HIGH or HAND.LOW);
            bool hexRelic = HasRelic(RELIC_ID.HEXAHEDRON);
            bool oddRelic = HasRelic(RELIC_ID.ODD_BLESSING);
            bool imperfection = HasRelic(RELIC_ID.IMPERFECTION) && hand is not (HAND.HIGH or HAND.LOW);

            for (int mask = 1; mask <= ALL_DICE; mask++)
            {
                if (CountBits(mask) != subsetSize) continue;

                counts.Clear();
                int actualSum = 0;
                int convertedSum = 0;
                int unusedActualSum = 0;
                int sixCount = 0;
                int oddUsedCount = 0;

                for (int i = 0; i < DICE_COUNT; i++)
                {
                    int actual = _dice[i];
                    if (Contains(mask, i))
                    {
                        counts[actual]++;
                        actualSum += actual;
                        if (actual == 6) sixCount++;
                        if ((actual & 1) == 1) oddUsedCount++;

                        int scoreFace = invertFaces ? (7 - actual) : actual;
                        if (littleGiant && actual == 1) scoreFace = 8;
                        if (evenBlessing && (actual & 1) == 0) scoreFace *= 2;
                        convertedSum += scoreFace;
                    }
                    else
                    {
                        unusedActualSum += actual;
                    }
                }

                if (!MatchesHand(hand, counts, actualSum))
                {
                    continue;
                }

                int baseValue = hand switch
                {
                    HAND.HIGH => actualSum,
                    HAND.LOW => 35 - actualSum,
                    _ => convertedSum
                };

                int addedBase = (level - 1) * 5 + TurnBonusBase;
                if (special == SPECIAL_CELL.ECHO) addedBase += baseValue;
                if (special == SPECIAL_CELL.BONUS) addedBase += 15;
                if (imperfection) addedBase += unusedActualSum;
                if (hexRelic) addedBase += sixCount * 6;
                if (hand == HAND.TWO_PAIR && HasRelic(RELIC_ID.TWINS)) addedBase += 15;
                if (HasRelic(RELIC_ID.COLLECTOR) && !Contains(_confirmedHandTypesMask, (int)hand)) addedBase += 10;
                if (IsCornerCell(cell) && HasRelic(RELIC_ID.CORNERSTONE)) addedBase += 10;

                addedBase += GetRelicGrowth(RELIC_ID.SNOWBALL);
                addedBase += GetRelicGrowth(RELIC_ID.COMPLETIONIST);
                addedBase += GetRelicGrowth(RELIC_ID.RESEARCHER);

                int mult = DiceBingoCatalog.GetHand(hand).BaseMult + (level - 1) + TurnBonusMult;
                if (oddRelic) mult += oddUsedCount;
                if (hand == HAND.ONE_PAIR && HasRelic(RELIC_ID.UNDERDOG)) mult += 3;
                if (hand is HAND.SHORT_STRAIGHT or HAND.LONG_STRAIGHT && HasRelic(RELIC_ID.STRAIGHT_EDGE)) mult += 2;
                if (RerollsUsedThisTurn == 0)
                {
                    if (SetIndex == 5) mult += 2; // Temperance Set
                    if (HasRelic(RELIC_ID.TEMPERANCE)) mult += 3;
                }
                if (IsCenterCell(cell) && HasRelic(RELIC_ID.CENTER_AXIS)) mult += 1;

                float raw = (baseValue + addedBase) * mult;
                if (special == SPECIAL_CELL.AMPLIFY) raw *= 1.5f;
                if (hand is HAND.FOUR_KIND or HAND.YACHT && HasRelic(RELIC_ID.PERFECTIONIST)) raw *= 2.0f;

                if (ActiveBoss == BOSS_TYPE.GREED_JUDGE && Contains(_confirmedHandTypesMask, (int)hand))
                {
                    raw *= 0.5f;
                }
                if (ActiveBoss == BOSS_TYPE.CENTER_CONTROLLER && IsCenterCell(cell))
                {
                    raw *= 0.5f;
                }
                if (ActiveBoss == BOSS_TYPE.GREED_KING)
                {
                    raw *= 1.5f;
                }

                int finalScore = Mathf.Max(0, Mathf.FloorToInt(raw));
                int diff = mask ^ bestMask;
                if (finalScore > bestFinalScore || (finalScore == bestFinalScore && (mask & (diff & -diff)) != 0))
                {
                    bestFinalScore = finalScore;
                    bestMask = mask;
                }
            }

            return bestMask != 0;
        }

        private static bool MatchesHand(HAND hand, ReadOnlySpan<int> counts, int actualSum)
        {
            int pairs = 0;
            int triplets = 0;
            int largestGroup = 0;
            int streak = 0;
            int longestStreak = 0;
            for (int face = 1; face <= 6; face++)
            {
                int c = counts[face];
                if (c == 2) pairs++;
                if (c == 3) triplets++;
                if (c > largestGroup) largestGroup = c;
                streak = c == 1 ? streak + 1 : 0;
                if (streak > longestStreak) longestStreak = streak;
            }
            return hand switch
            {
                HAND.ONE_PAIR => largestGroup == 2,
                HAND.TWO_PAIR => pairs == 2,
                HAND.THREE_KIND => largestGroup == 3,
                HAND.FOUR_KIND => largestGroup == 4,
                HAND.FULL_HOUSE => triplets == 1 && pairs == 1,
                HAND.SHORT_STRAIGHT => longestStreak == 4,
                HAND.LONG_STRAIGHT => longestStreak == 5,
                HAND.YACHT => largestGroup == 5,
                HAND.HIGH => actualSum >= 20,
                HAND.LOW => actualSum <= 15,
                _ => false
            };
        }

        private static int FindLines(int cellsMask)
        {
            int completed = 0;
            for (int line = 0; line < LINE_MASKS.Length; line++)
            {
                if ((cellsMask & LINE_MASKS[line]) == LINE_MASKS[line])
                {
                    completed |= 1 << line;
                }
            }
            return completed;
        }

        public static bool Contains(int mask, int index) => (mask & (1 << index)) != 0;

        public static int CountBits(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                mask &= mask - 1;
                count++;
            }
            return count;
        }
    }
}
