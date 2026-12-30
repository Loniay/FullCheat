using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCheat
{
    // La fenetre : cadre, onglets, page courante, barre d'etat, confirmation.
    public static class Menu
    {
        class Tab { public string title; public Func<Sprite> icon; public Action<Transform> draw; }

        const float W = 1540, H = 960, NavW = 268, PageX = 300, PageY = 92;
        public const float PageW = W - PageX - 16, PageH = H - PageY - 76;

        static GameObject root;
        static Transform frame, page;
        static TextMeshProUGUI status;
        static Image bar;
        static List<Tab> tabs;
        static int current;
        static bool dirty;
        static bool picker;      // petite fenetre ouverte depuis la borne d'un enclos
        static readonly Dictionary<string, float> scrolls = new Dictionary<string, float>();

        public static bool IsOpen { get { return root != null; } }

        static List<Tab> Tabs()
        {
            return new List<Tab>
            {
                new Tab { title = G.T("Accueil", "Home"), icon = () => Ui.S("iconZoneRanch"), draw = Pages.Home },
                new Tab { title = G.T("Enclos", "Plots"), icon = () => G.Icon(PediaDirector.Id.CORRAL), draw = Pages.Plots },
                new Tab { title = G.T("Drones", "Drones"), icon = () => Ui.S("iconGadgetDrone"), draw = Pages.DroneList },
                new Tab { title = G.T("Club 7Zee", "7Zee Club"), icon = () => Ui.S("iconPartnerPedia"), draw = Pages.SevenZee },
                new Tab { title = G.T("Objets", "Items"), icon = () => G.Icon(Identifiable.Id.GOLD_PLORT), draw = Pages.Items },
                new Tab { title = G.T("D\u00e9corizateur", "Decorizer"), icon = () => Ui.S("iconGadgetDecorizer"), draw = Pages.Deco },
                new Tab { title = "Zones", icon = () => Ui.S("iconZoneMoss"), draw = Pages.Zones },
                new Tab { title = G.T("D\u00e9fis", "Challenges"), icon = () => G.Ctx.ExchangeDirector.GetRancherIcon("ogden"), draw = Pages.Challenges },
                new Tab { title = G.T("Aspipack", "Vacpack"), icon = () => G.Lookup.GetUpgradeDefinition(PlayerState.Upgrade.JETPACK).Icon, draw = Pages.Vacpack },
                new Tab { title = G.T("Labo", "Lab"), icon = () => Ui.S("iconZoneLab"), draw = Pages.Lab },
                new Tab { title = "Collections", icon = () => G.Icon(PediaDirector.Id.ECHO_NOTE_GORDO_SLIME) ?? G.Icon(PediaDirector.Id.GORDO_SLIME), draw = Pages.Collections },
                new Tab { title = G.T("Succ\u00e8s", "Achievements"), icon = () => G.Ctx.AchievementsDirector.tier3DefaultIcon, draw = Pages.Succes }
            };
        }

        // Appele a chaque image une fois en jeu.
        public static void Tick()
        {
            if (Input.GetKeyDown(KeyCode.F9)) { if (IsOpen) TryClose(); else if (Time.timeScale > 0f) Open(); }
            if (!IsOpen) return;
            if (SRInput.PauseActions.cancel.WasPressed || Input.GetKeyDown(KeyCode.Escape)) { TryClose(); return; }
            if (dirty) { dirty = false; DrawPage(); }
            if (Cheat.I.Busy && bar != null) bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(14, (NavW - 8) * Cheat.I.Progress), 10);
        }

        static void TryClose() { if (Overlay != null) { UnityEngine.Object.Destroy(Overlay); Overlay = null; } else Close(); }

        public static void Open()
        {
            if (IsOpen) return;
            Patches.FixSrmp();
            Patches.HideSrmp(true);
            Ui.Prepare();
            root = new GameObject("FullCheatMenu");
            root.layer = 5;
            Canvas c = root.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 25;
            CanvasScaler s = root.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            root.AddComponent<UIInputLocker>();      // met le jeu en pause et libere la souris, comme les menus du jeu
            Redraw();
            Sound(G.Game.UITemplates.clickCue);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            if (Cheat.Cfg != null && Cheat.Cfg.enabled) Cheat.Cfg.Save();
            UnityEngine.Object.Destroy(root);
            root = null;
            picker = false;
            frame = page = null;
            Overlay = null;
            Patches.HideSrmp(false);
        }

        // Fenetre "que mettre dans cet enclos ?", sans le reste du menu.
        public static void OpenPicker(string plotId)
        {
            if (IsOpen) return;
            Pages.SelectPlot(plotId);
            picker = true;
            Open();
        }

        public static void ClosePicker() { if (picker) Close(); }

        static void DrawPicker()
        {
            const float w = 800, h = PageY + PageH + 70;
            RectTransform f = Ui.Box(root.transform, "window_layer00", Ui.Outer, 0, 0, w + 32, h).rectTransform;
            f.anchorMin = f.anchorMax = f.pivot = new Vector2(0.5f, 0.5f);
            f.anchoredPosition = new Vector2(0, -6);
            frame = f;
            Ui.Icon(frame, G.Icon(PediaDirector.Id.CORRAL), 24, 12, 68);
            Ui.Label(frame, G.T("Que mettre ici ?", "What goes in here?"), 104, 14, w - 180, 64, 38, true);
            CloseButton(w + 32);
            status = Ui.Label(frame, Cheat.I.Status, 32, h - 58, w - 40, 44, 24, true);
            Pages.Picker(Ui.Pane(frame, 16, PageY, w, PageH), w);
        }

        static void CloseButton(float w)
        {
            Image close = Ui.Box(frame, "button_capsule", Ui.Pink, w - 34, -14, 50, 50);
            Image cross = Ui.Icon(close.transform, Ui.S("icon_close"), 9, 8, 32);
            if (cross != null) cross.color = Ui.White;
            Ui.Click(close, TryClose);
        }

        static void Redraw()
        {
            if (frame != null) UnityEngine.Object.Destroy(frame.gameObject);
            Overlay = null;
            if (picker) { DrawPicker(); return; }
            tabs = Tabs();
            RectTransform f = Ui.Box(root.transform, "window_layer00", Ui.Outer, 0, 0, W, H).rectTransform;
            f.anchorMin = f.anchorMax = f.pivot = new Vector2(0.5f, 0.5f);
            f.anchoredPosition = new Vector2(0, -6);
            frame = f;

            Ui.Icon(frame, Ui.S("iconPartnerPedia"), 24, 12, 68);
            Ui.Label(frame, "Full Cheat", 104, 14, 500, 64, 40, true);
            if (Cheat.Active) Ui.Label(frame, G.T("F9 : fermer      F8 : retour au ranch", "F9: close      F8: back to the ranch"), W - 640, 22, 560, 48, 22, false, TextAlignmentOptions.MidlineRight);
            CloseButton(W);

            if (!Cheat.Active) { Pages.Welcome(Ui.Pane(frame, 16, PageY, W - 32, H - PageY - 30)); return; }

            for (int i = 0; i < tabs.Count; i++)
            {
                int n = i;
                Image b = Ui.Box(frame, "window_layer02", i == current ? Ui.Pale : Ui.Inner, 16, PageY + i * 66, NavW, 60);
                Sprite icon = null;
                try { icon = tabs[i].icon(); } catch { }
                Ui.Icon(b.transform, icon, 12, 5, 48);
                Ui.Label(b.transform, tabs[i].title, 72, 0, NavW - 82, 58, 24, i == current);
                Ui.Click(b, delegate { current = n; Redraw(); });
            }
            Transform foot = Ui.Node(frame, "etat", 16, H - 68, W - 32, 44);
            status = Ui.Label(foot, Cheat.I.Status, NavW + 24, 0, W - NavW - 90, 40, 24, true);
            Image back = Ui.Box(foot, "Background", Ui.Hex(0x1F9CC4), 0, 14, NavW, 14);
            bar = Ui.Box(back.transform, "UISprite", Ui.Yellow, 4, 2, 0, 10);
            back.gameObject.SetActive(Cheat.I.Busy);
            DrawPage();
        }

        static void DrawPage()
        {
            if (!IsOpen || !Cheat.Active) return;
            if (picker) { Redraw(); return; }
            if (page != null) UnityEngine.Object.Destroy(page.gameObject);
            page = Ui.Node(frame, "page", PageX, PageY, PageW, PageH);
            if (bar != null) bar.transform.parent.gameObject.SetActive(Cheat.I.Busy);
            try { tabs[current].draw(page); }
            catch (Exception e)
            {
                Cheat.Log("ERREUR page " + tabs[current].title + " : " + e);
                Ui.Label(page, G.T("Cette page n'a pas pu s'afficher.", "This page could not be displayed."), 40, 40, 800, 60, 30, true);
            }
            if (Overlay != null) Overlay.transform.SetAsLastSibling();
        }

        // Redessine la page a la prochaine image.
        public static void Refresh() { dirty = true; }
        public static void Reload() { if (IsOpen) Redraw(); }
        public const int AchievementsTab = 11;
        public static void Show(int tab) { current = tab; if (IsOpen) Redraw(); }
        public static int TabCount { get { return tabs == null ? 0 : tabs.Count; } }

        public static void StatusChanged() { if (status != null) status.text = Cheat.I.Status; }

        // ------------------------------------------------ actions des boutons

        public static void Do(Action a)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            try { a(); Sound(G.Game.UITemplates.clickCue); }
            catch (Exception e)
            {
                Cheat.Log("ERREUR action : " + e);
                Cheat.I.Say(G.T("\u00c7a n'a pas march\u00e9 : ", "That did not work: ") + e.Message);
                Sound(G.Game.UITemplates.errorCue);
            }
            Refresh();
        }

        // Action longue : refusee si une autre est deja en cours.
        public static void Work(Action a)
        {
            if (Cheat.I.Busy) { Cheat.I.Say(G.T("Attends la fin de l'action en cours.", "Wait for the current action to finish.")); return; }
            a();
        }

        public static void Sound(SECTR_AudioCue cue) { if (cue != null) SECTR_AudioSystem.Play(cue, Vector3.zero, false); }

        static GameObject Overlay;

        public static void Confirm(string title, string text, string ok, Action yes)
        {
            RectTransform o = Ui.Node(frame, "confirmation", 0, 0, W, H);
            Overlay = o.gameObject;
            Image shade = Overlay.AddComponent<Image>();
            shade.color = new Color(0, 0.1f, 0.15f, 0.55f);
            Transform box = Ui.Box(o, "window_layer00", Ui.Outer, W / 2 - 370, H / 2 - 190, 740, 380).transform;
            Ui.Label(box, title, 30, 14, 680, 60, 34, true, TextAlignmentOptions.Midline);
            Ui.Label(Ui.Pane(box, 18, 82, 704, 190), text, 24, 14, 656, 162, 26, false, TextAlignmentOptions.Midline);
            Ui.Button(box, G.T("Annuler", "Cancel"), 90, 292, 250, 52, delegate { UnityEngine.Object.Destroy(Overlay); Overlay = null; }, Ui.Blue);
            Ui.Button(box, ok, 400, 292, 250, 52, delegate { UnityEngine.Object.Destroy(Overlay); Overlay = null; yes(); });
        }

        // ------------------------------------------------ position des listes, gardee quand la page est redessinee

        static readonly Dictionary<RectTransform, string> keys = new Dictionary<RectTransform, string>();

        public static void RememberScroll(string key, RectTransform content)
        {
            foreach (RectTransform dead in new List<RectTransform>(keys.Keys)) if (dead == null) keys.Remove(dead);
            keys[content] = key;
        }

        public static void RestoreScroll(RectTransform content)
        {
            float y;
            string key = keys[content];
            if (scrolls.TryGetValue(key, out y)) content.anchoredPosition = new Vector2(0, y);
            content.GetComponentInParent<ScrollRect>().onValueChanged.AddListener(delegate { if (content != null) scrolls[key] = content.anchoredPosition.y; });
        }

        public static void ResetScroll(string key) { scrolls.Remove(key); }
    }
}
