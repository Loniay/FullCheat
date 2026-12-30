using System;
using System.Collections.Generic;
using System.Linq;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using P = ProgressDirector.ProgressType;
using U = PlayerState.Upgrade;

namespace FullCheat
{
    static class Pages
    {
        const float W = Menu.PageW, H = Menu.PageH;
        static string T(string fr, string en) { return G.T(fr, en); }
        static void Say(string fr, string en) { Cheat.I.Say(G.T(fr, en)); }

        static void Title(Transform p, string text, string sub, float w)
        {
            Ui.Label(p, text, 20, 8, w - 40, 40, 30, true);
            if (sub != null) Ui.Label(p, sub, 20, 46, w - 40, 30, 20);
        }

        // ------------------------------------------------ premiere ouverture

        public static void Welcome(Transform p)
        {
            Transform c = Ui.Card(p, 254, 120, 1000, 480);
            string game = G.GameId();
            if (Settings.IsProtected(game))
            {
                Ui.Label(c, T("Partie prot\u00e9g\u00e9e", "Protected save"), 40, 60, 920, 70, 40, true, TextAlignmentOptions.Midline);
                Ui.Label(c, T("Cette partie est sur ta liste de parties prot\u00e9g\u00e9es : le mod ne la touche pas.", "This save is on your protected list: the mod leaves it alone."), 60, 170, 880, 120, 28, false, TextAlignmentOptions.Midline);
                return;
            }
            Ui.Label(c, T("Activer la triche dans cette partie ?", "Turn cheats on for this save?"), 40, 40, 920, 70, 40, true, TextAlignmentOptions.Midline);
            Ui.Label(c, T("Partie : ", "Save: ") + game, 60, 112, 880, 40, 22, false, TextAlignmentOptions.Midline);
            Ui.Label(c, T("Tes autres parties ne changent pas.\nLes succ\u00e8s sont coup\u00e9s dans cette partie (r\u00e9activables dans le menu).\nTout ce que tu changes ici sera enregistr\u00e9 avec la partie.",
                          "Your other saves are not affected.\nAchievements are turned off in this save (you can turn them back on).\nEverything you change here is saved with the game."), 60, 160, 880, 170, 28, false, TextAlignmentOptions.Midline);
            Ui.Button(c, T("Activer", "Turn on"), 350, 370, 300, 60, delegate { Cheat.Enable(); Menu.Reload(); });
        }

        // ------------------------------------------------ accueil

        public static void Home(Transform p)
        {
            Settings s = Cheat.Cfg;
            Transform a = Ui.Pane(p, 0, 0, 640, H);
            Title(a, T("Toujours actif", "Always on"), null, 640);
            float y = 58;
            Action<string, string, bool, Action<bool>> opt = delegate(string name, string help, bool on, Action<bool> set)
            {
                Ui.Option(a, name, help, on, 16, y, 608, delegate(bool v) { set(v); s.Save(); });
                y += 72;
            };
            opt(T("Argent illimit\u00e9", "Unlimited money"), T("Toujours au moins 999 999 999", "Always at least 999,999,999"), s.money, v => s.money = v);
            opt(T("Cl\u00e9s illimit\u00e9es", "Unlimited keys"), T("Toujours 99 cl\u00e9s", "Always 99 keys"), s.keys, v => s.keys = v);
            opt(T("Vie infinie", "Infinite health"), T("Rien ne peut t'assommer", "Nothing can knock you out"), s.health, v => s.health = v);
            opt(T("\u00c9nergie infinie", "Infinite energy"), T("Sprint et jetpack sans limite", "Sprint and jetpack without limit"), s.energy, v => s.energy = v);
            opt(T("Slimes dor\u00e9s et chanceux", "Gold and lucky slimes"), T("Ils ne fuient plus et ne disparaissent plus", "They no longer flee or vanish"), s.rareStay, v => s.rareStay = v);
            opt(T("Ranch propre", "Clean ranch"), T("Pas de slimes, poules ou carottes sauvages au ranch", "No wild slimes, hens or carrots on the ranch"), s.noWild, v => s.noWild = v);
            opt(T("Heure fig\u00e9e", "Frozen clock"), T("Le jour et la nuit s'arr\u00eatent", "Day and night stop"), s.freezeTime, delegate(bool v) { s.freezeTime = v; G.Model.GetWorldModel().pauseWorldTime = v; });

            opt(T("Succ\u00e8s Steam", "Steam achievements"), T("Les succ\u00e8s gagn\u00e9s ici vont vraiment sur Steam", "Achievements earned here really go to Steam"), s.steam, v => s.steam = v);

            Ui.Label(a, T("Heure", "Time") + " : " + G.Ctx.TimeDirector.CurrTimeString(), 20, y + 12, 300, 36, 26, true);
            string[] names = { T("Matin", "Morning"), T("Midi", "Noon"), T("Soir", "Evening"), T("Minuit", "Midnight") };
            float[] hours = { 6f, 12f, 18f, 0f };
            for (int i = 0; i < 4; i++)
            {
                float h = hours[i];
                Ui.Button(a, names[i], 16 + i * 153, y + 58, 145, 46, delegate { Unlocks.SetHour(h); }, Ui.Blue);
            }
            Ui.Button(a, T("Choisir des succ\u00e8s \u00e0 d\u00e9bloquer", "Choose achievements to unlock"), 16, y + 112, 608, 42, delegate { Menu.Show(Menu.AchievementsTab); });

            Transform b = Ui.Pane(p, 656, 0, W - 656, H);
            float w = W - 656;
            Title(b, T("D'un seul coup", "All at once"), null, w);
            Big(b, 58, w, "iconZoneRanch_upgrade", T("Tout d\u00e9bloquer", "Unlock everything"), T("Am\u00e9liorations, zones, d\u00e9fis, labo, D\u00e9corizateur et Slimepedia. Le club 7Zee reste \u00e0 ton niveau.", "Upgrades, zones, challenges, lab, Decorizer and Slimepedia. The 7Zee Club stays at your level."), T("D\u00e9bloquer", "Unlock"),
                delegate { Menu.Confirm(T("Tout d\u00e9bloquer ?", "Unlock everything?"), T("Tout est d\u00e9bloqu\u00e9 et rempli d'un coup, sauf le club 7Zee.", "Everything is unlocked and filled at once, except the 7Zee Club."), T("D\u00e9bloquer", "Unlock"), delegate { Unlocks.Everything(); Say("Tout est d\u00e9bloqu\u00e9.", "Everything is unlocked."); }); });
            Big(b, 236, w, "iconGadgetDrone", T("Construire le ranch", "Build the ranch"), T("Un enclos par slime, sa nourriture pr\u00e9f\u00e9r\u00e9e \u00e0 c\u00f4t\u00e9, et des drones partout. Environ une minute.", "One corral per slime, its favourite food next to it, and drones everywhere. About a minute."), T("Construire", "Build"), AskBuild);
            Big(b, 414, w, "iconZoneRanch", T("Retour \u00e0 la maison", "Go home"), T("Aussi avec la touche F8, menu ferm\u00e9.", "Also with the F8 key when the menu is closed."), T("Y aller", "Go"), delegate { Menu.Close(); Unlocks.GoHome(); });

            Transform c = Ui.Card(b, 16, 592, w - 32, 184);
            Ui.Icon(c, Ui.S("newbucks_coin"), 18, 14, 40);
            Ui.Label(c, G.Player.currency.ToString("N0"), 70, 12, 430, 44, 28, true);
            Ui.Button(c, "+ 10 000", 16, 66, 158, 46, delegate { G.Ctx.PlayerState.AddCurrency(10000, PlayerState.CoinsType.NORM); });
            Ui.Button(c, "+ 1 000 000", 182, 66, 180, 46, delegate { G.Ctx.PlayerState.AddCurrency(1000000, PlayerState.CoinsType.NORM); });
            Ui.Button(c, T("Remettre \u00e0 0", "Reset to 0"), 370, 66, 150, 46, delegate { s.money = false; G.Player.currency = 0; }, Ui.Blue);
            Ui.Label(c, T("Cl\u00e9s : ", "Keys: ") + G.Player.keys, 18, 124, 170, 46, 26, true);
            Ui.Button(c, "+ 1", 182, 124, 100, 46, delegate { G.Player.keys++; });
            Ui.Button(c, "+ 10", 290, 124, 100, 46, delegate { G.Player.keys += 10; });
        }

        static void Big(Transform p, float y, float w, string icon, string title, string text, string button, Action a)
        {
            Transform c = Ui.Card(p, 16, y, w - 32, 166);
            Ui.Icon(c, Ui.S(icon), 14, 18, 92);
            Ui.Label(c, title, 118, 10, w - 170, 40, 28, true);
            Ui.Label(c, text, 118, 50, w - 170, 62, 21, false, TextAlignmentOptions.TopLeft);
            Ui.Button(c, button, w - 32 - 226, 112, 210, 44, a);
        }

        static void AskBuild()
        {
            Menu.Work(delegate
            {
                Menu.Confirm(T("Construire le ranch ?", "Build the ranch?"), T("Tous les enclos actuels, leurs slimes et le contenu des silos seront remplac\u00e9s.", "All current plots, their slimes and silo contents will be replaced."), T("Construire", "Build"), delegate { Cheat.I.Job(Ranch.BuildAll()); });
            });
        }

        // ------------------------------------------------ enclos

        static string plot;
        static int plotTab, plotCount = -1;

        static string PlotName(PlotCfg c)
        {
            if (c.type == LandPlot.Id.EMPTY) return T("Emplacement vide", "Empty plot");
            string kind = G.Text("ui", "t." + c.type.ToString().ToLowerInvariant(), c.type.ToString());
            return c.content == Identifiable.Id.NONE ? kind : G.Name(c.content);
        }

        static Sprite PlotIcon(PlotCfg c)
        {
            if (c.content != Identifiable.Id.NONE) return G.Icon(c.content);
            PediaDirector.Id id;
            switch (c.type)
            {
                case LandPlot.Id.CORRAL: id = PediaDirector.Id.CORRAL; break;
                case LandPlot.Id.COOP: id = PediaDirector.Id.COOP; break;
                case LandPlot.Id.GARDEN: id = PediaDirector.Id.GARDEN; break;
                case LandPlot.Id.SILO: id = PediaDirector.Id.SILO; break;
                case LandPlot.Id.POND: id = PediaDirector.Id.POND; break;
                case LandPlot.Id.INCINERATOR: id = PediaDirector.Id.INCINERATOR; break;
                default: return null;
            }
            return G.Icon(id);
        }

        public static void Plots(Transform p)
        {
            Dictionary<Spot, PlotCfg> now = Ranch.ReadAll();
            const float LW = 640;
            Transform a = Ui.Pane(p, 0, 0, LW, H);
            int active = now.Values.Count(c => c.on && c.type != LandPlot.Id.EMPTY);
            Title(a, T("Les enclos", "Plots") + "  (" + active + " / " + now.Count + ")", null, LW);
            Ui.Button(a, T("Tout activer", "All on"), 16, 56, 196, 44, delegate { Menu.Work(delegate { Ranch.Switch(now.Keys.ToList(), now, true); }); });
            Ui.Button(a, T("Tout d\u00e9sactiver", "All off"), 220, 56, 196, 44, delegate
            {
                Menu.Work(delegate { Menu.Confirm(T("D\u00e9sactiver tous les enclos ?", "Turn all plots off?"), T("Les slimes sont retir\u00e9s. Tu pourras tout r\u00e9activer d'un clic.", "The slimes are removed. You can turn everything back on with one click."), T("D\u00e9sactiver", "Turn off"), delegate { Ranch.Switch(now.Keys.ToList(), now, false); }); });
            }, Ui.Blue);
            Ui.Button(a, T("Ranch complet", "Full ranch"), 424, 56, 200, 44, AskBuild, Ui.Blue);

            RectTransform list = Ui.Scroll(a, "plots", 16, 110, LW - 32, H - 126);
            float y = 0, w = LW - 62;
            foreach (IGrouping<Region, KeyValuePair<Spot, PlotCfg>> zone in now.GroupBy(kv => kv.Key.region))
            {
                List<Spot> spots = zone.Select(kv => kv.Key).ToList();
                bool any = zone.Any(kv => kv.Value.on && kv.Value.type != LandPlot.Id.EMPTY), known = zone.Any(kv => kv.Value.type != LandPlot.Id.EMPTY);
                Transform head = Ui.Box(list, "window_layer02", Ui.Far, 0, y, w, 50).transform;
                Ui.Label(head, Ranch.ZoneName(zone.Key), 16, 0, w - 190, 48, 26, true);
                if (known) Ui.Switch(head, any, w - 160, 5, on => Menu.Work(delegate { Ranch.Switch(spots, now, on); }));
                y += 56;
                foreach (KeyValuePair<Spot, PlotCfg> kv in zone)
                {
                    Spot s = kv.Key;
                    PlotCfg c = kv.Value;
                    Image row = Ui.Box(list, "window_layer02", plot == s.id ? Ui.Pale : Ui.Inner, 0, y, w, 62);
                    Ui.Icon(row.transform, PlotIcon(c), 8, 6, 50);
                    Ui.Label(row.transform, PlotName(c), 68, c.type == LandPlot.Id.EMPTY ? 14 : 3, w - 240, 34, 24, plot == s.id);
                    if (c.type != LandPlot.Id.EMPTY) Ui.Label(row.transform, G.Text("ui", "t." + c.type.ToString().ToLowerInvariant(), "") + (c.count > 0 ? "  \u00d7 " + c.count : ""), 68, 34, w - 240, 24, 18);
                    Ui.Click(row, delegate { plot = s.id; plotCount = -1; });
                    if (c.type != LandPlot.Id.EMPTY) Ui.Switch(row.transform, c.on, w - 160, 11, on => Menu.Work(delegate { plot = s.id; Ranch.Switch(new List<Spot> { s }, now, on); }));
                    y += 67;
                }
                y += 10;
            }
            Ui.Height(list, y);
            PlotDetail(Ui.Pane(p, LW + 16, 0, W - LW - 16, H), W - LW - 16, now);
        }

        public static void SelectPlot(string id) { plot = id; plotCount = -1; plotTab = 0; }
        public static void Picker(Transform p, float w) { PlotDetail(p, w, Ranch.ReadAll(), 5); }

        static void Put(Spot s, Identifiable.Id content, int count)
        {
            Menu.Work(delegate { if (count > 0 && Identifiable.IsSlime(content)) Cheat.Cfg.slimes = count; Ranch.Change(s, content, count); Menu.ClosePicker(); });
        }

        static void PlotDetail(Transform p, float w, Dictionary<Spot, PlotCfg> now, int cols = 4)
        {
            Spot s = now.Keys.FirstOrDefault(x => x.id == plot) ?? now.Keys.FirstOrDefault();
            if (s == null) return;
            plot = s.id;
            PlotCfg c = now[s];
            Transform top = Ui.Card(p, 16, 16, w - 32, 200);
            Ui.Icon(top, PlotIcon(c), 14, 12, 96);
            Ui.Label(top, PlotName(c), 124, 8, w - 170, 44, 30, true);
            Ui.Label(top, Ranch.ZoneName(s.region) + (c.food != Identifiable.Id.NONE && Identifiable.IsSlime(c.content) ? "\n" + T("Mange : ", "Eats: ") + G.Name(c.food) : ""), 124, 50, w - 170, 58, 20, false, TextAlignmentOptions.TopLeft);
            if (plotCount < 0) plotCount = Identifiable.IsSlime(c.content) && c.count > 0 ? Mathf.Min(c.count, 50) : Cheat.Cfg.slimes;
            TextMeshProUGUI n = Ui.Label(top, "", 18, 110, w - 80, 34, 22, true);
            Action show = () => n.text = T("Nombre de slimes : ", "Number of slimes: ") + plotCount;
            show();
            Ui.Slide(top, 18, 146, w - 240, 1, 50, plotCount, true, v => { plotCount = (int)v; show(); });
            bool canCount = c.on && Identifiable.IsSlime(c.content);
            Button apply = Ui.Button(top, T("Appliquer", "Apply"), w - 204, 144, 156, 44, delegate { Put(s, c.content, plotCount); });
            apply.interactable = canCount;

            Ui.Label(p, T("Changer ce qu'il y a dedans", "Change what is inside"), 20, 226, w - 40, 36, 26, true);
            string[] tabs = { "Slimes", T("L\u00e9gumes", "Veggies"), "Fruits", T("Poules", "Hens"), "Silo" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                Image b = Ui.Box(p, "tab_capsule", plotTab == i ? Ui.Yellow : Ui.Mint, 16 + i * ((w - 32) / 5), 266, (w - 32) / 5 - 6, 40);
                Ui.Label(b.transform, tabs[i], 8, 0, (w - 32) / 5 - 22, 37, 21, false, TextAlignmentOptions.Midline);
                Ui.Click(b, delegate { plotTab = k; Menu.ResetScroll("content"); });
            }
            List<Identifiable.Id> ids;
            Func<Identifiable.Id, bool> ok = i => G.Lookup.GetPrefab(i) != null;
            if (plotTab == 0) ids = Identifiable.SLIME_CLASS.Where(i => ok(i) && !Identifiable.IsTarr(i) && i != Identifiable.Id.GLITCH_SLIME && i != Identifiable.Id.QUICKSILVER_SLIME).ToList();
            else if (plotTab == 1) ids = Identifiable.VEGGIE_CLASS.Where(ok).ToList();
            else if (plotTab == 2) ids = Identifiable.FRUIT_CLASS.Where(i => ok(i) && i != Identifiable.Id.KOOKADOBA_FRUIT).ToList();
            else if (plotTab == 3) ids = Identifiable.MEAT_CLASS.Where(i => ok(i) && !Identifiable.IsChick(i)).ToList();
            else
            {
                Ui.Button(p, T("Mettre un silo vide ici", "Put an empty silo here"), w / 2 - 170, 340, 340, 52, delegate { Put(s, Identifiable.Id.NONE, 0); });
                return;
            }
            Grid(p, "content", ids.OrderBy(G.Name).Select(i => new Cell { icon = G.Icon(i), name = G.Name(i), on = i == c.content, click = delegate { Put(s, i, plotCount); } }).ToList(), 16, 316, w - 32, H - 332, cols);
        }

        // ------------------------------------------------ grille d'icones

        class Cell { public Sprite icon, icon2; public string name, badge; public bool on, dim; public Action click; }

        static void Grid(Transform p, string key, List<Cell> cells, float x, float y, float w, float h, int cols)
        {
            RectTransform c = Ui.Scroll(p, key, x, y, w, h);
            float cw = (w - 30) / cols, ch = 142;
            for (int i = 0; i < cells.Count; i++)
            {
                Cell e = cells[i];
                Image b = Ui.Box(c, "window_layer02", e.on ? Ui.Pale : Ui.Inner, i % cols * cw, i / cols * ch, cw - 6, ch - 6);
                if (e.icon2 != null) { Ui.Icon(b.transform, e.icon, cw / 2 - 62, 6, 68); Ui.Icon(b.transform, e.icon2, cw / 2 - 12, 18, 62); }
                else
                {
                    Image im = Ui.Icon(b.transform, e.icon, (cw - 6) / 2 - 41, 6, 82);
                    if (im != null && e.dim) im.color = new Color(0.25f, 0.25f, 0.25f, 0.5f);
                }
                if (e.badge != null) Ui.Label(b.transform, e.badge, 8, 2, cw - 24, 26, 18, true, TextAlignmentOptions.MidlineRight);
                Ui.Label(b.transform, e.name, 6, 88, cw - 18, 46, 18, e.on, TextAlignmentOptions.Midline);
                Ui.Click(b, e.click);
            }
            Ui.Height(c, Mathf.Ceil((float)cells.Count / cols) * ch);
        }

        // ------------------------------------------------ drones

        static Region droneZone;

        public static void DroneList(Transform p)
        {
            Settings s = Cheat.Cfg;
            List<DroneInfo> all = Drones.All();
            List<Region> zones = Drones.Zones();
            foreach (DroneInfo d in all) if (d.region != null && !zones.Contains(d.region)) zones.Add(d.region);
            if (droneZone == null || !zones.Contains(droneZone)) droneZone = zones.FirstOrDefault(z => all.Any(d => d.region == z)) ?? zones.FirstOrDefault();

            const float LW = 640;
            Transform a = Ui.Pane(p, 0, 0, LW, H);
            Title(a, "Drones  (" + all.Count(d => d.on) + " / " + all.Count + ")", null, LW);
            Ui.Button(a, T("Tout activer", "All on"), 16, 56, 196, 44, delegate { Drones.Switch(all, true); Say("Tous les drones travaillent.", "All drones are working."); });
            Ui.Button(a, T("Tout d\u00e9sactiver", "All off"), 220, 56, 196, 44, delegate { Drones.Switch(all, false); Say("Tous les drones sont \u00e0 l'arr\u00eat.", "All drones are stopped."); }, Ui.Blue);
            Ui.Button(a, T("Installer partout", "Install everywhere"), 424, 56, 200, 44, delegate { Menu.Work(delegate { Cheat.I.Job(Drones.Install(Drones.Zones())); }); }, Ui.Blue);

            RectTransform list = Ui.Scroll(a, "zones", 16, 110, LW - 32, 400);
            float y = 0, w = LW - 62;
            foreach (Region zone in zones)
            {
                Region z = zone;
                List<DroneInfo> mine = all.Where(d => d.region == z).ToList();
                Image row = Ui.Box(list, "window_layer02", z == droneZone ? Ui.Pale : Ui.Inner, 0, y, w, 62);
                Ui.Icon(row.transform, Ui.S("iconGadgetDrone"), 8, 6, 50);
                Ui.Label(row.transform, Ranch.ZoneName(z), 68, 3, w - 240, 34, 24, z == droneZone);
                Ui.Label(row.transform, mine.Count == 0 ? T("Aucun drone", "No drones") : mine.Count + (mine.Count == 1 ? " drone" : " drones"), 68, 34, w - 240, 24, 18);
                Ui.Click(row, delegate { droneZone = z; });
                if (mine.Count > 0) Ui.Switch(row.transform, mine.Any(d => d.on), w - 160, 11, on => Drones.Switch(mine, on));
                y += 67;
            }
            Ui.Height(list, y);

            Ui.Option(a, T("Batterie infinie", "Infinite battery"), T("Les drones ne s'arr\u00eatent jamais", "Drones never stop"), s.dronePower, 16, 524, LW - 32, delegate(bool v) { s.dronePower = v; s.Save(); });
            Transform c = Ui.Card(a, 16, 596, LW - 32, 180);
            TextMeshProUGUI sp = Ui.Label(c, "", 18, 6, 560, 34, 24, true), nb = Ui.Label(c, "", 18, 88, 560, 34, 24, true);
            Action show = delegate { sp.text = T("Vitesse : \u00d7 ", "Speed: \u00d7 ") + s.droneSpeed.ToString("0.0"); nb.text = T("Drones par zone (\u00e0 l'installation) : ", "Drones per zone (when installing): ") + s.dronesPerZone; };
            show();
            Ui.Slide(c, 18, 42, 570, 2, 10, s.droneSpeed * 2, true, v => { s.droneSpeed = v / 2f; show(); });
            Ui.Slide(c, 18, 124, 570, 1, 8, s.dronesPerZone, true, v => { s.dronesPerZone = (int)v; show(); });

            float rw = W - LW - 16;
            Transform b = Ui.Pane(p, LW + 16, 0, rw, H);
            if (droneZone == null) return;
            Region cur = droneZone;
            List<DroneInfo> here = all.Where(d => d.region == cur).ToList();
            Title(b, Ranch.ZoneName(cur), null, rw);
            Ui.Button(b, T("Installer ici", "Install here"), 16, 56, 250, 44, delegate { Menu.Work(delegate { Cheat.I.Job(Drones.Install(new List<Region> { cur })); }); });
            Ui.Button(b, T("Retirer d'ici", "Remove from here"), 276, 56, 250, 44, delegate { Menu.Work(delegate { Cheat.I.Job(Drones.Remove(new List<Region> { cur })); }); }, Ui.Blue);
            RectTransform right = Ui.Scroll(b, "drones", 16, 110, rw - 32, H - 126);
            float yy = 0, ww = rw - 62;
            int n = 0;
            foreach (DroneInfo drone in here)
            {
                DroneInfo d = drone;
                Transform card = Ui.Card(right, 0, yy, ww, 138);
                Ui.Icon(card, G.Icon(d.model.ident), 8, 10, 62);
                Ui.Label(card, "Drone " + ++n, 80, 8, 200, 44, 26, true);
                Ui.Switch(card, d.on, ww - 162, 12, on => Drones.Switch(new[] { d }, on));
                List<string> jobs = Drones.Describe(d.model);
                Ui.Label(card, jobs.Count == 0 ? T("Aucun programme", "No program") : string.Join("\n", jobs.ToArray()), 80, 58, ww - 96, 72, 19, false, TextAlignmentOptions.TopLeft);
                yy += 146;
            }
            if (here.Count == 0) Ui.Label(right, T("Aucun drone dans cette zone.\nClique sur \u00ab Installer ici \u00bb.", "No drones in this zone.\nClick \"Install here\"."), 10, 60, ww - 20, 100, 26, false, TextAlignmentOptions.Midline);
            Ui.Height(right, yy);
        }

        // ------------------------------------------------ club 7Zee

        static int rank = -1;

        static string RewardText(int level, int i) { return G.Text("ui", "m.partner_rank." + level + ".reward." + i, "?"); }

        public static void SevenZee(Transform p)
        {
            CorporatePartnerUI.RankEntry[] ranks = Unlocks.Ranks();
            int now = Unlocks.Rank;
            if (rank < 0) rank = now;
            Transform top = Ui.Pane(p, 0, 0, W, 286);
            Ui.Icon(top, Ui.S("iconPartnerPedia"), 14, 10, 116);
            Ui.Label(top, T("Club de R\u00e9compenses 7Zee", "7Zee Rewards Club"), 146, 14, 560, 50, 36, true);
            Ui.Label(top, T("Ton niveau actuel : ", "Your current level: ") + now + " / " + Unlocks.MaxRank, 146, 66, 560, 40, 26);
            RectTransform ribbon = Ui.Node(top, "ruban", 700, 16, 510, 100);

            TextMeshProUGUI chosen = Ui.Label(top, "", 24, 138, 800, 36, 26, true);
            Ui.Label(top, T("Glisse la barre pour choisir", "Drag the bar to choose"), W - 480, 138, 456, 36, 22, false, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i <= Unlocks.MaxRank; i += i == 25 ? 3 : 5)
                Ui.Label(top, i.ToString(), 82 + 11 + (W - 164 - 22) * i / Unlocks.MaxRank - 25, 214, 50, 26, 20, false, TextAlignmentOptions.Midline);

            const float Y = 302, LW = 500;
            RectTransform left = Ui.Node(p, "gauche", 0, Y, LW, H - Y), right = Ui.Node(p, "droite", LW + 16, Y, W - LW - 16, H - Y);
            RectTransform button = Ui.Node(top, "bouton", 0, 236, W, 46);
            List<KeyValuePair<Image, int>> rows = new List<KeyValuePair<Image, int>>();

            Action update = delegate
            {
                Empty(ribbon); Empty(left); Empty(button);
                chosen.text = T("Niveau choisi : ", "Chosen level: ") + rank;
                CorporatePartnerUI.RankEntry e = rank > 0 && rank <= ranks.Length ? ranks[rank - 1] : null;
                if (e != null)
                {
                    Image b = Ui.Box(ribbon, "", Color.white, 0, 0, 510, 98);
                    b.sprite = e.rewardBanner; b.type = Image.Type.Simple;
                    Ui.Label(ribbon, rank.ToString(), 14, 16, 76, 64, 34, true, TextAlignmentOptions.Midline);
                    Ui.Label(ribbon, G.Text("ui", "m.partner_rank." + rank, ""), 116, 18, 330, 60, 34, true, TextAlignmentOptions.MidlineLeft, Ui.White);
                }
                Transform l = Ui.Pane(left, 0, 0, LW, H - Y);
                Ui.Label(l, rank == 0 ? T("Pas encore membre du club", "Not a club member yet") : T("Ce que donne le niveau ", "What you get at level ") + rank, 20, 8, LW - 40, 44, 26, true);
                if (e != null)
                {
                    int n = Mathf.Min(3, e.rewardIcons.Length);
                    for (int i = 0; i < n; i++)
                    {
                        Transform c = Ui.Card(l, 16, 58 + i * 108, LW - 32, 100);
                        Ui.Icon(c, e.rewardIcons[i], 10, 8, 84);
                        Ui.Label(c, RewardText(rank, i + 1), 108, 8, LW - 160, 84, 26, true);
                    }
                    Ui.Label(l, T("Prix normal : ", "Normal price: ") + e.cost.ToString("N0") + " Newbucks", 20, H - Y - 90, LW - 40, 34, 22);
                }
                int diff = rank - now;
                Ui.Label(l, diff > 0 ? T("Tu gagnes ", "You gain ") + diff + T(diff == 1 ? " niveau." : " niveaux.", diff == 1 ? " level." : " levels.") : diff < 0 ? T("Tu perds les cadeaux des niveaux ", "You lose the rewards of levels ") + (rank + 1) + T(" \u00e0 ", " to ") + now + "." : T("C'est ton niveau actuel.", "This is your current level."), 20, H - Y - 52, LW - 40, 40, 22, diff != 0);
                Button go = Ui.Button(button, diff == 0 ? T("D\u00e9j\u00e0 \u00e0 ce niveau", "Already at this level") : T("Passer au niveau ", "Go to level ") + rank, W / 2 - 180, 0, 360, 46, delegate
                {
                    int to = rank;
                    Unlocks.SetRank(to);
                    Menu.Sound(G.Game.UITemplates.purchaseUpgradeCue);
                    Say("Club 7Zee : niveau " + to + ".", "7Zee Club: level " + to + ".");
                });
                go.interactable = diff != 0;
                foreach (KeyValuePair<Image, int> r in rows) r.Key.color = r.Value == rank ? Ui.Yellow : r.Value < rank ? Ui.Mint : Ui.Inner;
            };

            Slider s = Ui.Slide(top, 82, 176, W - 164, 0, Unlocks.MaxRank, rank, true, v => { rank = (int)v; update(); });
            Ui.Button(top, "-", 18, 174, 54, 44, delegate { rank = Mathf.Max(0, rank - 1); }, Ui.Blue);
            Ui.Button(top, "+", W - 72, 174, 54, 44, delegate { rank = Mathf.Min(Unlocks.MaxRank, rank + 1); }, Ui.Blue);

            Transform rp = Ui.Pane(right, 0, 0, W - LW - 16, H - Y);
            Ui.Label(rp, T("Tous les niveaux", "All levels"), 20, 8, 400, 44, 26, true);
            RectTransform list = Ui.Scroll(rp, "ranks", 16, 56, W - LW - 48, H - Y - 72);
            float y = 0, w = W - LW - 78;
            for (int k = 1; k <= ranks.Length; k++)
            {
                int level = k;
                Sprite[] icons = ranks[k - 1].rewardIcons;
                int n = Mathf.Min(3, icons.Length);
                float h = 16 + n * 32;
                h = Mathf.Max(h, 64);
                Image row = Ui.Box(list, "window_layer02", Ui.Inner, 0, y, w, h);
                Ui.Label(row.transform, k.ToString(), 6, 0, 54, h - 2, 28, true, TextAlignmentOptions.Midline);
                Ui.Label(row.transform, G.Text("ui", "m.partner_rank." + k, ""), 64, 0, 190, h - 2, 21, true);
                for (int i = 0; i < n; i++)
                {
                    float yy = (h - n * 32) / 2 + i * 32;
                    Ui.Icon(row.transform, icons[i], 262, yy + 1, 30);
                    Ui.Label(row.transform, RewardText(k, i + 1), 300, yy, w - 310, 32, 20);
                }
                Ui.Click(row, delegate { rank = level; });
                rows.Add(new KeyValuePair<Image, int>(row, k));
                y += h + 5;
            }
            Ui.Height(list, y);
            update();
        }

        static void Empty(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }

        // ------------------------------------------------ objets

        static int itemTab;
        static string search = "";
        static object item;      // Identifiable.Id ou Gadget.Id
        static int amount = 20;

        static List<Identifiable.Id> ItemsOf(int tab)
        {
            HashSet<Identifiable.Id>[] sets = { Identifiable.SLIME_CLASS, Identifiable.LARGO_CLASS, Identifiable.PLORT_CLASS, Identifiable.VEGGIE_CLASS, Identifiable.FRUIT_CLASS, Identifiable.MEAT_CLASS, Identifiable.CRAFT_CLASS, null, Identifiable.TOY_CLASS };
            IEnumerable<Identifiable.Id> r;
            if (tab == 7) r = Identifiable.ECHO_CLASS.Union(Identifiable.ECHO_NOTE_CLASS).Union(Identifiable.ORNAMENT_CLASS);
            else if (tab == 5) r = Identifiable.MEAT_CLASS.Union(Identifiable.CHICK_CLASS);
            else if (tab == 6) r = Identifiable.CRAFT_CLASS.Union(Identifiable.TOFU_CLASS);
            else if (tab == 0) r = Identifiable.SLIME_CLASS.Union(Identifiable.TARR_CLASS);
            else r = sets[tab];
            return r.Where(i => i != Identifiable.Id.GLITCH_TARR_SLIME && G.Lookup.GetPrefab(i) != null).ToList();
        }

        static bool Match(string name) { return search.Length == 0 || System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(name, search, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0; }

        static Cell ItemCell(Identifiable.Id i)
        {
            Cell c = new Cell { name = G.Name(i), icon = ItemIcon(i), on = item is Identifiable.Id && (Identifiable.Id)item == i, click = delegate { item = i; } };
            if (Identifiable.IsLargo(i))
            {
                SlimeDefinition d = G.Game.SlimeDefinitions.GetSlimeByIdentifiableId(i);
                if (d != null && d.BaseSlimes != null && d.BaseSlimes.Length > 1) { c.icon = G.Icon(d.BaseSlimes[0].IdentifiableId); c.icon2 = G.Icon(d.BaseSlimes[1].IdentifiableId); }
            }
            return c;
        }

        static Sprite ItemIcon(Identifiable.Id i)
        {
            if (Identifiable.IsToy(i)) { try { return G.Lookup.GetToyDefinition(i).Icon; } catch { } }
            return G.Icon(i);
        }

        public static void Items(Transform p)
        {
            const float RW = 420;
            float lw = W - RW - 16;
            Transform a = Ui.Pane(p, 0, 0, lw, H);
            string[] tabs = { "Slimes", "Largos", T("Plortes", "Plorts"), T("L\u00e9gumes", "Veggies"), "Fruits", T("Viande", "Meat"), T("Ressources", "Resources"), T("D\u00e9co", "Decor"), T("Jouets", "Toys"), "Gadgets" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                float tw = (lw - 32) / 5;
                Image b = Ui.Box(a, "tab_capsule", itemTab == i ? Ui.Yellow : Ui.Mint, 16 + i % 5 * tw, 14 + i / 5 * 46, tw - 6, 40);
                Ui.Label(b.transform, tabs[i], 8, 0, tw - 22, 37, 22, false, TextAlignmentOptions.Midline);
                Ui.Click(b, delegate { itemTab = k; Menu.ResetScroll("items"); });
            }
            RectTransform holder = Ui.Node(a, "grille", 0, 162, lw, H - 178);
            Action fill = delegate
            {
                Empty(holder);
                List<Cell> cells = itemTab == 9
                    ? G.Gadgets.Where(g => Match(G.Name(g))).Select(g => new Cell { name = G.Name(g), icon = G.Icon(g), on = item is Gadget.Id && (Gadget.Id)item == g, click = delegate { item = g; } }).ToList()
                    : (search.Length > 0 ? Enumerable.Range(0, 9).SelectMany(ItemsOf).Distinct() : ItemsOf(itemTab)).Where(i => Match(G.Name(i))).Select(ItemCell).ToList();
                if (cells.Count == 0) Ui.Label(holder, T("Rien ne correspond.", "Nothing matches."), 20, 40, lw - 40, 50, 26, false, TextAlignmentOptions.Midline);
                Grid(holder, "items", cells.OrderBy(c => c.name).ToList(), 16, 0, lw - 32, H - 178, 5);
            };
            Ui.Field(a, T("Chercher un objet...", "Search for an item..."), search, 16, 110, lw - 32, delegate(string t) { search = t.Trim(); Menu.ResetScroll("items"); fill(); });
            fill();

            Transform d = Ui.Pane(p, lw + 16, 0, RW, H);
            if (item == null) { Ui.Label(d, T("Choisis un objet \u00e0 gauche.", "Pick an item on the left."), 30, 200, RW - 60, 100, 28, false, TextAlignmentOptions.Midline); return; }
            Transform card = Ui.Card(d, 16, 16, RW - 32, 270);
            bool gadget = item is Gadget.Id;
            Identifiable.Id id = gadget ? Identifiable.Id.NONE : (Identifiable.Id)item;
            string name = gadget ? G.Name((Gadget.Id)item) : G.Name(id);
            Cell cell = gadget ? new Cell { icon = G.Icon((Gadget.Id)item) } : ItemCell(id);
            if (cell.icon2 != null) { Ui.Icon(card, cell.icon, 60, 16, 150); Ui.Icon(card, cell.icon2, 176, 30, 140); }
            else Ui.Icon(card, cell.icon, (RW - 32) / 2 - 88, 10, 176);
            Ui.Label(card, name, 14, 190, RW - 60, 70, 30, true, TextAlignmentOptions.Midline);

            TextMeshProUGUI q = Ui.Label(d, "", 24, 296, RW - 48, 40, 28, true);
            Action show = () => q.text = T("Quantit\u00e9 : ", "Quantity: ") + amount;
            show();
            Slider s = Ui.Slide(d, 24, 338, RW - 48, 1, 999, amount, true, v => { amount = (int)v; show(); });
            int[] quick = { 1, 20, 100, 999 };
            for (int i = 0; i < 4; i++) { int v = quick[i]; Ui.Button(d, v.ToString(), 20 + i * 96, 386, 90, 42, delegate { amount = v; }, Ui.Blue); }

            float y = 446;
            Action<string, bool, Action> dest = delegate(string label, bool can, Action give)
            {
                Button b = Ui.Button(d, label, 30, y, RW - 60, 50, give);
                b.interactable = can;
                y += 58;
            };
            if (gadget)
            {
                Gadget.Id g = (Gadget.Id)item;
                dest(T("Ajouter au labo", "Add to the lab"), true, delegate { int have; G.Model.GetGadgetsModel().gadgets.TryGetValue(g, out have); Unlocks.StockGadget(g, Mathf.Min(Cheat.Stock, have + amount)); Cheat.I.Say("+ " + amount + "  " + name); });
                return;
            }
            dest(T("Dans l'aspipack", "Into the vacpack"), Give.CanVac(id), delegate { Cheat.I.Say(Give.Vacpack(id, amount) ? "+ " + amount + "  " + name : T("Aspipack plein : lib\u00e8re un emplacement.", "Vacpack full: free a slot.")); });
            dest(T("\u00c0 la raffinerie", "Into the refinery"), Give.CanRefine(id), delegate { Give.Refinery(id, amount); Cheat.I.Say("+ " + amount + "  " + name + T(" (999 maximum)", " (999 max)")); });
            dest(T("Au D\u00e9corizateur", "Into the Decorizer"), Give.IsDeco(id), delegate { Give.Decorizer(id, amount); Cheat.I.Say("+ " + amount + "  " + name); });
            dest(T("Devant moi", "In front of me"), Give.CanSpawn(id), delegate { Give.InFront(id, amount); int n = Mathf.Min(amount, Give.MaxInFront); Cheat.I.Say(n + "  " + name + T(" devant toi.", " in front of you.")); });
            Ui.Label(d, T("Devant toi : 100 au maximum \u00e0 la fois.", "In front of you: 100 at most at once."), 24, y + 6, RW - 48, 40, 19, false, TextAlignmentOptions.Midline);
        }

        // ------------------------------------------------ decorizateur

        static int decoTab, decoAmount = 999;

        public static void Deco(Transform p)
        {
            HashSet<Identifiable.Id>[] sets = { Identifiable.ECHO_CLASS, Identifiable.ECHO_NOTE_CLASS, Identifiable.ORNAMENT_CLASS };
            string[] names = { T("\u00c9chos", "Echoes"), T("Notes de musique", "Echo notes"), T("D\u00e9corations", "Ornaments") };
            Identifiable.Id[] icons = { Identifiable.Id.BLUE_ECHO, Identifiable.Id.ECHO_NOTE_01, Identifiable.Id.HEART_ORNAMENT };
            Transform top = Ui.Pane(p, 0, 0, W, 286);
            Title(top, T("Le D\u00e9corizateur", "The Decorizer"), Unlocks.Rank < 13 ? T("Pour l'utiliser au ranch, il faut le niveau 13 du club 7Zee.", "To use it on the ranch you need 7Zee Club level 13.") : T("Clique sur un objet en bas pour le remplir tout seul.", "Click an item below to fill just that one."), W);
            float cw = (W - 32) / 3;
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Transform c = Ui.Card(top, 16 + i * cw, 86, cw - 8, 120);
                Ui.Icon(c, G.Icon(icons[i]), 10, 14, 88);
                Ui.Label(c, names[i], 108, 6, cw - 126, 34, 24, true);
                Ui.Label(c, sets[i].Sum(x => Unlocks.DecoCount(x)).ToString("N0") + T(" en r\u00e9serve", " in storage"), 108, 38, cw - 126, 28, 20);
                Ui.Button(c, T("Remplir", "Fill"), 104, 70, 130, 42, delegate { Unlocks.SetDeco(sets[k], decoAmount); Say("D\u00e9corizateur rempli.", "Decorizer filled."); });
                Ui.Button(c, T("Vider", "Empty"), 240, 70, 120, 42, delegate { Unlocks.SetDeco(sets[k], 0); }, Ui.Blue);
            }
            TextMeshProUGUI q = Ui.Label(top, "", 24, 226, 330, 40, 24, true);
            Action show = () => q.text = T("Quantit\u00e9 de chaque : ", "Amount of each: ") + decoAmount;
            show();
            Ui.Slide(top, 360, 226, 520, 1, 999, decoAmount, true, v => { decoAmount = (int)v; show(); });
            Ui.Button(top, T("Tout remplir", "Fill everything"), W - 316, 222, 300, 50, delegate { foreach (HashSet<Identifiable.Id> s in sets) Unlocks.SetDeco(s, decoAmount); Say("D\u00e9corizateur rempli.", "Decorizer filled."); });

            Transform b = Ui.Pane(p, 0, 302, W, H - 302);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Image t = Ui.Box(b, "tab_capsule", decoTab == i ? Ui.Yellow : Ui.Mint, 16 + i * 260, 12, 250, 40);
                Ui.Label(t.transform, names[i], 8, 0, 234, 37, 22, false, TextAlignmentOptions.Midline);
                Ui.Click(t, delegate { decoTab = k; Menu.ResetScroll("deco"); });
            }
            Grid(b, "deco", sets[decoTab].Where(i => G.Lookup.GetPrefab(i) != null).Select(i => new Cell { name = G.Name(i), icon = G.Icon(i), badge = Unlocks.DecoCount(i).ToString(), dim = Unlocks.DecoCount(i) == 0, click = delegate { Unlocks.SetDeco(new[] { i }, decoAmount); } }).ToList(), 16, 62, W - 32, H - 302 - 76, 8);
        }

        // ------------------------------------------------ zones

        public static void Zones(Transform p)
        {
            Transform a = Ui.Pane(p, 0, 0, W, H);
            List<Place> places = Unlocks.Places;
            Title(a, T("Les lieux", "Places"), T("Ouvre ou ferme chaque lieu, et vas-y directement.", "Open or close each place, and go there directly."), W);
            Ui.Button(a, T("Tout ouvrir", "Open all"), W - 246, 18, 230, 48, delegate { foreach (Place x in places) Unlocks.SetOpen(x, true); G.Ctx.PlayerState.UnlockAllMaps(); Say("Tous les lieux sont ouverts.", "All places are open."); });
            RectTransform list = Ui.Scroll(a, "places", 16, 90, W - 32, H - 106);
            float cw = (W - 62) / 2;
            for (int i = 0; i < places.Count; i++)
            {
                Place x = places[i];
                bool free = x.progress.Length + x.doors.Length + x.slots.Length == 0, open = free || Unlocks.IsOpen(x);
                Transform c = Ui.Card(list, i % 2 * cw, i / 2 * 116, cw - 8, 108);
                Image im = Ui.Icon(c, x.icon == null ? G.Icon(PediaDirector.Id.KEYS) : Ui.S(x.icon), 10, 10, 88);
                if (im != null && !open) im.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
                Ui.Label(c, Unlocks.NameOf(x), 110, 6, cw - 130, 44, 26, true);
                if (free) Ui.Label(c, T("Toujours ouvert", "Always open"), 110, 54, 220, 42, 21);
                else Ui.Switch(c, open, 108, 54, delegate(bool on) { Unlocks.SetOpen(x, on); Cheat.I.Say(Unlocks.NameOf(x) + (on ? T(" : ouvert.", ": open.") : T(" : ferm\u00e9.", ": closed."))); }, T("Ouvert", "Open"), T("Ferm\u00e9", "Closed"));
                if (x.canGo) Ui.Button(c, T("Y aller", "Go there"), cw - 196, 53, 172, 44, delegate { Unlocks.Go(x); Menu.Close(); }, Ui.Blue);
            }
            Ui.Height(list, Mathf.Ceil(places.Count / 2f) * 116);
        }

        // ------------------------------------------------ defis

        static readonly Dictionary<ExchangeDirector.NonIdentReward, string> rewardNames = new Dictionary<ExchangeDirector.NonIdentReward, string>();

        static string RewardName(ExchangeDirector.NonIdentReward r)
        {
            switch (r)
            {
                case ExchangeDirector.NonIdentReward.OGDEN_MIX: return G.Text("pedia", "m.upgrade.name.garden.miracle_mix", "Miracle Mix");
                case ExchangeDirector.NonIdentReward.OGDEN_GARDEN: return G.Text("pedia", "m.upgrade.name.garden.deluxe_garden", T("Jardin de luxe", "Deluxe Garden"));
                case ExchangeDirector.NonIdentReward.OGDEN_RANCH: return G.Text("pedia", "t.ogden_retreat", "Ogden's Retreat");
                case ExchangeDirector.NonIdentReward.MOCHI_EXTRA_MILE: return T("L'effort de Mochi", "The Extra Mile");
                case ExchangeDirector.NonIdentReward.MOCHI_COOP: return G.Text("pedia", "m.upgrade.name.coop.deluxe_coop", T("Poulailler de luxe", "Deluxe Coop"));
                case ExchangeDirector.NonIdentReward.MOCHI_RANCH: return G.Text("pedia", "t.mochi_manor", "Mochi's Manor");
                case ExchangeDirector.NonIdentReward.VIKTOR_CHICKEN_CLONER: return G.Name(Gadget.Id.CHICKEN_CLONER);
                case ExchangeDirector.NonIdentReward.VIKTOR_DELUXE_DRONES: return G.Name(Gadget.Id.DRONE_ADVANCED);
                case ExchangeDirector.NonIdentReward.VIKTOR_RANCH: return G.Text("pedia", "t.viktor_lab", "Viktor's Workshop");
                default: return r.ToString();
            }
        }

        public static void Challenges(Transform p)
        {
            ExchangeDirector x = G.Ctx.ExchangeDirector;
            float cw = (W + 16) / 3;
            for (int i = 0; i < Unlocks.Ranchers.Length; i++)
            {
                Unlocks.Rancher r = Unlocks.Ranchers[i];
                int done = Mathf.Clamp(G.Progress.GetProgress(r.rewards), 0, 3);
                Transform c = Ui.Pane(p, i * cw, 0, cw - 16, 640);
                Ui.Icon(c, x.GetRancherIcon(r.id) ?? x.GetRancherImage(r.id), 14, 12, 104);
                string name = G.Text("exchange", "m.rancher." + r.id, r.id);
                Ui.Label(c, name, 128, 12, cw - 160, 60, 30, true);
                Ui.Label(c, done == 3 ? T("Tous les d\u00e9fis sont finis !", "All challenges done!") : T("D\u00e9fis finis : ", "Challenges done: ") + done + " / 3", 128, 70, cw - 160, 40, 21);
                ExchangeDirector.RewardLevel[] steps = Unlocks.Steps(r).rewardLevels;
                for (int k = 0; k < steps.Length && k < 3; k++)
                {
                    int level = k + 1;
                    bool ok = done >= level;
                    Transform e = Ui.Card(c, 14, 130 + k * 136, cw - 44, 128);
                    Image im = Ui.Icon(e, x.GetSpecRewardIcon(steps[k].reward), 8, 8, 72);
                    if (im != null && !ok) im.color = new Color(0.4f, 0.4f, 0.4f, 0.7f);
                    Ui.Label(e, RewardName(steps[k].reward), 88, 4, cw - 140, 40, 23, true);
                    Ui.Icon(e, G.Icon(steps[k].requestedItem), 90, 44, 34);
                    Ui.Label(e, "\u00d7 " + steps[k].count + "  " + G.Name(steps[k].requestedItem), 128, 44, cw - 184, 34, 18);
                    Ui.Switch(e, ok, 88, 82, on => { Unlocks.SetRancher(r, on ? level : level - 1); Menu.Sound(G.Game.UITemplates.purchaseCue); }, T("Fini", "Done"), T("Pas fini", "Not done"));
                }
                Ui.Button(c, T("Finir tous ses d\u00e9fis", "Finish them all"), 30, 556, cw - 76, 52, delegate { Unlocks.SetRancher(r, 3); Cheat.I.Say(name + T(" : d\u00e9fis finis.", ": challenges done.")); });
            }
            Transform d = Ui.Pane(p, 0, 656, W, H - 656);
            Title(d, T("La commande du jour", "Today's order"), null, 700);
            bool has = Unlocks.HasDaily;
            string text = T("Aucune commande en cours.", "No order right now.");
            if (has)
            {
                List<ExchangeDirector.RequestedItemEntry> q = x.GetOfferRequests(ExchangeDirector.OfferType.GENERAL);
                if (q != null) text = string.Join("   ", q.Select(e => "\u00d7 " + e.count + " " + (e.id == Identifiable.Id.NONE ? e.specReward.ToString() : G.Name(e.id))).ToArray());
            }
            Ui.Label(d, text, 20, 56, W - 360, 66, 22, false, TextAlignmentOptions.TopLeft);
            Button b = Ui.Button(d, T("Recevoir les r\u00e9compenses", "Get the rewards"), W - 336, 40, 320, 54, delegate { Unlocks.FinishDaily(); Say("R\u00e9compenses re\u00e7ues, devant toi.", "Rewards received, in front of you."); });
            b.interactable = has;
        }

        // ------------------------------------------------ aspipack

        public static void Vacpack(Transform p)
        {
            Transform a = Ui.Pane(p, 0, 0, W, H);
            List<U> all = Enum.GetValues(typeof(U)).Cast<U>().Where(u => u != U.SPARE_KEY).ToList();
            Title(a, T("Am\u00e9liorations de l'aspipack", "Vacpack upgrades") + "  (" + all.Count(Unlocks.Has) + " / " + all.Count + ")", T("Celles marqu\u00e9es 7Zee viennent normalement du club.", "The ones marked 7Zee normally come from the club."), W - 500);
            Ui.Button(a, T("Tout activer", "All on"), W - 456, 18, 216, 48, delegate { foreach (U u in all) Unlocks.SetUpgrade(u, true); });
            Ui.Button(a, T("Tout retirer", "All off"), W - 232, 18, 216, 48, delegate { foreach (U u in all) Unlocks.SetUpgrade(u, false); }, Ui.Blue);
            RectTransform list = Ui.Scroll(a, "upgrades", 16, 90, W - 32, H - 106);
            float cw = (W - 62) / 2;
            for (int i = 0; i < all.Count; i++)
            {
                U u = all[i];
                bool has = Unlocks.Has(u);
                Transform c = Ui.Card(list, i % 2 * cw, i / 2 * 116, cw - 8, 108);
                Sprite icon = null;
                try { icon = G.Lookup.GetUpgradeDefinition(u).Icon; } catch { }
                Image im = Ui.Icon(c, icon, 10, 12, 82);
                if (im != null && !has) im.color = new Color(0.4f, 0.4f, 0.4f, 0.6f);
                int r = Unlocks.RankOf(u);
                Ui.Label(c, G.Name(u) + (r > 0 ? "  <size=70%>(7Zee " + r + ")</size>" : ""), 104, 4, cw - 280, 36, 23, true);
                Ui.Label(c, G.Text("pedia", "m.upgrade.desc.personal." + u.ToString().ToLowerInvariant(), ""), 104, 40, cw - 284, 62, 18, false, TextAlignmentOptions.TopLeft);
                Ui.Switch(c, has, cw - 172, 32, on => Unlocks.SetUpgrade(u, on));
            }
            Ui.Height(list, Mathf.Ceil(all.Count / 2f) * 116);
        }

        // ------------------------------------------------ labo

        public static void Lab(Transform p)
        {
            GadgetsModel m = G.Model.GetGadgetsModel();
            Transform top = Ui.Pane(p, 0, 0, W, 190);
            float cw = (W - 32) / 3;
            LabCard(top, 0, cw, "iconZoneLab", T("Plans", "Blueprints"), G.Gadgets.Count(Unlocks.HasBlueprint) + " / " + G.Gadgets.Count, T("Tous les plans", "All blueprints"), delegate { foreach (Gadget.Id g in G.Gadgets) Unlocks.SetBlueprint(g, true); Say("Tous les plans sont d\u00e9bloqu\u00e9s.", "All blueprints unlocked."); });
            LabCard(top, 1, cw, "iconGadgetDrone", "Gadgets", m.gadgets.Values.Sum().ToString("N0") + T(" en stock", " in stock"), T("999 de chaque", "999 of each"), delegate { foreach (Gadget.Id g in G.Gadgets) Unlocks.StockGadget(g, Cheat.Stock); Say("999 de chaque gadget.", "999 of each gadget."); });
            List<Identifiable.Id> items = Unlocks.RefineryItems.ToList();
            LabCard(top, 2, cw, "iconGadgetRefineryLink", T("Raffinerie", "Refinery"), items.Count(i => G.Ctx.GadgetDirector.GetRefineryCount(i) >= GadgetDirector.REFINERY_MAX) + " / " + items.Count + T(" au maximum", " full"), T("Remplir au max", "Fill to the max"), delegate { Unlocks.FillRefinery(); Say("Raffinerie pleine.", "Refinery full."); });

            Transform b = Ui.Pane(p, 0, 206, W, H - 206);
            Ui.Label(b, T("Clique sur un plan pour le d\u00e9bloquer ou le retirer", "Click a blueprint to unlock or remove it"), 20, 8, W - 40, 38, 24, true);
            Grid(b, "lab", G.Gadgets.Select(g => { bool has = Unlocks.HasBlueprint(g); int n; m.gadgets.TryGetValue(g, out n); return new Cell { name = G.Name(g), icon = G.Icon(g), on = has, dim = !has, badge = n > 0 ? "\u00d7" + n : null, click = delegate { Unlocks.SetBlueprint(g, !has); } }; }).ToList(), 16, 52, W - 32, H - 206 - 66, 8);
        }

        static void LabCard(Transform p, int i, float cw, string icon, string title, string sub, string button, Action a)
        {
            Transform c = Ui.Card(p, 16 + i * cw, 16, cw - 8, 158);
            Ui.Icon(c, Ui.S(icon), 10, 12, 84);
            Ui.Label(c, title, 106, 8, cw - 126, 40, 28, true);
            Ui.Label(c, sub, 106, 50, cw - 126, 34, 21);
            Ui.Button(c, button, 40, 102, cw - 88, 46, a);
        }

        // ------------------------------------------------ collections

        public static void Collections(Transform p)
        {
            Transform a = Ui.Pane(p, 0, 0, W, 330);
            Title(a, "Collections", null, W);
            float cw = (W - 32) / 4;
            List<PediaDirector.Id> pedia = Unlocks.PediaIds.ToList();
            PediaDirector pd = G.Ctx.PediaDirector;
            CollectCard(a, 0, cw, G.Icon(PediaDirector.Id.PINK_SLIME), "Slimepedia", pedia.Count(pd.IsUnlocked) + " / " + pedia.Count, T("Tout d\u00e9couvrir", "Discover all"), delegate { Unlocks.UnlockPedia(); Say("Slimepedia compl\u00e8te.", "Slimepedia complete."); }, null, null);
            Dictionary<string, EchoNoteGordoModel> echo = G.Model.AllEchoNoteGordos();
            CollectCard(a, 1, cw, G.Icon(PediaDirector.Id.ECHO_NOTE_GORDO_SLIME), T("Slimes scintillants", "Twinkle slimes"), echo.Values.Count(e => e.state == EchoNoteGordoModel.State.POPPED) + " / " + echo.Count, T("Tout trouver", "Find all"), delegate { Unlocks.SetEchoGordos(true); }, T("Remettre", "Reset"), delegate { Unlocks.SetEchoGordos(false); });
            List<GordoEat> gordos = Unlocks.Gordos();
            CollectCard(a, 2, cw, G.Icon(PediaDirector.Id.GORDO_SLIME), "Gordos", gordos.Count(Unlocks.IsPopped) + " / " + gordos.Count, T("Tous \u00e9clater", "Pop them all"), delegate { Unlocks.SetGordos(gordos, true); }, T("Remettre", "Reset"), delegate { Unlocks.SetGordos(gordos, false); });
            Dictionary<string, OasisModel> oases = G.Model.AllOases();
            CollectCard(a, 3, cw, Ui.S("iconZoneDesert"), "Oasis", oases.Values.Count(o => o.isLive) + " / " + oases.Count, T("Toutes r\u00e9veiller", "Wake them all"), Unlocks.WakeOases, null, null);

            Transform b = Ui.Pane(p, 0, 346, W, H - 346);
            List<TreasurePod> pods = Unlocks.Pods();
            Title(b, T("Capsules au tr\u00e9sor", "Treasure pods") + "  (" + pods.Count(Unlocks.IsPodOpen) + " / " + pods.Count + ")", T("Leur contenu va directement au labo, \u00e0 la raffinerie ou au D\u00e9corizateur.", "Their contents go straight to the lab, refinery or Decorizer."), W - 500);
            Ui.Button(b, T("Tout ouvrir", "Open all"), W - 456, 16, 216, 48, delegate { Unlocks.OpenPods(pods, true); Say("Toutes les capsules sont ouvertes.", "All pods are open."); });
            Ui.Button(b, T("Tout refermer", "Close all"), W - 232, 16, 216, 48, delegate { Unlocks.OpenPods(pods, false); }, Ui.Blue);
            RectTransform list = Ui.Scroll(b, "pods", 16, 84, W - 32, H - 346 - 100);
            float w2 = (W - 62) / 2;
            int i = 0;
            foreach (IGrouping<ZoneDirector.Zone, TreasurePod> zone in pods.GroupBy(x => x.GetZoneId()).OrderBy(z => (int)z.Key))
            {
                List<TreasurePod> mine = zone.ToList();
                int open = mine.Count(Unlocks.IsPodOpen);
                Transform c = Ui.Card(list, i % 2 * w2, i / 2 * 76, w2 - 8, 68);
                Ui.Icon(c, Ui.S(ZoneIcon(zone.Key)), 8, 6, 56);
                Ui.Label(c, ZoneName(zone.Key), 74, 0, w2 - 340, 66, 23, true);
                Ui.Label(c, open + " / " + mine.Count, w2 - 270, 0, 90, 66, 23, false, TextAlignmentOptions.Midline);
                Ui.Switch(c, open == mine.Count, w2 - 172, 13, on => Unlocks.OpenPods(mine, on), T("Ouvertes", "Open"), T("Ferm\u00e9es", "Closed"));
                i++;
            }
            Ui.Height(list, Mathf.Ceil(i / 2f) * 76);
        }

        static void CollectCard(Transform p, int i, float cw, Sprite icon, string title, string count, string button, Action a, string button2, Action b)
        {
            Transform c = Ui.Card(p, 16 + i * cw, 58, cw - 8, 256);
            Ui.Icon(c, icon, cw / 2 - 48, 8, 88);
            Ui.Label(c, title, 10, 98, cw - 28, 34, 24, true, TextAlignmentOptions.Midline);
            Ui.Label(c, count, 10, 130, cw - 28, 28, 21, false, TextAlignmentOptions.Midline);
            Ui.Button(c, button, 24, 162, cw - 56, 42, a);
            if (b != null) Ui.Button(c, button2, 24, 208, cw - 56, 38, b, Ui.Blue);
        }

        static string ZoneIcon(ZoneDirector.Zone z)
        {
            switch (z)
            {
                case ZoneDirector.Zone.RANCH: return "iconZoneRanch";
                case ZoneDirector.Zone.REEF: return "iconZoneReef";
                case ZoneDirector.Zone.QUARRY: return "iconZoneQuarry";
                case ZoneDirector.Zone.MOSS: return "iconZoneMoss";
                case ZoneDirector.Zone.DESERT: return "iconZoneDesert";
                case ZoneDirector.Zone.SEA: return "iconZoneSea";
                case ZoneDirector.Zone.RUINS: case ZoneDirector.Zone.RUINS_TRANSITION: return "iconZoneRuins";
                case ZoneDirector.Zone.WILDS: return "iconZoneWilds";
                case ZoneDirector.Zone.OGDEN_RANCH: return "iconZoneOgdensRetreat";
                case ZoneDirector.Zone.VALLEY: return "iconZoneNimbleValley";
                case ZoneDirector.Zone.MOCHI_RANCH: return "iconZoneMochiEstate";
                case ZoneDirector.Zone.SLIMULATIONS: return "iconZoneSlimeulation";
                case ZoneDirector.Zone.VIKTOR_LAB: return "iconZoneViktorLab";
                default: return null;
            }
        }

        static string ZoneName(ZoneDirector.Zone z)
        {
            switch (z)
            {
                case ZoneDirector.Zone.RANCH: return T("Le Ranch", "The Ranch");
                case ZoneDirector.Zone.RUINS_TRANSITION: return T("Entr\u00e9e des Ruines", "Ruins entrance");
                case ZoneDirector.Zone.OGDEN_RANCH: return G.Text("pedia", "t.ogden_retreat", "Ogden");
                case ZoneDirector.Zone.MOCHI_RANCH: return G.Text("pedia", "t.mochi_manor", "Mochi");
                case ZoneDirector.Zone.SLIMULATIONS: return G.Text("pedia", "t.slimulations_world", "Slimulation");
                default: return G.Text("pedia", "t." + z.ToString().ToLowerInvariant(), z.ToString());
            }
        }

        // ------------------------------------------------ succes

        public static void Succes(Transform p)
        {
            AchievementsDirector.Achievement[] all = Achievements.All;
            HashSet<AchievementsDirector.Achievement> done = Achievements.Done(), picked = Achievements.Picked;
            List<AchievementsDirector.Achievement> add = all.Where(x => picked.Contains(x) && !done.Contains(x)).ToList(), remove = all.Where(x => picked.Contains(x) && done.Contains(x)).ToList(), batch = Achievements.LastBatch();
            Transform a = Ui.Pane(p, 0, 0, W, H);
            Title(a, T("Succ\u00e8s Steam", "Steam achievements") + " : " + done.Count + " / " + all.Length, T("Clique sur ceux que tu veux d\u00e9bloquer ou retirer.", "Click the ones you want to unlock or remove."), 640);
            Ui.Button(a, T("Retirer", "Remove") + " (" + remove.Count + ")", W - 520, 16, 248, 46, delegate { AskRemove(remove); }, remove.Count > 0 ? Ui.Pink : Ui.Grey);
            Ui.Button(a, T("D\u00e9bloquer", "Unlock") + " (" + add.Count + ")", W - 264, 16, 248, 46, delegate
            {
                if (add.Count == 0) { Say("Coche d'abord au moins un succ\u00e8s.", "Select at least one achievement first."); return; }
                Menu.Work(delegate
                {
                    Menu.Confirm(add.Count == 1 ? T("D\u00e9bloquer ce succ\u00e8s ?", "Unlock this achievement?") : T("D\u00e9bloquer ces " + add.Count + " succ\u00e8s ?", "Unlock these " + add.Count + " achievements?"),
                        T("Ils partent tout de suite sur ton compte Steam.", "They go to your Steam account right away."),
                        T("D\u00e9bloquer", "Unlock"), delegate { Cheat.I.Job(Achievements.Unlock(add)); });
                });
            }, add.Count > 0 ? Ui.Pink : Ui.Grey);
            Ui.Button(a, T("Cocher ce qui manque", "Select missing ones"), 16, 86, 270, 42, delegate { foreach (AchievementsDirector.Achievement x in all) if (!done.Contains(x)) picked.Add(x); }, Ui.Blue);
            Ui.Button(a, T("Tout d\u00e9cocher", "Clear"), 294, 86, 200, 42, delegate { picked.Clear(); }, Ui.Blue);
            if (batch.Count > 0) Ui.Button(a, T("Annuler le dernier d\u00e9blocage group\u00e9", "Undo the last group unlock") + " (" + batch.Count + ")", W - 520, 86, 504, 42, delegate { AskRemove(batch); }, Ui.Blue);

            const int cols = 3;
            const float ch = 122;
            RectTransform c = Ui.Scroll(a, "succes", 16, 140, W - 32, H - 156);
            float cw = (W - 62) / cols;
            for (int i = 0; i < all.Length; i++)
            {
                AchievementsDirector.Achievement x = all[i];
                bool has = done.Contains(x), on = picked.Contains(x);
                Image b = Ui.Box(c, "window_layer02", on ? Ui.Pale : has ? Ui.Mint : Ui.Inner, i % cols * cw, i / cols * ch, cw - 8, ch - 8);
                Ui.Icon(b.transform, Achievements.Icon(x), 10, 24, 66);
                Ui.Label(b.transform, Achievements.Name(x), 86, 4, cw - 104, 32, 21, true);
                Ui.Label(b.transform, Achievements.Goal(x), 86, 35, cw - 104, 50, 16, false, TextAlignmentOptions.TopLeft);
                Ui.Label(b.transform, on ? (has ? T("\u00c0 retirer", "To remove") : T("\u00c0 d\u00e9bloquer", "To unlock")) : has ? T("D\u00e9bloqu\u00e9", "Unlocked") : T("Pas d\u00e9bloqu\u00e9", "Locked"), 86, 87, cw - 104, 22, 16, has || on);
                Ui.Click(b, delegate { if (!picked.Remove(x)) picked.Add(x); });
            }
            Ui.Height(c, Mathf.Ceil((float)all.Length / cols) * ch);
        }

        static void AskRemove(List<AchievementsDirector.Achievement> list)
        {
            if (list.Count == 0) { Say("Coche d'abord un succ\u00e8s d\u00e9j\u00e0 d\u00e9bloqu\u00e9.", "Select an unlocked achievement first."); return; }
            Menu.Work(delegate
            {
                Menu.Confirm(list.Count == 1 ? T("Retirer ce succ\u00e8s ?", "Remove this achievement?") : T("Retirer ces " + list.Count + " succ\u00e8s ?", "Remove these " + list.Count + " achievements?"),
                    T("Ils disparaissent de ton compte Steam, et leur date d'obtention est perdue. Les succ\u00e8s seront coup\u00e9s dans cette partie pour ne pas revenir tout seuls.", "They disappear from your Steam account and their unlock dates are lost. Achievements will be turned off in this save so they do not come back on their own."),
                    T("Retirer", "Remove"), delegate { Cheat.I.Job(Achievements.Remove(list)); });
            });
        }
    }
}