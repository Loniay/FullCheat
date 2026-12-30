// Full Cheat - menu de triche pour Slime Rancher 1.4.4 (charge par UnityCoreMod, dossier Mods).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;
using UnityCoreMod;

namespace FullCheat
{
    public class FullCheatMod : IUnityMod
    {
        public const string Version = "3.5.0";

        public void Load()
        {
            GameObject go = new GameObject("FullCheat");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Cheat>();
            Patches.Apply();
            Cheat.Log("version " + Version + " chargee");
        }

        public void Unload() { }
    }

    // Contenu voulu pour un emplacement d'enclos.
    public class PlotCfg
    {
        public LandPlot.Id type = LandPlot.Id.EMPTY;
        public Identifiable.Id content, food;
        public int count;
        public bool on = true;
        public PlotCfg Copy() { return (PlotCfg)MemberwiseClone(); }
    }

    // Reglages d'une partie, dans <jeu>/FullCheat/<partie>.txt. Rien n'est actif tant que le joueur n'a pas active la partie.
    public class Settings
    {
        public string id;
        public bool enabled, money, keys, health, energy, freezeTime, noWild, steam, rareStay = true, dronePower = true, ranchBuilt;
        public int slimes = 20, dronesPerZone = 4;
        public float droneSpeed = 2f;
        public readonly Dictionary<string, PlotCfg> plots = new Dictionary<string, PlotCfg>();
        public readonly HashSet<string> dronesOff = new HashSet<string>();

        public static string Folder = "FullCheat";
        public static string Dir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../" + Folder)); } }
        string FilePath { get { return Path.Combine(Dir, id + ".txt"); } }

        // Parties que le mod refuse de toucher : un debut de nom par ligne dans parties-protegees.txt.
        public static bool IsProtected(string game)
        {
            string f = Path.Combine(Dir, "parties-protegees.txt");
            return File.Exists(f) && File.ReadAllLines(f).Any(l => l.Trim().Length > 0 && game.StartsWith(l.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static Settings Load(string game)
        {
            Settings s = new Settings { id = game };
            if (File.Exists(s.FilePath))
            {
                foreach (string line in File.ReadAllLines(s.FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq < 1) continue;
                    try { s.Read(line.Substring(0, eq), line.Substring(eq + 1)); } catch (Exception e) { Cheat.Log("reglage illisible : " + line + " : " + e.Message); }
                }
                return s;
            }
            // Fichier de la version 2 : parties deja activees.
            string old = Path.Combine(Dir, "parties.txt");
            if (!File.Exists(old)) return s;
            foreach (string line in File.ReadAllLines(old))
            {
                string[] p = line.Split('|');
                if (p[0] != game) continue;
                s.enabled = s.money = s.noWild = true;
                s.keys = s.health = s.energy = p.Contains("unlocked");
                s.ranchBuilt = p.Contains("built");
                s.Save();
            }
            return s;
        }

        void Read(string k, string v)
        {
            switch (k)
            {
                case "enabled": enabled = v == "1"; break;
                case "money": money = v == "1"; break;
                case "keys": keys = v == "1"; break;
                case "health": health = v == "1"; break;
                case "energy": energy = v == "1"; break;
                case "freezeTime": freezeTime = v == "1"; break;
                case "noWild": noWild = v == "1"; break;
                case "steam": steam = v == "1"; break;
                case "rareStay": rareStay = v == "1"; break;
                case "dronePower": dronePower = v == "1"; break;
                case "ranchBuilt": ranchBuilt = v == "1"; break;
                case "slimes": slimes = Mathf.Clamp(int.Parse(v), 1, 50); break;
                case "dronesPerZone": dronesPerZone = Mathf.Clamp(int.Parse(v), 1, 8); break;
                case "droneSpeed": droneSpeed = Mathf.Clamp(float.Parse(v, CultureInfo.InvariantCulture), 1f, 5f); break;
                case "droneOff": dronesOff.Add(v); break;
                case "plot":
                    string[] p = v.Split('|');
                    plots[p[0]] = new PlotCfg { type = (LandPlot.Id)Enum.Parse(typeof(LandPlot.Id), p[1]), content = (Identifiable.Id)Enum.Parse(typeof(Identifiable.Id), p[2]), food = (Identifiable.Id)Enum.Parse(typeof(Identifiable.Id), p[3]), count = int.Parse(p[4]), on = p[5] == "1" };
                    break;
            }
        }

        static string B(string k, bool v) { return k + "=" + (v ? "1" : "0"); }

        public void Save()
        {
            List<string> l = new List<string> { B("enabled", enabled), B("money", money), B("keys", keys), B("health", health), B("energy", energy), B("freezeTime", freezeTime), B("noWild", noWild), B("steam", steam), B("rareStay", rareStay), B("dronePower", dronePower), B("ranchBuilt", ranchBuilt),
                "slimes=" + slimes, "dronesPerZone=" + dronesPerZone, "droneSpeed=" + droneSpeed.ToString(CultureInfo.InvariantCulture) };
            l.AddRange(dronesOff.Select(d => "droneOff=" + d));
            l.AddRange(plots.Select(p => "plot=" + p.Key + "|" + p.Value.type + "|" + p.Value.content + "|" + p.Value.food + "|" + p.Value.count + "|" + (p.Value.on ? "1" : "0")));
            try { Directory.CreateDirectory(Dir); File.WriteAllLines(FilePath, l.ToArray()); } catch (Exception e) { Cheat.Log("reglages non enregistres : " + e.Message); }
        }
    }

    // Raccourcis vers les objets du jeu.
    public static class G
    {
        public static SceneContext Ctx { get { return SRSingleton<SceneContext>.Instance; } }
        public static GameContext Game { get { return SRSingleton<GameContext>.Instance; } }
        public static GameModel Model { get { return Ctx.GameModel; } }
        public static PlayerModel Player { get { return Ctx.GameModel.GetPlayerModel(); } }
        public static LookupDirector Lookup { get { return Game.LookupDirector; } }
        public static ProgressDirector Progress { get { return Ctx.ProgressDirector; } }

        // Nom interne de la partie chargee (debut du nom de ses fichiers .sav), ou null hors partie.
        public static string GameId()
        {
            if (Levels.isMainMenu() || Ctx == null || Game == null) return null;
            AutoSaveDirector saves = Game.AutoSaveDirector;
            if (saves == null || saves.SavedGame == null || saves.SavedGame.GameState == null) return null;
            string name = saves.SavedGame.GetName();
            return string.IsNullOrEmpty(name) ? null : name;
        }

        public static bool InGame { get { return GameId() != null && Ctx.Player != null && !Game.AutoSaveDirector.IsLoadingGame(); } }

        public static IEnumerable<T> InScene<T>() where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>().Where(c => c.gameObject.scene.IsValid() && c.gameObject.scene.isLoaded);
        }

        public static Region RegionOf(Transform t)
        {
            for (; t != null; t = t.parent) { Region r = t.GetComponent<Region>(); if (r != null) return r; }
            return null;
        }

        // ------------------------------------------------ textes

        static bool French { get { try { return Game.MessageDirector.GetCurrentLanguageCode().StartsWith("fr", StringComparison.OrdinalIgnoreCase); } catch { return true; } } }
        public static string T(string fr, string en) { return French ? fr : en; }

        public static string Text(string bundle, string key, string fallback)
        {
            try
            {
                MessageBundle b = Game.MessageDirector.GetBundle(bundle);
                if (b != null && b.Exists(key)) return b.Get(key);
            }
            catch { }
            return fallback;
        }

        static string Pretty(string id) { return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id.Replace('_', ' ').ToLowerInvariant()); }

        public static string Name(Identifiable.Id id)
        {
            string n = null;
            try { n = Identifiable.GetName(id, false); } catch { }
            return string.IsNullOrEmpty(n) ? Pretty(id.ToString()) : n;
        }

        public static string Name(Gadget.Id id) { return Text("pedia", "m.gadget.name." + id.ToString().ToLowerInvariant(), Pretty(id.ToString())); }
        public static string Name(PlayerState.Upgrade u) { return Text("pedia", "m.upgrade.name.personal." + u.ToString().ToLowerInvariant(), Pretty(u.ToString())); }

        public static Sprite Icon(Identifiable.Id id) { try { return Lookup.GetIcon(id); } catch { return null; } }
        public static Sprite Icon(Gadget.Id id) { try { return Lookup.GetGadgetDefinition(id).icon; } catch { return null; } }
        public static Sprite Icon(PediaDirector.Id id) { try { return Ctx.PediaDirector.Get(id).icon; } catch { return null; } }

        static List<Gadget.Id> gadgets;
        public static List<Gadget.Id> Gadgets
        {
            get
            {
                if (gadgets == null) gadgets = Enum.GetValues(typeof(Gadget.Id)).Cast<Gadget.Id>().Where(g => g != Gadget.Id.NONE && Lookup.HasGadgetDefinition(g)).ToList();
                return gadgets;
            }
        }
    }

    public class Cheat : MonoBehaviour
    {
        public const int Money = 999999999, Keys = 99, Stock = 999;

        public static Cheat I;
        static Settings cfg;
        static int cachedFrame = -1;
        static bool cachedActive;

        readonly Queue<IEnumerator> jobs = new Queue<IEnumerator>();
        public bool Busy { get; private set; }
        public string Status = "";
        public float Progress;
        float nextCare;

        public static void Log(string s) { Debug.Log("[FullCheat] " + s); }

        // Reglages de la partie chargee (null hors partie).
        public static Settings Cfg
        {
            get
            {
                string id = G.GameId();
                if (id == null) return null;
                if (cfg == null || cfg.id != id) { cfg = Settings.Load(id); if (Settings.IsProtected(id)) cfg.enabled = false; }
                return cfg;
            }
        }

        // Vrai uniquement dans une partie que le joueur a activee.
        public static bool Active
        {
            get
            {
                if (cachedFrame != Time.frameCount)
                {
                    cachedFrame = Time.frameCount;
                    Settings s = Cfg;
                    cachedActive = s != null && s.enabled;
                }
                return cachedActive;
            }
        }

        public static void Enable()
        {
            if (Cfg == null || Settings.IsProtected(Cfg.id)) return;
            Cfg.enabled = true;
            cachedFrame = -1;
            Cfg.Save();
        }

        void Awake() { I = this; }

        // Travail qui prend plusieurs images (construction...). Le jeu tourne pendant ce temps, meme menu ouvert.
        public void Job(IEnumerator job)
        {
            jobs.Enqueue(job);
            if (!Busy) StartCoroutine(RunJobs());
        }

        IEnumerator RunJobs()
        {
            Busy = true;
            Progress = 0;
            Menu.Refresh();
            while (jobs.Count > 0) yield return StartCoroutine(jobs.Dequeue());
            Busy = false;
            if (Menu.IsOpen) Time.timeScale = 0f;
            Menu.Refresh();
        }

        public void Say(string s) { Status = s; Log(s); Menu.StatusChanged(); }

        public static bool Step(string name, Action a)
        {
            try { a(); return true; }
            catch (Exception e) { Log("ERREUR " + name + " : " + e); return false; }
        }

        void Update()
        {
            if (!G.InGame)
            {
                if (Busy) { StopAllCoroutines(); jobs.Clear(); Busy = false; }
                if (Menu.IsOpen) Menu.Close();
                Ranch.Forget();
                return;
            }
            Menu.Tick();
            if (Busy && Menu.IsOpen) Time.timeScale = 1f;
            if (!Active) return;
            if (Input.GetKeyDown(KeyCode.F8) && !Busy && !Menu.IsOpen) Unlocks.GoHome();
            if (Time.unscaledTime >= nextCare)
            {
                nextCare = Time.unscaledTime + 4f;
                Patches.FixSrmp();
                Step("drones", Drones.Care);
                Step("gingembre", Ranch.CareForGinger);
                if (!Busy) Ranch.RepairOldRanch();
            }

            Settings s = Cfg;
            PlayerModel p = G.Player;
            if (p == null) return;
            if (s.money && p.currency < Money) p.currency = Money;
            if (s.keys && p.keys < Keys) p.keys = Keys;
            if (s.energy) p.currEnergy = p.maxEnergy;
            if (s.health) { p.currHealth = p.maxHealth; p.currRads = 0; }
            if (s.freezeTime) G.Model.GetWorldModel().pauseWorldTime = true;
        }
    }
}
