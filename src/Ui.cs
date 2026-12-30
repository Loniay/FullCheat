using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FullCheat
{
    // Petits outils pour fabriquer des fenetres avec les images et la police du jeu lui-meme.
    // Toutes les positions sont en pixels sur une base 1920x1080, depuis le coin haut gauche du parent.
    public static class Ui
    {
        public static readonly Color Dark = Hex(0x323232), Light = Hex(0xF0F0F0), White = Color.white;
        public static readonly Color Outer = Hex(0x36C2EC), Panel = Hex(0xBAEBF4), Inner = Hex(0xDCFBF5), Far = Hex(0x75D1EC);
        public static readonly Color Pink = Hex(0xEA6191), Blue = Hex(0x618BEA), Mint = Hex(0x7FFDC9), Yellow = Hex(0xFFF138), Pale = Hex(0xF6FFA1), Grey = Hex(0xC3D3D8);

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static TMP_FontAsset font;

        public static Color Hex(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f); }

        public static void Prepare()
        {
            foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>()) if (s != null) sprites[s.name] = s;
            if (font == null) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f.name == "OpenSans SDF");
        }

        public static Sprite S(string name)
        {
            Sprite s;
            return name != null && sprites.TryGetValue(name, out s) ? s : null;
        }

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            RectTransform r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static Image Box(Transform parent, string sprite, Color c, float x, float y, float w, float h)
        {
            Image i = Node(parent, sprite, x, y, w, h).gameObject.AddComponent<Image>();
            i.sprite = S(sprite);
            i.color = c;
            i.type = Image.Type.Sliced;
            return i;
        }

        public static Transform Pane(Transform parent, float x, float y, float w, float h) { return Box(parent, "window_layer01", Panel, x, y, w, h).transform; }
        public static Transform Card(Transform parent, float x, float y, float w, float h) { return Box(parent, "window_layer02", Inner, x, y, w, h).transform; }

        public static Image Icon(Transform parent, Sprite s, float x, float y, float size)
        {
            if (s == null) return null;
            Image i = Node(parent, "icon", x, y, size, size).gameObject.AddComponent<Image>();
            i.sprite = s;
            i.preserveAspect = true;
            i.raycastTarget = false;
            return i;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w, float h, float size = 24, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, Color? color = null)
        {
            TextMeshProUGUI t = Node(parent, "text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.rectTransform.sizeDelta = new Vector2(w, h);     // TextMeshPro remet 200x50 a la creation
            if (font != null) t.font = font;
            t.text = text;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Min(size, 14);
            t.enableAutoSizing = true;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.color = color ?? Dark;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            return t;
        }

        // Rend une image cliquable, avec les teintes des boutons du jeu.
        public static Button Click(Image bg, Action a)
        {
            Button b = bg.gameObject.AddComponent<Button>();
            ColorBlock c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = c.selectedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            c.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            c.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.55f);
            c.colorMultiplier = 1f;
            b.colors = c;
            Navigation n = b.navigation;
            n.mode = Navigation.Mode.None;
            b.navigation = n;
            b.targetGraphic = bg;
            b.onClick.AddListener(new UnityAction(delegate { Menu.Do(a); }));
            return b;
        }

        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action a, Color? color = null)
        {
            Color c = color ?? Pink;
            Image bg = Box(parent, "button_capsule", c, x, y, w, h);
            bool light = c == Pink || c == Blue;
            Label(bg.transform, text, 14, 0, w - 28, h - 3, 24, false, TextAlignmentOptions.Midline, light ? Light : Dark);
            return Click(bg, a);
        }

        // Interrupteur "Active / Desactive".
        public static void Switch(Transform parent, bool on, float x, float y, Action<bool> set, string onText = null, string offText = null, float w = 150)
        {
            Image bg = Box(parent, "tab_capsule", on ? Mint : Grey, x, y, w, 40);
            string t = on ? onText ?? G.T("Activ\u00e9", "On") : offText ?? G.T("D\u00e9sactiv\u00e9", "Off");
            Label(bg.transform, t, on ? 12 : 34, 0, w - 46, 37, 22, on, TextAlignmentOptions.Midline, on ? Dark : Hex(0x5B6B70));
            Image knob = Box(bg.transform, "Knob", White, on ? w - 33 : 7, 6, 26, 26);
            knob.type = Image.Type.Simple;
            knob.raycastTarget = false;
            Click(bg, delegate { set(!on); });
        }

        // Ligne "libelle + interrupteur".
        public static void Option(Transform parent, string text, string help, bool on, float x, float y, float w, Action<bool> set)
        {
            Transform c = Card(parent, x, y, w, 64);
            Label(c, text, 18, 4, w - 200, 32, 24, true);
            Label(c, help, 18, 33, w - 200, 26, 18);
            Switch(c, on, w - 166, 12, set);
        }

        public static Slider Slide(Transform parent, float x, float y, float w, float min, float max, float value, bool whole, Action<float> changed)
        {
            RectTransform root = Node(parent, "slider", x, y, w, 40);
            Image back = Box(root, "Background", Hex(0xD9D9D9), 0, 9, w, 22);
            RectTransform area = Node(root, "fill area", 0, 9, w, 22);
            Image fill = Box(area, "UISprite", Yellow, 0, 0, 0, 0);
            RectTransform handles = Node(root, "handles", 11, 0, w - 22, 40);
            Image knob = Box(handles, "Knob", White, 0, 0, 0, 0);
            knob.type = Image.Type.Simple;
            RectTransform fr = fill.rectTransform, kr = knob.rectTransform;
            fr.pivot = kr.pivot = new Vector2(0.5f, 0.5f);
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.sizeDelta = Vector2.zero; fr.anchoredPosition = Vector2.zero;
            kr.anchorMin = Vector2.zero; kr.anchorMax = Vector2.one; kr.sizeDelta = new Vector2(34, 0); kr.anchoredPosition = Vector2.zero;
            back.raycastTarget = true;
            Slider s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fr;
            s.handleRect = kr;
            s.targetGraphic = knob;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            Navigation n = s.navigation;
            n.mode = Navigation.Mode.None;
            s.navigation = n;
            s.value = value;
            s.onValueChanged.AddListener(new UnityAction<float>(changed));
            return s;
        }

        // Zone defilante ; rendre la hauteur du contenu avec Height().
        public static RectTransform Scroll(Transform parent, string key, float x, float y, float w, float h)
        {
            RectTransform root = Node(parent, "scroll", x, y, w, h);
            RectTransform view = Node(root, "view", 0, 0, w - 30, h);
            view.gameObject.AddComponent<RectMask2D>();
            Image catcher = view.gameObject.AddComponent<Image>();
            catcher.color = new Color(0, 0, 0, 0);
            RectTransform content = Node(view, "content", 0, 0, w - 30, h);

            Image back = Box(root, "scroll_back", Hex(0x08ABDB), w - 24, 0, 24, h);
            RectTransform slide = Node(back.transform, "area", 2, 2, 20, h - 4);
            Image handle = Box(slide, "scroll_slider", Hex(0x5CB5FF), 0, 0, 0, 0);
            RectTransform hr = handle.rectTransform;
            hr.pivot = new Vector2(0.5f, 0.5f);
            hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.sizeDelta = Vector2.zero; hr.anchoredPosition = Vector2.zero;
            Scrollbar bar = back.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = hr;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;

            ScrollRect s = root.gameObject.AddComponent<ScrollRect>();
            s.viewport = view;
            s.content = content;
            s.horizontal = false;
            s.movementType = ScrollRect.MovementType.Clamped;
            s.scrollSensitivity = 45f;
            s.verticalScrollbar = bar;
            s.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            Menu.RememberScroll(key, content);
            return content;
        }

        public static void Height(RectTransform content, float h) { content.sizeDelta = new Vector2(content.sizeDelta.x, h); Menu.RestoreScroll(content); }

        public static TMP_InputField Field(Transform parent, string placeholder, string value, float x, float y, float w, Action<string> changed)
        {
            Image bg = Box(parent, "InputFieldBackground", White, x, y, w, 44);
            RectTransform area = Node(bg.transform, "area", 14, 2, w - 28, 40);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI hint = Label(area, placeholder, 0, 0, w - 28, 40, 24, false, TextAlignmentOptions.MidlineLeft, new Color(0.2f, 0.2f, 0.2f, 0.5f));
            TextMeshProUGUI text = Label(area, "", 0, 0, w - 28, 40, 24);
            text.enableAutoSizing = hint.enableAutoSizing = false;
            text.fontSize = hint.fontSize = 24;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            TMP_InputField f = bg.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area;
            f.textComponent = text;
            f.placeholder = hint;
            f.fontAsset = text.font;
            f.pointSize = 24;
            f.selectionColor = new Color(0.92f, 0.38f, 0.57f, 0.6f);
            f.customCaretColor = true;
            f.caretColor = Dark;
            f.caretWidth = 2;
            f.text = value;
            f.onValueChanged.AddListener(new UnityAction<string>(changed));
            return f;
        }
    }
}
