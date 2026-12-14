using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using InputAccelerometer = UnityEngine.InputSystem.Accelerometer;

namespace DiceBingo.Prototype
{
    public sealed class DiceBingo_presenter : MonoBehaviour
    {
        [SerializeField] private Shader _tableShader;

        private DiceBingoPixelKit _kit;
        private DiceBingoGame _game;
        private DiceBingoRoller _roller;
        private DiceBingo_view _view;

        private APP_SCREEN _screen = APP_SCREEN.MAIN_MENU;
        private APP_SCREEN _resumeRunScreen = APP_SCREEN.CHAPTER_SELECT;
        private MODAL_STATE _modal = MODAL_STATE.NONE;

        private readonly ViewOptionsState _opts = new();
        private readonly EditModalState _editState = new();
        private readonly InfoModalState _infoState = new();

        private int _pickedSetIdx;
        private int _pickedStakeIdx;
        private int? _selectedCell;
        private int? _pendingRelicSlot;
        private int? _pendingConsumableSlot;

        private bool _busy;
        private bool _acceptShake;
        private bool _throwRequested;
        private int? _shakePointer;
        private float _shakeProgress;
        private float _lastShakeTime;
        private float _lastShakeTickSfxTime;

        private InputAccelerometer _accelerometer;
        private bool _restoreSensor;
        private bool _hasMotionSample;
        private Vector3 _gravity;

        private void Awake()
        {
            _kit = new DiceBingoPixelKit(gameObject);
            _game = new DiceBingoGame();
            _roller = new DiceBingoRoller(transform, _tableShader, _kit.FeltPatternTex);
            _view = new DiceBingo_view(transform, _roller.Texture, _kit);

            if (EventSystem.current == null)
            {
                var esObj = new GameObject("Dice Bingo Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esObj.transform.SetParent(transform, false);
            }

            BindUiEvents();
            Refresh();
        }

        private void Update()
        {
            _view.FitScreen();
            _view.TickAnimations(Time.unscaledTime, Time.unscaledDeltaTime, _opts.CrtEnabled);

            if (Keyboard.current != null)
            {
                if (_acceptShake && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    OnQuickThrowActioned();
                }
                else if (!_busy && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    OnEscapeActioned();
                }
            }
        }

        private void OnDestroy()
        {
            StopMotionInput();
            _roller?.Dispose();
            _kit?.Dispose();
        }

        private void BindUiEvents()
        {
            // Shared Header
            _view.HomeLogoBtn.Btn.onClick.AddListener(() =>
            {
                if (_busy) return;
                _kit.PlayClick();
                ClearPendingTargets();
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.MAIN_MENU;
                Refresh();
            });
            _view.HeaderContextBtn.Btn.onClick.AddListener(OnHeaderContextActioned);
            _view.HeaderCollectionBtn.Btn.onClick.AddListener(() => OpenInfoModal(0));
            _view.HeaderSettingsBtn.Btn.onClick.AddListener(() => OpenInfoModal(2));

            // 01 Main Menu
            _view.MenuNewGameBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.SET_SELECT;
                Refresh();
            });
            _view.MenuContinueBtn.Btn.onClick.AddListener(() =>
            {
                if (!_game.HasActiveRun) return;
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                _screen = _resumeRunScreen;
                Refresh();
            });
            _view.MenuCollectionBtn.Btn.onClick.AddListener(() => OpenInfoModal(0));
            _view.MenuSettingsBtn.Btn.onClick.AddListener(() => OpenInfoModal(2));

            // 02 Set & Stake Select
            for (int i = 0; i < _view.SetQuickTabs.Length; i++)
            {
                int idx = i;
                _view.SetQuickTabs[idx].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _pickedSetIdx = idx;
                    Refresh();
                });
            }
            _view.SetPrevBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _pickedSetIdx = (_pickedSetIdx + DiceBingoCatalog.SETS.Length - 1) % DiceBingoCatalog.SETS.Length;
                Refresh();
            });
            _view.SetNextBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _pickedSetIdx = (_pickedSetIdx + 1) % DiceBingoCatalog.SETS.Length;
                Refresh();
            });
            for (int i = 0; i < _view.StakeBtns.Length; i++)
            {
                int idx = i;
                _view.StakeBtns[idx].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _pickedStakeIdx = idx;
                    Refresh();
                });
            }
            _view.StartRunBtn.Btn.onClick.AddListener(OnStartRunActioned);

            // 03 Chapter Select
            for (int c = 0; c < 3; c++)
            {
                _view.ChapChallengeBtns[c].Btn.onClick.AddListener(OnChallengeStageActioned);
            }
            for (int c = 0; c < 2; c++)
            {
                _view.ChapSkipBtns[c].Btn.onClick.AddListener(OnSkipStageActioned);
            }
            _view.ChapBoardCloseBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                Refresh();
            });

            // 04 In-Game
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                int cell = i;
                _view.IgCells[cell].Control.Btn.onClick.AddListener(() => OnCellSelectedActioned(cell));
            }
            for (int d = 0; d < DiceBingoGame.DICE_COUNT; d++)
            {
                int die = d;
                _view.IgDice[die].Control.Btn.onClick.AddListener(() => OnDieClickedActioned(die));
            }
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                int slot = r;
                _view.IgRelicSlots[slot].Btn.onClick.AddListener(() => OnRelicSlotClickedActioned(slot));
            }
            for (int it = 0; it < DiceBingoGame.MAX_CONSUMABLES; it++)
            {
                int slot = it;
                _view.IgItemSlots[slot].Btn.onClick.AddListener(() => OnConsumableSlotClickedActioned(slot));
            }
            _view.IgChanceBtn.Btn.onClick.AddListener(() => OnCellSelectedActioned(DiceBingoGame.CHANCE));
            _view.IgRollBtn.Btn.onClick.AddListener(OnRollActioned);
            _view.IgConfirmBtn.Btn.onClick.AddListener(OnConfirmActioned);

            // 05 Roll Table Modal
            _view.QuickThrowBtn.Btn.onClick.AddListener(OnQuickThrowActioned);
            _view.BindCup(OnCupPressedActioned, OnCupDraggedActioned, OnCupReleasedActioned);

            // 06 Cash-Out Modal
            _view.CashOutConfirmBtn.Btn.onClick.AddListener(OnCollectCashOutActioned);

            // 07 Shop
            for (int r = 0; r < DiceBingoGame.MAX_RELICS; r++)
            {
                int slot = r;
                _view.ShopOwnedRelicSellBtns[slot].Btn.onClick.AddListener(() =>
                {
                    if (_game.TrySellRelic(slot, out string msg))
                    {
                        _kit.PlayCoin();
                        _view.ShowToast(msg, MidnightPalette.GOLD);
                        Refresh();
                    }
                });
            }
            for (int s = 0; s < 3; s++)
            {
                int slot = s;
                _view.ShopRelicBuyBtns[slot].Btn.onClick.AddListener(() =>
                {
                    if (_game.TryBuyShopRelic(slot, out string msg))
                    {
                        _kit.PlayCoin();
                        _view.ShowToast(msg, MidnightPalette.CYAN);
                    }
                    else
                    {
                        _kit.PlayClick();
                        _view.ShowToast(msg, MidnightPalette.ROSE);
                    }
                    Refresh();
                });
            }
            _view.ShopConsBuyBtn.Btn.onClick.AddListener(() =>
            {
                if (_game.TryBuyShopConsumable(out string msg))
                {
                    _kit.PlayCoin();
                    _view.ShowToast(msg, MidnightPalette.GOLD);
                }
                else
                {
                    _kit.PlayClick();
                    _view.ShowToast(msg, MidnightPalette.ROSE);
                }
                Refresh();
            });
            for (int u = 0; u < 2; u++)
            {
                int slot = u;
                _view.ShopUpgradeBtns[slot].Btn.onClick.AddListener(() =>
                {
                    if (_game.TryBuyHandUpgrade(slot, out string msg))
                    {
                        _kit.PlayStamp();
                        _view.ShowToast(msg, MidnightPalette.CYAN);
                    }
                    else
                    {
                        _kit.PlayClick();
                        _view.ShowToast(msg, MidnightPalette.ROSE);
                    }
                    Refresh();
                });
            }
            _view.ShopRerollBtn.Btn.onClick.AddListener(() =>
            {
                if (_game.TryRerollShop(out string msg))
                {
                    _kit.PlayClick();
                    _view.ShowToast(msg, MidnightPalette.CYAN);
                }
                else
                {
                    _view.ShowToast(msg, MidnightPalette.ROSE);
                }
                Refresh();
            });
            _view.ShopOpenReplaceBtn.Btn.onClick.AddListener(() => OpenBoardEditModal(EDIT_MODE.REPLACE));
            _view.ShopOpenSwapBtn.Btn.onClick.AddListener(() => OpenBoardEditModal(EDIT_MODE.SWAP));
            _view.ShopOpenSpecialBtn.Btn.onClick.AddListener(() => OpenBoardEditModal(EDIT_MODE.SPECIAL));
            _view.ShopNextStageBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _game.LeaveShopAndAdvanceStage();
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.CHAPTER_SELECT;
                _resumeRunScreen = _screen;
                Refresh();
            });

            // 08 Board Edit Modal
            for (int i = 0; i < DiceBingoGame.CELL_COUNT; i++)
            {
                int cell = i;
                _view.EditBoardCells[cell].Control.Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    if (_editState.Mode == EDIT_MODE.SWAP)
                    {
                        if (_editState.TargetA != cell)
                        {
                            _editState.TargetB = _editState.TargetA;
                            _editState.TargetA = cell;
                        }
                    }
                    else
                    {
                        _editState.TargetA = cell;
                    }
                    Refresh();
                });
            }
            for (int m = 0; m < 3; m++)
            {
                int mode = m;
                _view.EditModeTabBtns[mode].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _editState.Mode = (EDIT_MODE)mode;
                    Refresh();
                });
            }
            for (int k = 0; k < 3; k++)
            {
                int cand = k;
                _view.EditCandidateBtns[cand].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _editState.CandidateIndex = cand;
                    Refresh();
                });
            }
            _view.EditCancelBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                Refresh();
            });
            _view.EditConfirmBtn.Btn.onClick.AddListener(() =>
            {
                if (_game.TryApplyBoardEdit(_editState.Mode, _editState.TargetA, _editState.TargetB, _editState.CandidateIndex, out string msg))
                {
                    _kit.PlayStamp();
                    _view.ShowToast(msg, MidnightPalette.GOLD);
                    if (_editState.Mode != EDIT_MODE.SWAP)
                    {
                        _modal = MODAL_STATE.NONE;
                    }
                }
                else
                {
                    _kit.PlayClick();
                    _view.ShowToast(msg, MidnightPalette.ROSE);
                }
                Refresh();
            });

            // 09 Collection & Settings Modal
            for (int t = 0; t < 3; t++)
            {
                int tab = t;
                _view.InfoSubTabBtns[tab].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _infoState.SubTab = tab;
                    Refresh();
                });
            }
            _view.InfoCloseBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                Refresh();
            });
            for (int c = 0; c < 7; c++)
            {
                int catIdx = c;
                _view.RelicCatFilterBtns[catIdx].Btn.onClick.AddListener(() =>
                {
                    _kit.PlayClick();
                    _infoState.CategoryFilter = catIdx == 0 ? -1 : catIdx - 1;
                    _infoState.Page = 0;
                    Refresh();
                });
            }
            _view.RelicPrevPageBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _infoState.Page = Mathf.Max(0, _infoState.Page - 1);
                Refresh();
            });
            _view.RelicNextPageBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                int maxPage = Mathf.Max(0, Mathf.CeilToInt(CountFilteredRelics() / 8f) - 1);
                _infoState.Page = Mathf.Min(maxPage, _infoState.Page + 1);
                Refresh();
            });

            _view.OptRollModeBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _opts.RollMode = _opts.RollMode == ROLL_MODE.FAST ? ROLL_MODE.MANUAL : (ROLL_MODE)((int)_opts.RollMode + 1);
                Refresh();
            });
            _view.OptSensorBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _opts.UseSensor = !_opts.UseSensor;
                Refresh();
            });
            _view.OptAnimSpeedBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _opts.AnimSpeed = _opts.AnimSpeed < 1.2f ? 1.5f : (_opts.AnimSpeed < 1.8f ? 2.0f : 1.0f);
                Refresh();
            });
            _view.OptCrtBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _opts.CrtEnabled = !_opts.CrtEnabled;
                Refresh();
            });
            _view.OptShakeBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _opts.ScreenShakeEnabled = !_opts.ScreenShakeEnabled;
                Refresh();
            });
            _view.OptSfxBtn.Btn.onClick.AddListener(() =>
            {
                _opts.SfxEnabled = !_opts.SfxEnabled;
                _kit.SfxEnabled = _opts.SfxEnabled;
                _kit.PlayClick();
                Refresh();
            });

            // 10 Run Result
            _view.ResultNewRunBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.SET_SELECT;
                Refresh();
            });
            _view.ResultMenuBtn.Btn.onClick.AddListener(() =>
            {
                _kit.PlayClick();
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.MAIN_MENU;
                Refresh();
            });
        }

        // ---------- NAVIGATION & GAMEPLAY ACTIONS ----------
        private void OnHeaderContextActioned()
        {
            if (_busy) return;
            _kit.PlayClick();
            if (_screen == APP_SCREEN.CHAPTER_SELECT)
            {
                _modal = _modal == MODAL_STATE.CHAPTER_BOARD ? MODAL_STATE.NONE : MODAL_STATE.CHAPTER_BOARD;
                Refresh();
            }
            else if (_screen == APP_SCREEN.IN_GAME)
            {
                _opts.RollMode = _opts.RollMode == ROLL_MODE.FAST ? ROLL_MODE.MANUAL : (ROLL_MODE)((int)_opts.RollMode + 1);
                Refresh();
            }
        }

        private void OpenInfoModal(int subTab)
        {
            if (_busy) return;
            _kit.PlayClick();
            _infoState.SubTab = subTab;
            _modal = subTab == 2 ? MODAL_STATE.SETTINGS : MODAL_STATE.COLLECTION;
            Refresh();
        }

        private void OpenBoardEditModal(EDIT_MODE mode)
        {
            _kit.PlayClick();
            _editState.Mode = mode;
            _modal = MODAL_STATE.BOARD_EDIT;
            Refresh();
        }

        private void OnEscapeActioned()
        {
            if (_pendingRelicSlot.HasValue || _pendingConsumableSlot.HasValue)
            {
                ClearPendingTargets();
                _kit.PlayClick();
                Refresh();
                return;
            }
            if (_modal is MODAL_STATE.CHAPTER_BOARD or MODAL_STATE.BOARD_EDIT or MODAL_STATE.COLLECTION or MODAL_STATE.SETTINGS)
            {
                _modal = MODAL_STATE.NONE;
                _kit.PlayClick();
                Refresh();
            }
        }

        private void OnStartRunActioned()
        {
            _kit.PlayStamp();
            _game.StartNewRun(_pickedSetIdx, _pickedStakeIdx);
            _roller.ApplySetTheme(_game.ActiveSet);
            _selectedCell = null;
            ClearPendingTargets();
            _modal = MODAL_STATE.NONE;
            _screen = APP_SCREEN.CHAPTER_SELECT;
            _resumeRunScreen = _screen;
            Refresh();
        }

        private void OnChallengeStageActioned()
        {
            _kit.PlayStamp();
            _game.BeginCurrentStage();
            _roller.ApplySetTheme(_game.ActiveSet);
            _selectedCell = null;
            ClearPendingTargets();
            _modal = MODAL_STATE.NONE;
            _screen = APP_SCREEN.IN_GAME;
            _resumeRunScreen = _screen;
            Refresh();
        }

        private void OnSkipStageActioned()
        {
            string msg = _game.SkipCurrentNormalStage();
            _kit.PlayCoin();
            _view.ShowToast(msg, MidnightPalette.CYAN);
            Refresh();
        }

        private void OnCellSelectedActioned(int cell)
        {
            if (_busy) return;
            ClearPendingTargets();
            if (_game.TryPreview(cell, out _))
            {
                _kit.PlayClick();
                _selectedCell = cell;
                Refresh();
            }
        }

        private void OnDieClickedActioned(int die)
        {
            if (_busy || !_game.HasRolled) return;

            if (_pendingRelicSlot.HasValue)
            {
                int slot = _pendingRelicSlot.Value;
                ClearPendingTargets();
                if (_game.UseManualRelic(slot, die, out string msg))
                {
                    _kit.PlayStamp();
                    _view.ShowToast(msg, MidnightPalette.GOLD);
                    ValidateCurrentSelection();
                }
                else
                {
                    _kit.PlayClick();
                }
                Refresh();
                return;
            }

            if (_pendingConsumableSlot.HasValue)
            {
                int slot = _pendingConsumableSlot.Value;
                if (_game.UseConsumable(slot, die, out string msg))
                {
                    ClearPendingTargets();
                    _kit.PlayStamp();
                    _view.ShowToast(msg, MidnightPalette.GOLD);
                    ValidateCurrentSelection();
                }
                else
                {
                    _kit.PlayClick();
                    _view.ShowToast(msg, MidnightPalette.ROSE);
                }
                Refresh();
                return;
            }

            _game.ToggleHold(die);
            _kit.PlayHold(DiceBingoGame.Contains(_game.HeldDice, die));
            Refresh();
        }

        private void OnRelicSlotClickedActioned(int slot)
        {
            if (_busy || slot >= _game.Relics.Count) return;
            RelicInstance rel = _game.Relics[slot];
            RelicDef def = rel.Def;

            if (_pendingRelicSlot == slot)
            {
                ClearPendingTargets();
                _kit.PlayClick();
                Refresh();
                return;
            }

            if (_game.CanUseManualRelic(slot))
            {
                ClearPendingTargets();
                if (def.NeedsDieTarget)
                {
                    _pendingRelicSlot = slot;
                    _kit.PlayClick();
                    _view.ShowToast($"[{def.NameKo}] 효과를 적용할 하단 주사위를 클릭하세요", MidnightPalette.GOLD);
                }
                else if (_game.UseManualRelic(slot, -1, out string msg))
                {
                    _kit.PlayStamp();
                    _view.ShowToast(msg, MidnightPalette.GOLD);
                }
                Refresh();
                return;
            }

            _kit.PlayClick();
            string growthInfo = def.MaxGrowth > 0 ? $" (현재 누적 +{rel.Growth})" : "";
            _view.ShowToast($"[{def.NameKo}]{growthInfo}: {def.DescKo}", MidnightPalette.RarityColor(def.Rarity));
        }

        private void OnConsumableSlotClickedActioned(int slot)
        {
            if (_busy || slot >= _game.Consumables.Count) return;
            if (_pendingConsumableSlot == slot)
            {
                ClearPendingTargets();
                _kit.PlayClick();
                Refresh();
                return;
            }

            ConsumableDef def = DiceBingoCatalog.GetConsumable(_game.Consumables[slot]);
            if (!_game.CanUseConsumable(slot))
            {
                _kit.PlayClick();
                _view.ShowToast("주사위를 굴린 뒤에 사용할 수 있는 아이템입니다.", MidnightPalette.ROSE);
                return;
            }

            ClearPendingTargets();
            if (def.NeedsDieTarget)
            {
                _pendingConsumableSlot = slot;
                _kit.PlayClick();
                _view.ShowToast($"[{def.NameKo}] 적용할 주사위를 클릭하세요", MidnightPalette.GOLD);
            }
            else if (_game.UseConsumable(slot, -1, out string msg))
            {
                _kit.PlayStamp();
                _view.ShowToast(msg, MidnightPalette.GOLD);
                ValidateCurrentSelection();
            }
            Refresh();
        }

        private void ClearPendingTargets()
        {
            _pendingRelicSlot = null;
            _pendingConsumableSlot = null;
        }

        private string GetPendingTargetPrompt()
        {
            if (_pendingRelicSlot.HasValue && _pendingRelicSlot.Value < _game.Relics.Count)
            {
                RelicDef def = _game.Relics[_pendingRelicSlot.Value].Def;
                return $"[{def.NameKo}]\n{def.DescKo}";
            }
            if (_pendingConsumableSlot.HasValue && _pendingConsumableSlot.Value < _game.Consumables.Count)
            {
                ConsumableDef def = DiceBingoCatalog.GetConsumable(_game.Consumables[_pendingConsumableSlot.Value]);
                return $"[{def.NameKo}]\n{def.DescKo}";
            }
            return null;
        }

        private void ValidateCurrentSelection()
        {
            if (_selectedCell.HasValue && !_game.TryPreview(_selectedCell.Value, out _))
            {
                _selectedCell = null;
            }
        }

        // ---------- 3D PIXEL ROLL COROUTINE ----------
        private void OnRollActioned()
        {
            if (_busy || !_game.CanRoll) return;
            ClearPendingTargets();
            _selectedCell = null;
            _busy = true;
            _kit.PlayClick();
            StartCoroutine(Roll_cor(_opts.RollMode));
        }

        private IEnumerator Roll_cor(ROLL_MODE mode)
        {
            bool showTable = mode != ROLL_MODE.FAST;
            string title = _game.HasRolled ? "고정하지 않은 주사위 재굴리기" : "주사위 5개 첫 투척";
            _roller.ApplySetTheme(_game.ActiveSet);
            _roller.Show(showTable);
            _modal = showTable ? MODAL_STATE.ROLL_TABLE : MODAL_STATE.NONE;
            Refresh();

            if (showTable)
            {
                _view.ShowRollStatus(title, "인디고 펠트 테이블 및 컵 준비 중...", 0f, false);
                yield return new WaitForSecondsRealtime(0.16f);

                _throwRequested = false;
                _shakeProgress = 0f;
                _lastShakeTime = -10f;
                _shakePointer = null;
                _acceptShake = true;
                if (mode == ROLL_MODE.MANUAL && _opts.UseSensor)
                {
                    StartMotionInput();
                }

                string prompt = mode == ROLL_MODE.AUTO
                    ? "컵을 자동으로 흔드는 중..."
                    : (Application.isMobilePlatform && _opts.UseSensor
                        ? "기기를 가볍게 흔들거나 컵을 좌우로 드래그하세요"
                        : "컵을 클릭한 채 좌우로 드래그하거나 [Space]를 누르세요");

                float elapsed = 0f;
                while (!_throwRequested && (elapsed < 0.40f || _shakeProgress < 1f))
                {
                    elapsed += Time.unscaledDeltaTime;
                    if (mode == ROLL_MODE.AUTO)
                    {
                        _shakeProgress = Mathf.Clamp01(elapsed / 0.68f);
                        if (Time.unscaledTime - _lastShakeTickSfxTime > 0.11f)
                        {
                            _lastShakeTickSfxTime = Time.unscaledTime;
                            _kit.PlayShake();
                        }
                    }
                    else
                    {
                        ReadMotion();
                    }

                    float strength = mode == ROLL_MODE.AUTO ? 1f : Mathf.Clamp01(1f - (Time.unscaledTime - _lastShakeTime) * 4f);
                    _roller.Shake(elapsed, strength);
                    _view.ShowRollStatus(title, prompt, _shakeProgress, true);
                    yield return null;
                }

                _acceptShake = false;
                _shakePointer = null;
                StopMotionInput();
                _view.ShowRollStatus(title, "주사위 투척! 정지 후 눈을 판정합니다...", 1f, false);
                _kit.PlayShake();

                for (float tip = 0f; tip < 0.20f; tip += Time.unscaledDeltaTime)
                {
                    _roller.Tip(tip / 0.20f);
                    yield return null;
                }
                _roller.Tip(1f);
            }

            int rollingMask = _game.BeginRoll();
            Refresh();
            _roller.Throw(rollingMask);

            var fixedWait = new WaitForFixedUpdate();
            do
            {
                yield return fixedWait;
            }
            while (!_roller.Step(Time.fixedDeltaTime));

            if (showTable)
            {
                string settleMsg = _roller.FallbackCount == 0
                    ? "판정 완료  ·  빙고 전략 화면으로 복귀합니다"
                    : $"정지 지연 주사위 {_roller.FallbackCount}개 안전 복구 완료";
                _view.ShowRollStatus(title, settleMsg, 1f, false);
                _kit.PlayClick();
                yield return new WaitForSecondsRealtime(0.50f);
            }

            _game.FinishRoll(_roller.Results);
            _modal = MODAL_STATE.NONE;
            _roller.Hide();
            _busy = false;
            Refresh();
        }

        // ---------- BALATRO SEQUENTIAL BINGO RESOLUTION COROUTINE ----------
        private void OnConfirmActioned()
        {
            if (_busy || !_selectedCell.HasValue) return;
            ClearPendingTargets();
            int chosen = _selectedCell.Value;
            if (!_game.Confirm(chosen, out TurnResolution res))
            {
                return;
            }
            _selectedCell = null;
            _busy = true;
            StartCoroutine(ResolveTurn_cor(res));
        }

        private IEnumerator ResolveTurn_cor(TurnResolution res)
        {
            float speed = Mathf.Max(0.5f, _opts.AnimSpeed);
            int runningScore = res.ScoreBefore;
            _view.SetAnimatedScoreOverride(runningScore);
            Refresh();

            // Step 1: Stamp chosen cell (or Chance)
            runningScore += res.CellGain;
            _view.SetAnimatedScoreOverride(runningScore);
            _kit.PlayStamp();
            if (res.Cell >= 0)
            {
                _view.BumpCell(res.Cell);
                _view.SpawnCellPopup(res.Cell, $"+{res.CellGain}", MidnightPalette.GOLD, MidnightPalette.GOLD_INK);
            }
            else
            {
                _view.SpawnCellPopup(-1, $"Chance +{res.CellGain}", MidnightPalette.GOLD, MidnightPalette.GOLD_INK);
            }
            _view.TriggerScreenShake(3f, _opts.ScreenShakeEnabled);
            Refresh();
            yield return new WaitForSecondsRealtime(0.32f / speed);

            if (res.GoldGain > 0)
            {
                _kit.PlayCoin();
                _view.SpawnCellPopup(res.Cell, $"+{res.GoldGain}G!", MidnightPalette.GOLD, MidnightPalette.GOLD_INK);
                yield return new WaitForSecondsRealtime(0.22f / speed);
            }

            // Step 2: Sweep completed Bingo lines cell-by-cell with rising musical pitch!
            int pitchStep = 0;
            foreach (BingoLinePayout line in res.Lines)
            {
                int sum4 = 0;
                for (int k = 0; k < 4; k++)
                {
                    int cIdx = line.Cells[k];
                    int cVal = line.CellScores[k];
                    sum4 += cVal;
                    int scaledPart = Mathf.RoundToInt(cVal * line.PayoutRate);

                    runningScore = Mathf.Min(res.ScoreAfter, runningScore + scaledPart);
                    _view.SetAnimatedScoreOverride(runningScore);
                    _view.BumpCell(cIdx);
                    _kit.PlayBingoStep(pitchStep++);
                    _view.SpawnCellPopup(cIdx, $"BINGO +{scaledPart}!", MidnightPalette.ROSE, Color.white);
                    _view.TriggerScreenShake(4.5f, _opts.ScreenShakeEnabled);
                    Refresh();
                    yield return new WaitForSecondsRealtime(0.21f / speed);
                }

                if (line.CrossBonus > 0)
                {
                    runningScore = Mathf.Min(res.ScoreAfter, runningScore + line.CrossBonus);
                    _view.SetAnimatedScoreOverride(runningScore);
                    _kit.PlayBingoStep(pitchStep++);
                    _view.SpawnCellPopup(line.Cells[1], $"교차 +{line.CrossBonus}!", MidnightPalette.CYAN, MidnightPalette.GOLD_INK);
                    _view.TriggerScreenShake(6f, _opts.ScreenShakeEnabled);
                    Refresh();
                    yield return new WaitForSecondsRealtime(0.24f / speed);
                }
            }

            if (res.FlatBingoBonus > 0)
            {
                _kit.PlayBingoStep(pitchStep);
                _view.SpawnCellPopup(res.Cell, $"완성의 기쁨 +{res.FlatBingoBonus}!", MidnightPalette.CYAN, MidnightPalette.GOLD_INK);
                _view.TriggerScreenShake(6f, _opts.ScreenShakeEnabled);
                yield return new WaitForSecondsRealtime(0.25f / speed);
            }

            _view.SetAnimatedScoreOverride(null);
            Refresh();

            // Step 3: Check Clear / Fail Transitions
            if (_game.Status == STAGE_STATUS.CLEARED)
            {
                _kit.PlayClear();
                yield return new WaitForSecondsRealtime(0.42f / speed);
                if (_game.RunFinished)
                {
                    _modal = MODAL_STATE.NONE;
                    _screen = APP_SCREEN.RUN_RESULT;
                }
                else
                {
                    _modal = MODAL_STATE.CASH_OUT;
                }
            }
            else if (_game.Status == STAGE_STATUS.FAILED)
            {
                _kit.PlayFail();
                yield return new WaitForSecondsRealtime(0.45f / speed);
                _modal = MODAL_STATE.NONE;
                _screen = APP_SCREEN.RUN_RESULT;
            }

            _busy = false;
            Refresh();
        }

        private void OnCollectCashOutActioned()
        {
            _kit.PlayCoin();
            _game.CollectCashOutAndOpenShop();
            _modal = MODAL_STATE.NONE;
            _screen = APP_SCREEN.SHOP;
            _resumeRunScreen = _screen;
            Refresh();
        }

        // ---------- CUP DRAG & ACCELEROMETER ----------
        private void OnQuickThrowActioned()
        {
            if (_acceptShake)
            {
                _throwRequested = true;
            }
        }

        private void OnCupPressedActioned(PointerEventData data)
        {
            if (!_acceptShake || _shakePointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            Vector2 offset = _view.GetTablePoint(data) - (Vector2)_roller.CupViewportPosition;
            if (Mathf.Abs(offset.x) < 0.14f && Mathf.Abs(offset.y) < 0.24f)
            {
                _shakePointer = data.pointerId;
            }
        }

        private void OnCupDraggedActioned(PointerEventData data)
        {
            if (_acceptShake && _shakePointer == data.pointerId && _opts.RollMode == ROLL_MODE.MANUAL)
            {
                AddShake(_view.GetDragDistance(data) / 360f);
            }
        }

        private void OnCupReleasedActioned(PointerEventData data)
        {
            if (_shakePointer == data.pointerId)
            {
                _shakePointer = null;
            }
        }

        private void StartMotionInput()
        {
            if (!Application.isMobilePlatform || InputAccelerometer.current == null) return;
            _accelerometer = InputAccelerometer.current;
            _restoreSensor = !_accelerometer.enabled;
            if (_restoreSensor)
            {
                InputSystem.EnableDevice(_accelerometer);
            }
            _hasMotionSample = false;
        }

        private void StopMotionInput()
        {
            if (_accelerometer != null && _accelerometer.added && _restoreSensor)
            {
                InputSystem.DisableDevice(_accelerometer);
            }
            _accelerometer = null;
            _restoreSensor = false;
        }

        private void ReadMotion()
        {
            if (_accelerometer == null || !_accelerometer.added) return;
            Vector3 sample = _accelerometer.acceleration.ReadValue();
            if (!_hasMotionSample)
            {
                if (sample.sqrMagnitude > 0.01f)
                {
                    _gravity = sample;
                    _hasMotionSample = true;
                }
                return;
            }
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _gravity = Vector3.Lerp(_gravity, sample, 1f - Mathf.Exp(-3.5f * delta));
            float movement = (sample - _gravity).magnitude;
            AddShake(Mathf.Max(0f, movement - 0.11f) * delta * 3.2f);
        }

        private void AddShake(float amount)
        {
            if (amount <= 0f) return;
            _lastShakeTime = Time.unscaledTime;
            _shakeProgress = Mathf.Clamp01(_shakeProgress + amount);
            if (Time.unscaledTime - _lastShakeTickSfxTime > 0.09f)
            {
                _lastShakeTickSfxTime = Time.unscaledTime;
                _kit.PlayShake();
            }
        }

        private int CountFilteredRelics()
        {
            if (_infoState.CategoryFilter == -1) return DiceBingoCatalog.RELICS.Length;
            int c = 0;
            foreach (RelicDef r in DiceBingoCatalog.RELICS)
            {
                if ((int)r.Category == _infoState.CategoryFilter) c++;
            }
            return c;
        }

        private void Refresh()
        {
            _view.Draw(_game, _screen, _modal, _pickedSetIdx, _pickedStakeIdx,
                _selectedCell, GetPendingTargetPrompt(), _editState, _infoState, _opts, _busy);
        }
    }
}
