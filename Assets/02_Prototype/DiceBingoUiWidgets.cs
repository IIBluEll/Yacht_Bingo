using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiceBingo.Prototype
{
    internal sealed class PixelControl
    {
        public GameObject RootObj { get; }
        public RectTransform RectTrans { get; }
        public Button Btn { get; }
        public Image ShadowImg { get; }
        public Image BorderImg { get; }
        public Image FaceImg { get; }
        public Image HighlightImg { get; }
        public Text TitleTxt { get; }
        public Text SubTxt { get; }
        public Vector2 BaseAnchoredPos { get; set; }

        public PixelControl(GameObject rootObj, RectTransform rectTrans, Button btn, Image shadowImg,
            Image borderImg, Image faceImg, Image highlightImg, Text titleTxt, Text subTxt)
        {
            RootObj = rootObj;
            RectTrans = rectTrans;
            Btn = btn;
            ShadowImg = shadowImg;
            BorderImg = borderImg;
            FaceImg = faceImg;
            HighlightImg = highlightImg;
            TitleTxt = titleTxt;
            SubTxt = subTxt;
            BaseAnchoredPos = rectTrans.anchoredPosition;
        }

        public void SetActive(bool active)
        {
            if (RootObj.activeSelf != active)
            {
                RootObj.SetActive(active);
            }
        }
    }

    internal sealed class PixelDieWidget
    {
        public PixelControl Control { get; }
        public Image[] Pips { get; } = new Image[9];
        public GameObject TopTagObj { get; }
        public Image TopTagImg { get; }
        public Text TopTagTxt { get; }
        public GameObject BottomTagObj { get; }
        public Image BottomTagImg { get; }
        public Text BottomTagTxt { get; }

        public PixelDieWidget(PixelControl control, GameObject topTagObj, Image topTagImg, Text topTagTxt,
            GameObject bottomTagObj, Image bottomTagImg, Text bottomTagTxt)
        {
            Control = control;
            TopTagObj = topTagObj;
            TopTagImg = topTagImg;
            TopTagTxt = topTagTxt;
            BottomTagObj = bottomTagObj;
            BottomTagImg = bottomTagImg;
            BottomTagTxt = bottomTagTxt;
        }
    }

    internal sealed class BingoCellWidget
    {
        public PixelControl Control { get; }
        public Text CornerTxt { get; }
        public GameObject BadgeObj { get; }
        public Image BadgeImg { get; }
        public Text BadgeTxt { get; }

        public BingoCellWidget(PixelControl control, Text cornerTxt, GameObject badgeObj, Image badgeImg, Text badgeTxt)
        {
            Control = control;
            CornerTxt = cornerTxt;
            BadgeObj = badgeObj;
            BadgeImg = badgeImg;
            BadgeTxt = badgeTxt;
        }
    }

    internal sealed class FloatingPopupItem
    {
        public RectTransform RectTrans;
        public CanvasGroup Group;
        public Vector2 StartPos;
        public float Elapsed;
        public float Duration;
    }

    internal sealed class PixelPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform TargetRect;
        public Button TargetBtn;
        private bool _pressed;
        private Vector2 _pressedOrigin;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (TargetBtn != null && !TargetBtn.interactable) return;
            if (!_pressed && TargetRect != null)
            {
                _pressed = true;
                _pressedOrigin = TargetRect.anchoredPosition;
                TargetRect.anchoredPosition = _pressedOrigin + new Vector2(0f, -2f);
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        private void OnDisable() => Release();

        private void Release()
        {
            if (_pressed && TargetRect != null)
            {
                TargetRect.anchoredPosition = _pressedOrigin;
                _pressed = false;
            }
        }
    }

    internal sealed class DiceBingoUiBuilder
    {
        public DiceBingoPixelKit Kit { get; }
        private readonly List<FloatingPopupItem> _popups = new();

        public DiceBingoUiBuilder(DiceBingoPixelKit kit)
        {
            Kit = kit;
        }

        public RectTransform NewRect(Transform parent, string name, float x, float y, float width, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)obj.transform;
            rt.SetParent(parent, false);
            Place(rt, x, y, width, height);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            rt.sizeDelta = new Vector2(Mathf.Round(width), Mathf.Round(height));
        }

        public static void StretchFull(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public Image MakeImage(Transform parent, string name, float x, float y, float width, float height, Color color, bool raycast = false)
        {
            Image img = NewRect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            img.sprite = Kit.WhiteSprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public Image MakeDashedBox(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            Image img = NewRect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            img.sprite = Kit.DashedFrameSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public Text MakeText(Transform parent, string content, float x, float y, float width, float height,
            int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false, bool pixelShadow = true)
        {
            RectTransform rt = NewRect(parent, "Txt", x, y, width, height);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = Kit.Font;
            txt.fontSize = size;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.text = content;

            if (pixelShadow)
            {
                Shadow sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = MidnightPalette.SHADOW;
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        public RectTransform MakePixelPanel(Transform parent, string name, float x, float y, float width, float height,
            Color? fillColor = null, Color? borderColor = null, float shadowDepth = 4f)
        {
            RectTransform root = NewRect(parent, name, x, y, width, height);
            if (shadowDepth > 0f)
            {
                MakeImage(root, "Shadow", 0, shadowDepth, width, height, MidnightPalette.SHADOW);
            }
            Image border = MakeImage(root, "Border", 0, 0, width, height, borderColor ?? MidnightPalette.BORDER);
            MakeImage(border.transform, "Face", 2, 2, width - 4, height - 4, fillColor ?? MidnightPalette.PANEL);
            MakeImage(border.transform, "TopBevel", 2, 2, width - 4, 2, new Color(1f, 1f, 1f, 0.08f));
            return root;
        }

        public PixelControl MakePixelControl(Transform parent, string name, float x, float y, float width, float height,
            int titleSize, int subSize = 0, float shadowDepth = 3f)
        {
            RectTransform root = NewRect(parent, name, x, y, width, height);
            Image shadow = MakeImage(root, "Shadow", 0, shadowDepth, width, height, MidnightPalette.SHADOW);
            Image border = MakeImage(root, "Border", 0, 0, width, height, MidnightPalette.BORDER, true);
            Image face = MakeImage(border.transform, "Face", 2, 2, width - 4, height - 4, MidnightPalette.CELL_IDLE);
            Image bevel = MakeImage(border.transform, "Bevel", 2, 2, width - 4, 2, new Color(1f, 1f, 1f, 0.14f));

            Button btn = border.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.55f);
            cb.fadeDuration = 0.04f;
            btn.colors = cb;

            PixelPressFeedback press = border.gameObject.AddComponent<PixelPressFeedback>();
            press.TargetRect = border.rectTransform;
            press.TargetBtn = btn;

            Text titleTxt;
            Text subTxt = null;
            if (subSize > 0)
            {
                titleTxt = MakeText(border.transform, "", 6, 6, width - 12, height * 0.48f, titleSize, MidnightPalette.INK, TextAnchor.MiddleCenter, true);
                subTxt = MakeText(border.transform, "", 6, height * 0.50f, width - 12, height * 0.44f, subSize, MidnightPalette.MUTED, TextAnchor.MiddleCenter, true);
            }
            else
            {
                titleTxt = MakeText(border.transform, "", 6, 0, width - 12, height, titleSize, MidnightPalette.INK, TextAnchor.MiddleCenter, true);
            }

            return new PixelControl(root.gameObject, root, btn, shadow, border, face, bevel, titleTxt, subTxt);
        }

        public BingoCellWidget MakeBingoCell(Transform parent, string name, float x, float y, float width, float height)
        {
            PixelControl ctrl = MakePixelControl(parent, name, x, y, width, height, 17, 26, 4f);
            Place(ctrl.TitleTxt.rectTransform, 6, 12, width - 12, 30);
            Place(ctrl.SubTxt.rectTransform, 6, 46, width - 12, 48);

            Text corner = MakeText(ctrl.BorderImg.transform, "", 7, 5, 42, 20, 12, MidnightPalette.MUTED, TextAnchor.UpperLeft, true, false);

            RectTransform badgeRt = NewRect(ctrl.BorderImg.transform, "SpecialBadge", width - 54, -5, 58, 21);
            Image badgeBg = badgeRt.gameObject.AddComponent<Image>();
            badgeBg.sprite = Kit.WhiteSprite;
            badgeBg.color = MidnightPalette.ROSE;
            badgeBg.raycastTarget = false;
            Text badgeTxt = MakeText(badgeRt, "", 2, 0, 54, 21, 12, Color.white, TextAnchor.MiddleCenter, true, false);

            return new BingoCellWidget(ctrl, corner, badgeRt.gameObject, badgeBg, badgeTxt);
        }

        public PixelDieWidget MakeDieWidget(Transform parent, string name, float x, float y, float size, bool interactive = true)
        {
            PixelControl ctrl = MakePixelControl(parent, name, x, y, size, size, 12, 0, 4f);
            ctrl.TitleTxt.gameObject.SetActive(false);
            ctrl.Btn.interactable = interactive;
            ctrl.BorderImg.raycastTarget = interactive;

            float pad = size * 0.22f;
            float step = (size - pad * 2f) / 2f;
            float pipSize = Mathf.Max(6f, Mathf.Round(size * 0.145f));

            RectTransform topRt = NewRect(ctrl.BorderImg.transform, "TopTag", 6, -9, size - 12, 18);
            Image topBg = topRt.gameObject.AddComponent<Image>();
            topBg.sprite = Kit.WhiteSprite;
            topBg.color = MidnightPalette.GOLD;
            topBg.raycastTarget = false;
            Text topTxt = MakeText(topRt, "유효", 0, 0, size - 12, 18, 11, MidnightPalette.GOLD_INK, TextAnchor.MiddleCenter, true, false);

            RectTransform botRt = NewRect(ctrl.BorderImg.transform, "BotTag", 6, size - 9, size - 12, 18);
            Image botBg = botRt.gameObject.AddComponent<Image>();
            botBg.sprite = Kit.WhiteSprite;
            botBg.color = MidnightPalette.CYAN;
            botBg.raycastTarget = false;
            Text botTxt = MakeText(botRt, "고정", 0, 0, size - 12, 18, 11, MidnightPalette.GOLD_INK, TextAnchor.MiddleCenter, true, false);

            var widget = new PixelDieWidget(ctrl, topRt.gameObject, topBg, topTxt, botRt.gameObject, botBg, botTxt);
            for (int p = 0; p < 9; p++)
            {
                float px = pad + (p % 3) * step - pipSize * 0.5f;
                float py = pad + (p / 3) * step - pipSize * 0.5f;
                Image pipImg = MakeImage(ctrl.BorderImg.transform, "Pip", px, py, pipSize, pipSize, MidnightPalette.GOLD_INK);
                pipImg.sprite = Kit.PipSprite;
                widget.Pips[p] = pipImg;
            }
            topRt.gameObject.SetActive(false);
            botRt.gameObject.SetActive(false);
            return widget;
        }

        public static void PaintDie(PixelDieWidget die, int value, Color dieBg, Color pipCol, Color borderCol)
        {
            Paint(die.Control, borderCol, dieBg, pipCol);
            for (int p = 0; p < 9; p++)
            {
                die.Pips[p].color = pipCol;
                die.Pips[p].enabled = value > 0 && DiceBingoRoller.IsPip(value, p);
            }
        }

        public static void Paint(PixelControl ctrl, Color border, Color face, Color titleCol, Color? subCol = null)
        {
            ctrl.BorderImg.color = border;
            ctrl.FaceImg.color = face;
            ctrl.TitleTxt.color = titleCol;
            if (ctrl.SubTxt != null && subCol.HasValue)
            {
                ctrl.SubTxt.color = subCol.Value;
            }
        }

        public void SpawnFloatingPopup(Transform overlayParent, Vector2 canvasTopLeftPos, string text, Color bg, Color fg, float duration = 0.78f)
        {
            float width = Mathf.Max(84f, text.Length * 14f + 22f);
            RectTransform rt = NewRect(overlayParent, "ScorePopup", canvasTopLeftPos.x - width * 0.5f, canvasTopLeftPos.y - 16f, width, 30f);
            CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>();
            MakeImage(rt, "Shadow", 2, 3, width, 30f, MidnightPalette.SHADOW);
            Image border = MakeImage(rt, "Border", 0, 0, width, 30f, fg);
            MakeImage(border.transform, "Bg", 2, 2, width - 4f, 26f, bg);
            MakeText(border.transform, text, 4, 0, width - 8f, 30f, 15, fg, TextAnchor.MiddleCenter, true, false);

            _popups.Add(new FloatingPopupItem
            {
                RectTrans = rt,
                Group = cg,
                StartPos = rt.anchoredPosition,
                Elapsed = 0f,
                Duration = duration
            });
        }

        public void TickPopups(float unscaledDelta)
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                FloatingPopupItem item = _popups[i];
                if (item.RectTrans == null)
                {
                    _popups.RemoveAt(i);
                    continue;
                }
                item.Elapsed += unscaledDelta;
                float t = Mathf.Clamp01(item.Elapsed / item.Duration);
                float stepped = Mathf.Floor(t * 10f) / 10f;
                item.RectTrans.anchoredPosition = item.StartPos + new Vector2(0f, Mathf.Round(stepped * 28f));
                float scale = t < 0.25f ? Mathf.Lerp(0.75f, 1.16f, t / 0.25f) : Mathf.Lerp(1.16f, 1.0f, (t - 0.25f) / 0.75f);
                item.RectTrans.localScale = Vector3.one * scale;
                item.Group.alpha = t > 0.65f ? Mathf.Clamp01(1f - (t - 0.65f) / 0.35f) : 1f;

                if (item.Elapsed >= item.Duration)
                {
                    UnityEngine.Object.Destroy(item.RectTrans.gameObject);
                    _popups.RemoveAt(i);
                }
            }
        }
    }
}
