using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace FullCheat
{
    // Un emplacement d'enclos du monde, et ce qu'on veut y mettre pendant une construction.
    public class Spot
    {
        public LandPlotLocation loc;
        public Region region;
        public string id;
        public float dist;
        public PlotCfg plan;
        public Vector3 Pos { get { return loc.transform.position; } }
        public override string ToString() { return region.name + "/" + id + (plan == null ? "" : " " + plan.type + " " + plan.content); }
    }

    public static class Ranch
    {
        static List<Spot> spots;
        static readonly Dictionary<int, bool> plotCells = new Dictionary<int, bool>();
        static bool repairTried;

        public static void Forget() { spots = null; repairTried = false; plotCells.Clear(); }

        // Tous les emplacements, des plus proches de la maison aux plus lointains.
        public static List<Spot> Spots
        {
            get
            {
                if (spots != null && spots.All(s => s.loc != null)) return spots;
                Vector3 home = G.Ctx.GetWakeUpDestination().transform.position;
                spots = new List<Spot>();
                foreach (LandPlotLocation loc in G.InScene<LandPlotLocation>())
                {
                    Region r = G.RegionOf(loc.transform);
                    if (r == null || r.root == null) { Cheat.Log("emplacement sans region : " + loc.name); continue; }
                    spots.Add(new Spot { loc = loc, region = r, id = loc.id, dist = Vector3.Distance(home, loc.transform.position) + (r.setId == RegionRegistry.RegionSetId.HOME ? 0 : 100000f) });
                }
                spots = spots.OrderBy(s => s.dist).ToList();
                return spots;
            }
        }

        public static string ZoneName(Region r)
        {
            string n = r.name.ToLowerInvariant();
            string[][] names = { new[] { "overgrowth", "t.overgrowth" }, new[] { "grotto", "t.grotto" }, new[] { "lab", "t.lab" }, new[] { "docks", "t.docks" }, new[] { "ogden", "t.ogden_retreat" }, new[] { "mochi", "t.mochi_manor" } };
            if (n.Contains("viktor")) return G.Text("pedia", "t.viktor_lab", "Viktor");
            foreach (string[] x in names) if (n.Contains(x[0])) return G.Text("pedia", x[1], x[0]);
            return n.Contains("home") ? G.T("Le Ranch", "The Ranch") : r.name;
        }

        // Zone du ranch, ou zone qui contient des emplacements d'enclos.
        public static bool IsPlotCell(CellDirector c)
        {
            if (c == null) return false;
            bool r;
            int key = c.GetInstanceID();
            if (!plotCells.TryGetValue(key, out r))
            {
                r = c.isRanch || c.isHomeRanch || c.name.StartsWith("cellRanch_") || c.GetComponentsInChildren<LandPlotLocation>(true).Length > 0;
                plotCells[key] = r;
            }
            return r;
        }

        // ------------------------------------------------ lecture de l'etat

        const float Half = 6.8f;   // demi-cote d'un emplacement

        static bool Inside(Spot s, Vector3 p)
        {
            Vector3 d = Quaternion.Inverse(s.loc.transform.rotation) * (p - s.Pos);
            return Mathf.Abs(d.x) < Half && Mathf.Abs(d.z) < Half && d.y > -4f && d.y < 14f;
        }

        static bool IsCreature(Identifiable.Id i)
        {
            return Identifiable.SLIME_CLASS.Contains(i) || Identifiable.LARGO_CLASS.Contains(i) || Identifiable.TARR_CLASS.Contains(i) || Identifiable.IsAnimal(i) || Identifiable.CHICK_CLASS.Contains(i);
        }

        // Etat reel de chaque emplacement : { emplacement -> contenu }.
        public static Dictionary<Spot, PlotCfg> ReadAll()
        {
            List<ActorModel> creatures = G.Model.AllActors().Values.Where(a => IsCreature(a.ident) && !Identifiable.CHICK_CLASS.Contains(a.ident)).ToList();
            Dictionary<Spot, PlotCfg> r = new Dictionary<Spot, PlotCfg>();
            foreach (Spot s in Spots) r[s] = Read(s, creatures);
            return r;
        }

        static PlotCfg Read(Spot s, List<ActorModel> creatures)
        {
            PlotCfg saved;
            Cheat.Cfg.plots.TryGetValue(s.id, out saved);
            LandPlotModel m = G.Model.GetLandPlotModel(s.id);
            LandPlot.Id type = m == null ? LandPlot.Id.EMPTY : m.typeId;
            if (saved != null && !saved.on && type == LandPlot.Id.EMPTY) return saved;

            PlotCfg c = new PlotCfg { type = type };
            if (type == LandPlot.Id.GARDEN)
            {
                if (saved != null && saved.type == type && saved.content == Identifiable.Id.GINGER_VEGGIE) c.content = saved.content;
                else if (m.attachedId != SpawnResource.Id.NONE) c.content = m.attachedResourceId;
            }
            else if (type != LandPlot.Id.EMPTY && type != LandPlot.Id.SILO)
            {
                List<Identifiable.Id> inside = creatures.Where(a => Inside(s, a.GetPos())).Select(a => a.ident).ToList();
                if (type == LandPlot.Id.COOP) inside = inside.Where(Identifiable.IsAnimal).ToList();
                IGrouping<Identifiable.Id, Identifiable.Id> main = inside.GroupBy(i => i).OrderByDescending(g => g.Count()).FirstOrDefault();
                if (main != null) { c.content = main.Key; c.count = inside.Count; }
                else if (saved != null && saved.type == type) c.content = saved.content;
            }
            if (saved != null && saved.type == type && saved.content == c.content) c.food = saved.food;
            if (c.food == Identifiable.Id.NONE) c.food = FavoriteFood(c.content);
            return c;
        }

        // Nourriture preferee d'un slime, ou a defaut une nourriture qu'il mange.
        public static Identifiable.Id FavoriteFood(Identifiable.Id slime)
        {
            if (slime == Identifiable.Id.GOLD_SLIME) return Identifiable.Id.GINGER_VEGGIE;
            if (slime == Identifiable.Id.LUCKY_SLIME) return Identifiable.Id.HEN;
            if (slime == Identifiable.Id.PINK_SLIME) return Identifiable.Id.CARROT_VEGGIE;
            if (slime == Identifiable.Id.SABER_SLIME) return Identifiable.Id.ELDER_HEN;
            if (!Identifiable.IsSlime(slime)) return Identifiable.Id.NONE;
            SlimeDefinition d = null;
            try { d = G.Game.SlimeDefinitions.GetSlimeByIdentifiableId(slime); } catch { }
            if (d == null || d.Diet == null) return Identifiable.Id.NONE;
            Identifiable.Id fav = d.Diet.Favorites == null ? Identifiable.Id.NONE : d.Diet.Favorites.FirstOrDefault(Identifiable.IsFood);
            if (fav != Identifiable.Id.NONE || d.Diet.EatMap == null) return fav;
            return d.Diet.EatMap.Select(e => e.eats).FirstOrDefault(Identifiable.IsFood);
        }

        public static LandPlot.Id PlotFor(Identifiable.Id c)
        {
            if (c == Identifiable.Id.NONE) return LandPlot.Id.SILO;
            if (c == Identifiable.Id.PUDDLE_SLIME) return LandPlot.Id.POND;
            if (c == Identifiable.Id.FIRE_SLIME) return LandPlot.Id.INCINERATOR;
            if (Identifiable.IsSlime(c)) return LandPlot.Id.CORRAL;
            return Identifiable.IsAnimal(c) ? LandPlot.Id.COOP : LandPlot.Id.GARDEN;
        }

        // ------------------------------------------------ actions du menu

        static bool SiloHasItems(Spot s)
        {
            LandPlotModel m = G.Model.GetLandPlotModel(s.id);
            return m != null && m.typeId == LandPlot.Id.SILO && m.siloAmmo.Values.Any(a => a.slots != null && a.slots.Any(x => x != null && x.count > 0));
        }

        // Desactiver : l'enclos est vide et retire, son contenu est memorise. Reactiver : il est reconstruit a l'identique.
        public static void Switch(List<Spot> list, Dictionary<Spot, PlotCfg> now, bool on)
        {
            List<Spot> todo = new List<Spot>();
            int silos = 0;
            foreach (Spot s in list)
            {
                PlotCfg c = now[s];
                if (c.on == on || c.type == LandPlot.Id.EMPTY) continue;
                if (!on && SiloHasItems(s)) { silos++; continue; }
                c = c.Copy();
                c.on = on;
                s.plan = c;
                todo.Add(s);
            }
            if (silos > 0) Cheat.I.Say(G.T("Un silo contient encore des objets : vide-le d'abord.", "A silo still holds items: empty it first."));
            if (todo.Count > 0) Cheat.I.Job(Build(todo));
        }

        public static void Change(Spot s, Identifiable.Id content, int count)
        {
            if (SiloHasItems(s)) { Cheat.I.Say(G.T("Ce silo contient encore des objets : vide-le d'abord.", "This silo still holds items: empty it first.")); return; }
            s.plan = new PlotCfg { type = PlotFor(content), content = content, food = FavoriteFood(content), count = count };
            Cheat.I.Job(Build(new List<Spot> { s }));
        }

        // Applique le plan de chaque emplacement : nettoyage, pose, ameliorations, remplissage.
        public static IEnumerator Build(List<Spot> list)
        {
            string game = G.GameId();
            Cheat cheat = Cheat.I;
            int n = 0, ok = 0;
            foreach (Spot spot in list)
            {
                Spot s = spot;
                PlotCfg c = s.plan;
                n++;
                cheat.Progress = (float)(n - 1) / list.Count;
                cheat.Say((c.on ? G.T("Construction ", "Building ") : G.T("Rangement ", "Removing ")) + n + " / " + list.Count);
                Region region = s.region;
                region.AddNonProxiedReference();
                region.AddNonHibernateReference();
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;
                Cheat.Step("nettoyage " + s, delegate { Clear(s); });
                yield return null;

                LandPlot plot = null;
                bool good = Cheat.Step("pose " + s, delegate { plot = Place(s, c.on ? c.type : LandPlot.Id.EMPTY); });
                yield return null;
                yield return null;
                if (plot != null && c.on)
                {
                    Cheat.Step("ameliorations " + s, delegate { Upgrade(plot, c.type); });
                    yield return null;
                    good = Cheat.Step("remplissage " + s, delegate { Fill(plot, s, c); });
                }
                if (good) { ok++; Cheat.Cfg.plots[s.id] = c; }
                yield return new WaitForSeconds(list.Count > 1 ? 0.5f : 0.2f);
                region.RemoveNonHibernateReference();
                region.RemoveNonProxiedReference();
                if (G.GameId() != game) yield break;
            }
            Cheat.Cfg.Save();
            Cheat.Log("RESULTAT " + ok + "/" + list.Count + " emplacements");
            cheat.Progress = 1f;
            cheat.Say(ok == list.Count ? G.T("Enclos pr\u00eats.", "Plots ready.") : G.T("Enclos pr\u00eats : ", "Plots ready: ") + ok + " / " + list.Count);
        }

        static void Clear(Spot s)
        {
            int n = 0;
            // Le jeu signale "des slimes ont disparu" quand un enclos se vide d'un coup, et son message plante : on coupe ce compteur, l'enclos est remplace juste apres.
            foreach (TrackContainedIdentifiables t in s.loc.GetComponentsInChildren<TrackContainedIdentifiables>(true)) t.enabled = false;
            foreach (Identifiable i in G.InScene<Identifiable>().ToList())
            {
                if (!IsCreature(i.id) && !Identifiable.FOOD_CLASS.Contains(i.id) && !Identifiable.PLORT_CLASS.Contains(i.id)) continue;
                if (i.id == Identifiable.Id.KOOKADOBA_FRUIT || !Inside(s, i.transform.position)) continue;
                Destroyer.DestroyActor(i.gameObject, "FullCheat.Clear", true);
                n++;
            }
            if (n > 0) Cheat.Log(s + " : " + n + " retires");
        }

        // Retire slimes, poules et nourriture partout dans une zone du ranch.
        static void ClearRegion(Region cell)
        {
            foreach (Identifiable i in G.InScene<Identifiable>().ToList())
            {
                if (i.id == Identifiable.Id.KOOKADOBA_FRUIT || (!IsCreature(i.id) && !Identifiable.FOOD_CLASS.Contains(i.id))) continue;
                RegionMember m = i.GetComponent<RegionMember>();
                if (m == null || m.regions == null || !m.regions.Contains(cell)) continue;
                Destroyer.DestroyActor(i.gameObject, "FullCheat.ClearRegion", true);
            }
        }

        static LandPlot Place(Spot s, LandPlot.Id type)
        {
            LandPlot old = s.loc.GetComponentInChildren<LandPlot>(true);
            if (old == null) throw new Exception("aucun terrain ici");
            return s.loc.Replace(old, G.Lookup.GetPlotPrefab(type)).GetComponent<LandPlot>();
        }

        static void Upgrade(LandPlot plot, LandPlot.Id type)
        {
            LandPlot.Upgrade[] ups;
            switch (type)
            {
                case LandPlot.Id.CORRAL: ups = new[] { LandPlot.Upgrade.WALLS, LandPlot.Upgrade.AIR_NET, LandPlot.Upgrade.MUSIC_BOX, LandPlot.Upgrade.SOLAR_SHIELD, LandPlot.Upgrade.PLORT_COLLECTOR, LandPlot.Upgrade.FEEDER }; break;
                case LandPlot.Id.COOP: ups = new[] { LandPlot.Upgrade.WALLS, LandPlot.Upgrade.FEEDER, LandPlot.Upgrade.VITAMIZER, LandPlot.Upgrade.DELUXE_COOP }; break;
                case LandPlot.Id.GARDEN: ups = new[] { LandPlot.Upgrade.SOIL, LandPlot.Upgrade.SPRINKLER, LandPlot.Upgrade.SCARESLIME, LandPlot.Upgrade.MIRACLE_MIX, LandPlot.Upgrade.DELUXE_GARDEN }; break;
                case LandPlot.Id.SILO: ups = new[] { LandPlot.Upgrade.STORAGE2, LandPlot.Upgrade.STORAGE3, LandPlot.Upgrade.STORAGE4 }; break;
                case LandPlot.Id.INCINERATOR: ups = new[] { LandPlot.Upgrade.ASH_TROUGH }; break;
                default: ups = new LandPlot.Upgrade[0]; break;
            }
            foreach (LandPlot.Upgrade up in ups)
            {
                try { plot.AddUpgrade(up); } catch (Exception e) { Cheat.Log("amelioration " + up + " : " + e.Message); }
            }
        }

        static void Fill(LandPlot plot, Spot s, PlotCfg c)
        {
            if (c.content == Identifiable.Id.NONE) return;
            int count = c.count > 0 ? c.count : Cheat.Cfg.slimes;
            switch (c.type)
            {
                case LandPlot.Id.GARDEN:
                    if (c.content == Identifiable.Id.GINGER_VEGGIE) PlantGinger(plot);
                    else plot.GetComponentInChildren<GardenCatcher>(true).Plant(c.content, false);
                    break;
                case LandPlot.Id.COOP:
                    bool rooster = c.content == Identifiable.Id.ROOSTER || c.content == Identifiable.Id.ELDER_ROOSTER;
                    Spawn(plot, s, c.content, rooster ? 4 : 6, 1.6f);
                    if (!rooster) Spawn(plot, s, Identifiable.Id.ROOSTER, 1, 0.5f);
                    FillFeeder(plot, Identifiable.Id.CARROT_VEGGIE);
                    break;
                case LandPlot.Id.CORRAL:
                    Spawn(plot, s, c.content, count, 3.2f);
                    if (c.food != Identifiable.Id.NONE) FillFeeder(plot, c.food);
                    break;
                case LandPlot.Id.POND:
                    Spawn(plot, s, c.content, count, 2.2f);
                    break;
                case LandPlot.Id.INCINERATOR:
                    foreach (FillableAshSource ash in plot.GetComponentsInChildren<FillableAshSource>(true)) ash.AddAsh(ash.maxUnits);
                    Spawn(plot, s, c.content, count, 1.8f);
                    break;
            }
        }

        static void FillFeeder(LandPlot plot, Identifiable.Id food)
        {
            foreach (SiloStorage s in plot.GetComponentsInChildren<SiloStorage>(true))
                if (s.type == SiloStorage.StorageType.FOOD) s.MaybeAddIdentifiable(food, 0, s.maxAmmo, false);
        }

        // Reparti en spirale et sur trois hauteurs pour que les slimes ne naissent pas les uns dans les autres.
        static void Spawn(LandPlot plot, Spot s, Identifiable.Id id, int count, float radius)
        {
            GameObject prefab = G.Lookup.GetPrefab(id);
            for (int i = 0; i < count; i++)
            {
                float r = radius * Mathf.Sqrt((i + 0.5f) / count), a = i * 2.39996f;
                Vector3 pos = plot.transform.position + new Vector3(Mathf.Cos(a) * r, 1.4f + (count > 8 ? i % 3 : 0) * 1.1f, Mathf.Sin(a) * r);
                SRBehaviour.InstantiateActor(prefab, s.region.setId, pos, Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), false);
            }
        }

        // ------------------------------------------------ gingembre

        // Le jeu n'a pas de plantation de gingembre pour les jardins : une plantation de carottes argentees en produit a la place.
        static void PlantGinger(LandPlot plot)
        {
            GameObject patch = plot.GetComponentInChildren<GardenCatcher>(true).Plant(Identifiable.Id.PARSNIP_VEGGIE, false);
            MakeGinger(patch);
            LandPlotModel m = ModelOf(plot);
            if (m != null) m.attachedResourceId = Identifiable.Id.GINGER_VEGGIE;
        }

        static LandPlotModel ModelOf(LandPlot plot)
        {
            LandPlotLocation loc = plot.GetComponentInParent<LandPlotLocation>();
            return loc == null ? null : G.Model.GetLandPlotModel(loc.id);
        }

        public static void MakeGinger(GameObject patch)
        {
            SpawnResource r = patch.GetComponent<SpawnResource>();
            GameObject ginger = G.Lookup.GetPrefab(Identifiable.Id.GINGER_VEGGIE);
            if (r == null || ginger == null || r.GetPrimarySpawnId() == Identifiable.Id.GINGER_VEGGIE) return;
            r.ObjectsToSpawn = r.ObjectsToSpawn.Select(o => ginger).ToArray();
            if (r.BonusObjectsToSpawn != null) r.BonusObjectsToSpawn = r.BonusObjectsToSpawn.Select(o => ginger).ToArray();
        }

        public static bool IsGingerPlot(LandPlot plot)
        {
            if (!Cheat.Active || plot == null) return false;
            LandPlotLocation loc = plot.GetComponentInParent<LandPlotLocation>();
            PlotCfg c;
            return loc != null && Cheat.Cfg.plots.TryGetValue(loc.id, out c) && c.on && c.type == LandPlot.Id.GARDEN && c.content == Identifiable.Id.GINGER_VEGGIE;
        }

        // Au rechargement le jeu recree des carottes argentees : on remet le gingembre.
        public static void CareForGinger()
        {
            foreach (KeyValuePair<string, PlotCfg> kv in Cheat.Cfg.plots)
            {
                if (kv.Value.content != Identifiable.Id.GINGER_VEGGIE || !kv.Value.on) continue;
                Spot s = Spots.FirstOrDefault(x => x.id == kv.Key);
                LandPlot plot = s == null ? null : s.loc.GetComponentInChildren<LandPlot>(true);
                if (plot == null || plot.typeId != LandPlot.Id.GARDEN) continue;
                foreach (SpawnResource r in plot.GetComponentsInChildren<SpawnResource>(true)) MakeGinger(r.gameObject);
            }
        }

        // La version 2 construisait le jardin de gingembre vide : on le plante une seule fois.
        public static void RepairOldRanch()
        {
            if (repairTried || !Cheat.Cfg.ranchBuilt || Cheat.Cfg.plots.Count > 0) return;
            repairTried = true;
            Spot s = Spots.FirstOrDefault(x => IsAt(x, 130.8f, -152f));
            LandPlotModel m = s == null ? null : G.Model.GetLandPlotModel(s.id);
            if (m == null || m.typeId != LandPlot.Id.GARDEN || m.attachedId != SpawnResource.Id.NONE) return;
            Change(s, Identifiable.Id.GINGER_VEGGIE, 0);
        }

        // ------------------------------------------------ ranch complet

        // Hors de la maison : [slime, nourriture], toujours cote a cote dans la meme zone, des zones les plus proches aux plus lointaines.
        static readonly Identifiable.Id[][] Pairs =
        {
            new[] { Identifiable.Id.PINK_SLIME, Identifiable.Id.CARROT_VEGGIE },
            new[] { Identifiable.Id.ROCK_SLIME, Identifiable.Id.BEET_VEGGIE },
            new[] { Identifiable.Id.TABBY_SLIME, Identifiable.Id.STONY_HEN },
            new[] { Identifiable.Id.PHOSPHOR_SLIME, Identifiable.Id.CUBERRY_FRUIT },
            new[] { Identifiable.Id.RAD_SLIME, Identifiable.Id.OCAOCA_VEGGIE },
            new[] { Identifiable.Id.BOOM_SLIME, Identifiable.Id.BRIAR_HEN },
            new[] { Identifiable.Id.HONEY_SLIME, Identifiable.Id.MANGO_FRUIT },
            new[] { Identifiable.Id.HUNTER_SLIME, Identifiable.Id.ROOSTER },
            new[] { Identifiable.Id.QUANTUM_SLIME, Identifiable.Id.LEMON_FRUIT },
            new[] { Identifiable.Id.DERVISH_SLIME, Identifiable.Id.PEAR_FRUIT },
            new[] { Identifiable.Id.TANGLE_SLIME, Identifiable.Id.PAINTED_HEN },
            new[] { Identifiable.Id.SABER_SLIME, Identifiable.Id.ELDER_HEN },      // pas de favori, mange de la viande
            new[] { Identifiable.Id.PUDDLE_SLIME, Identifiable.Id.FIRE_SLIME },    // ne mangent ni l'un ni l'autre
            new[] { Identifiable.Id.POGO_FRUIT, Identifiable.Id.ELDER_ROOSTER },   // favoris de personne
            new[] { Identifiable.Id.NONE, Identifiable.Id.NONE }                   // deux silos
        };

        public static IEnumerator BuildAll()
        {
            string game = G.GameId();
            Cheat cheat = Cheat.I;
            Cheat.Cfg.noWild = true;
            Unlocks.SecretStyles();
            foreach (Region region in Spots.Select(s => s.region).Distinct().ToList())
            {
                Region cell = region;
                cheat.Say(G.T("Nettoyage : ", "Cleaning: ") + ZoneName(cell));
                cell.AddNonProxiedReference();
                cell.AddNonHibernateReference();
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;
                Cheat.Step("nettoyage " + cell.name, delegate { ClearRegion(cell); });
                yield return null;
                cell.RemoveNonHibernateReference();
                cell.RemoveNonProxiedReference();
                if (G.GameId() != game) yield break;
            }
            yield return new WaitForSeconds(0.5f);
            List<Spot> plan = null;
            if (!Cheat.Step("plan du ranch", delegate { plan = Plan(); })) { cheat.Say(G.T("Le ranch n'a pas pu \u00eatre construit.", "The ranch could not be built.")); yield break; }
            yield return cheat.StartCoroutine(Build(plan));
            if (G.GameId() != game) yield break;
            Cheat.Cfg.ranchBuilt = true;
            Cheat.Cfg.Save();
            yield return cheat.StartCoroutine(Drones.Install(plan.Select(s => s.region).Distinct().ToList()));
        }

        static bool IsAt(Spot s, float x, float z) { return s.region.name == "cellRanch_Home" && Mathf.Abs(s.Pos.x - x) < 2f && Mathf.Abs(s.Pos.z - z) < 2f; }

        static Spot At(List<Spot> free, float x, float z)
        {
            Spot s = free.FirstOrDefault(f => IsAt(f, x, z));
            if (s == null) throw new Exception("emplacement introuvable : " + x + " / " + z);
            free.Remove(s);
            return s;
        }

        static Spot Nearest(List<Spot> free, Spot near)
        {
            Spot best = free.Where(s => s.region == near.region).OrderBy(s => (s.Pos - near.Pos).sqrMagnitude).First();
            free.Remove(best);
            return best;
        }

        static void Set(List<Spot> plan, Spot s, Identifiable.Id content, Identifiable.Id food)
        {
            s.plan = new PlotCfg { type = PlotFor(content), content = content, food = food, count = Identifiable.IsSlime(content) ? Cheat.Cfg.slimes : 0 };
            plan.Add(s);
        }

        static List<Spot> Plan()
        {
            List<Spot> free = Spots.ToList(), plan = new List<Spot>();
            // Autour de la maison : disposition fixe.
            Spot gold = At(free, 113.8f, -152f), ginger = At(free, 130.8f, -152f), crystal = At(free, 113.8f, -116f);
            Spot onion = Nearest(free, crystal), parsnip = Nearest(free, crystal);
            Spot mosaic = At(free, 130.8f, -99f), lucky = At(free, 64.3f, -98.9f), hens = At(free, 64.3f, -116f);
            Set(plan, gold, Identifiable.Id.GOLD_SLIME, Identifiable.Id.GINGER_VEGGIE);
            Set(plan, ginger, Identifiable.Id.GINGER_VEGGIE, Identifiable.Id.NONE);
            Set(plan, crystal, Identifiable.Id.CRYSTAL_SLIME, Identifiable.Id.ONION_VEGGIE);
            Set(plan, onion, Identifiable.Id.ONION_VEGGIE, Identifiable.Id.NONE);
            Set(plan, mosaic, Identifiable.Id.MOSAIC_SLIME, Identifiable.Id.PARSNIP_VEGGIE);
            Set(plan, parsnip, Identifiable.Id.PARSNIP_VEGGIE, Identifiable.Id.NONE);
            Set(plan, lucky, Identifiable.Id.LUCKY_SLIME, Identifiable.Id.HEN);
            Set(plan, hens, Identifiable.Id.HEN, Identifiable.Id.NONE);

            List<Spot[]> places = new List<Spot[]>();
            foreach (IGrouping<Region, Spot> zone in free.GroupBy(s => s.region).ToList())
            {
                float cost;
                places.AddRange(PairUp(zone.ToList(), out cost).OrderBy(p => Mathf.Min(p[0].dist, p[1].dist)));
            }
            for (int i = 0; i < Pairs.Length; i++)
            {
                if (i >= places.Count) { Cheat.Log("PAS DE PLACE pour " + Pairs[i][0] + " + " + Pairs[i][1]); continue; }
                Identifiable.Id slime = Pairs[i][0], food = Pairs[i][1];
                Set(plan, places[i][0], slime, Identifiable.IsFood(food) && Identifiable.IsSlime(slime) ? food : Identifiable.Id.NONE);
                Set(plan, places[i][1], food, Identifiable.Id.NONE);
            }
            return plan;
        }

        // Regroupe les emplacements d'une zone deux par deux avec le moins de distance possible ; un nombre impair laisse un emplacement vide.
        static List<Spot[]> PairUp(List<Spot> spots, out float cost)
        {
            cost = 0;
            List<Spot[]> best = new List<Spot[]>();
            if (spots.Count < 2) return best;
            cost = float.MaxValue;
            Spot first = spots[0];
            float c;
            for (int i = 1; i < spots.Count; i++)
            {
                Spot other = spots[i];
                List<Spot[]> rest = PairUp(spots.Where(s => s != first && s != other).ToList(), out c);
                c += Vector3.Distance(first.Pos, other.Pos);
                if (c >= cost) continue;
                cost = c;
                best = new List<Spot[]> { new[] { first, other } };
                best.AddRange(rest);
            }
            if (spots.Count % 2 == 1)
            {
                List<Spot[]> without = PairUp(spots.Skip(1).ToList(), out c);
                if (c < cost) { cost = c; best = without; }
            }
            return best;
        }
    }
}
