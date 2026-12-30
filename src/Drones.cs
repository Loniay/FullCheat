using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace FullCheat
{
    public class DroneInfo
    {
        public string site;
        public DroneModel model;
        public Region region;
        public bool on;
    }

    public static class Drones
    {
        static readonly Dictionary<int, float> baseSpeed = new Dictionary<int, float>();

        public static List<DroneInfo> All()
        {
            List<DroneInfo> r = new List<DroneInfo>();
            foreach (KeyValuePair<string, GadgetSiteModel> kv in G.Model.AllGadgetSites())
            {
                DroneModel d = kv.Value.attached as DroneModel;
                if (d == null) continue;
                r.Add(new DroneInfo { site = kv.Key, model = d, region = kv.Value.transform == null ? null : G.RegionOf(kv.Value.transform), on = !Cheat.Cfg.dronesOff.Contains(kv.Key) });
            }
            return r;
        }

        public static List<Region> Zones() { return Ranch.Spots.Select(s => s.region).Distinct().ToList(); }

        // Arrete ou relance des drones. Un drone arrete n'a plus de batterie et reste a sa station.
        public static void Switch(IEnumerable<DroneInfo> list, bool on)
        {
            foreach (DroneInfo d in list)
            {
                if (on) Cheat.Cfg.dronesOff.Remove(d.site); else Cheat.Cfg.dronesOff.Add(d.site);
                d.model.batteryDepleteTime = on ? G.Ctx.TimeDirector.HoursFromNow(28f) : 0;
            }
            Cheat.Cfg.Save();
        }

        // Batterie et vitesse, pour tous les drones de la partie.
        public static void Care()
        {
            Settings s = Cheat.Cfg;
            foreach (KeyValuePair<string, GadgetSiteModel> kv in G.Model.AllGadgetSites())
            {
                DroneModel d = kv.Value.attached as DroneModel;
                if (d == null) continue;
                if (s.dronesOff.Contains(kv.Key)) d.batteryDepleteTime = 0;
                else if (s.dronePower) d.batteryDepleteTime = G.Ctx.TimeDirector.HoursFromNow(28f);
                DroneGadget g = d.transform == null ? null : d.transform.GetComponent<DroneGadget>();
                if (g == null || g.drone == null || g.drone.movement == null) continue;
                int key = g.drone.movement.GetInstanceID();
                if (!baseSpeed.ContainsKey(key)) baseSpeed[key] = g.drone.movement.movementSpeed;
                g.drone.movement.movementSpeed = baseSpeed[key] * s.droneSpeed;
            }
        }

        static void Wake(Region r) { r.AddNonProxiedReference(); r.AddNonHibernateReference(); }
        static void Sleep(Region r) { r.RemoveNonHibernateReference(); r.RemoveNonProxiedReference(); }

        public static IEnumerator Remove(List<Region> regions)
        {
            int n = 0;
            foreach (Region region in regions)
            {
                Region r = region;
                Cheat.I.Say(G.T("Retrait des drones : ", "Removing drones: ") + Ranch.ZoneName(r));
                Wake(r);
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;
                foreach (GadgetSite site in r.GetComponentsInChildren<GadgetSite>(true))
                {
                    GadgetSite s = site;
                    GadgetSiteModel m;
                    if (!G.Model.AllGadgetSites().TryGetValue(s.id, out m) || !(m.attached is DroneModel)) continue;
                    if (Cheat.Step("retrait drone", delegate { s.DestroyAttached(); })) n++;
                    Cheat.Cfg.dronesOff.Remove(s.id);
                }
                yield return null;
                Sleep(r);
            }
            Cheat.Cfg.Save();
            Cheat.I.Say(n + G.T(" drones retir\u00e9s.", " drones removed."));
        }

        // Equipe chaque zone : relais de vente si besoin, puis des drones avances programmes selon les enclos de la zone.
        public static IEnumerator Install(List<Region> regions)
        {
            string game = G.GameId();
            int total = 0, z = 0;
            Dictionary<Spot, PlotCfg> state = Ranch.ReadAll();
            foreach (Region r in regions)
            {
                Region region = r;
                Cheat.I.Progress = (float)z++ / regions.Count;
                Cheat.I.Say(G.T("Installation des drones : ", "Installing drones: ") + Ranch.ZoneName(region));
                List<PlotCfg> plots = state.Where(kv => kv.Key.region == region && kv.Value.on).Select(kv => kv.Value).ToList();
                Wake(region);
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;

                DroneNetwork net = region.GetComponentInChildren<DroneNetwork>(true);
                List<GadgetSite> sites = new List<GadgetSite>();
                Cheat.Step("sites " + region.name, delegate { sites = FreeSites(region); });
                yield return null;
                yield return null;
                int placed = 0;
                if (net != null && sites.Count > 0)
                {
                    if (!net.Markets.Any() && sites.Count > 1)
                    {
                        GadgetSite s = Pop(sites);
                        Cheat.Step("relais de vente " + region.name, delegate { Place(Gadget.Id.MARKET_LINK, s); });
                    }
                    yield return null;
                    yield return null;
                    List<string[]> jobs = Jobs(plots, net.Markets.Any(), net.RefineryCatchers.Any());
                    int next = 0;
                    while (placed < Cheat.Cfg.dronesPerZone && sites.Count > 0 && jobs.Count > 0)
                    {
                        GadgetSite s = Pop(sites);
                        DroneGadget drone = null;
                        Cheat.Step("drone " + region.name, delegate { drone = Place(Gadget.Id.DRONE_ADVANCED, s).GetComponent<DroneGadget>(); });
                        yield return null;
                        yield return null;
                        if (drone == null) break;
                        Cheat.Step("programme " + region.name, delegate { next = Program(drone, jobs, next); });
                        Cheat.Cfg.dronesOff.Remove(s.id);
                        placed++;
                    }
                }
                total += placed;
                Cheat.Log(region.name + " : reseau=" + (net != null) + " drones=" + placed + " sites restants=" + sites.Count);
                yield return new WaitForSeconds(0.3f);
                Sleep(region);
                if (G.GameId() != game) yield break;
            }
            Cheat.Cfg.Save();
            Cheat.I.Progress = 1f;
            Cheat.I.Say(total + G.T(" drones install\u00e9s.", " drones installed."));
        }

        // Sites libres de la zone. Les drones avances et relais de vente deja la sont remplaces, le reste n'est pas touche.
        static List<GadgetSite> FreeSites(Region region)
        {
            List<GadgetSite> r = new List<GadgetSite>();
            foreach (GadgetSite s in region.GetComponentsInChildren<GadgetSite>(true))
            {
                GadgetSiteModel m;
                if (!s.gameObject.activeInHierarchy || !G.Model.AllGadgetSites().TryGetValue(s.id, out m)) continue;
                if (m.HasAttached())
                {
                    if (m.attached.ident != Gadget.Id.DRONE_ADVANCED && m.attached.ident != Gadget.Id.MARKET_LINK) continue;
                    s.DestroyAttached();
                }
                r.Add(s);
            }
            return r;
        }

        static GadgetSite Pop(List<GadgetSite> sites) { GadgetSite s = sites[0]; sites.RemoveAt(0); return s; }

        static GameObject Place(Gadget.Id gadget, GadgetSite site)
        {
            return G.Model.InstantiateGadget(G.Lookup.GetGadgetDefinition(gadget).prefab, G.Model.AllGadgetSites()[site.id]);
        }

        // Travaux utiles dans la zone, du plus important au moins important : { cible, source, destination }.
        static List<string[]> Jobs(List<PlotCfg> plots, bool market, bool refinery)
        {
            List<string[]> jobs = new List<string[]>();
            Func<LandPlot.Id, bool> has = t => plots.Any(p => p.type == t);
            if (has(LandPlot.Id.CORRAL) && market) jobs.Add(new[] { "plorts", "plort_collector", "plort_market" });
            if (plots.Any(p => p.type == LandPlot.Id.GARDEN && Identifiable.IsVeggie(p.content))) jobs.Add(new[] { "veggies", "garden", "auto_feeder" });
            if (plots.Any(p => p.type == LandPlot.Id.GARDEN && Identifiable.IsFruit(p.content))) jobs.Add(new[] { "fruits", "garden", "auto_feeder" });
            if (has(LandPlot.Id.COOP)) jobs.Add(new[] { "meats", "coop", "auto_feeder" });
            if (has(LandPlot.Id.CORRAL) && refinery) jobs.Add(new[] { "plorts", "corral", "refinery" });
            if (has(LandPlot.Id.CORRAL) && market) jobs.Add(new[] { "plorts", "corral", "plort_market" });
            if (has(LandPlot.Id.POND) && market) jobs.Add(new[] { "plorts", "pond", "plort_market" });
            if (has(LandPlot.Id.INCINERATOR) && market) jobs.Add(new[] { "plorts", "incinerator", "plort_market" });
            if (market) jobs.Add(new[] { "plorts", "dynamic", "plort_market" });
            return jobs;
        }

        // Remplit tous les programmes du drone, en reprenant au debut de la liste quand tout est deja attribue.
        static int Program(DroneGadget drone, List<string[]> jobs, int next)
        {
            DroneMetadata.Program[] programs = new DroneMetadata.Program[drone.programCount];
            for (int i = 0; i < programs.Length; i++)
            {
                if (i >= jobs.Count)
                {
                    programs[i] = new DroneMetadata.Program(drone.metadata.GetDefaultTarget(), drone.metadata.GetDefaultBehaviour(), drone.metadata.GetDefaultBehaviour());
                    continue;
                }
                string[] j = jobs[next++ % jobs.Count];
                programs[i] = new DroneMetadata.Program(
                    drone.metadata.targets.First(x => x.id == "m.drone.target.name.category_" + j[0]),
                    drone.metadata.sources.First(x => x.id == "m.drone.source.name." + j[1]),
                    drone.metadata.destinations.First(x => x.id == "m.drone.destination.name." + j[2]));
            }
            drone.SetPrograms(programs);
            return next;
        }

        // Une ligne par programme : "Plortes : Corrals > Marche".
        public static List<string> Describe(DroneModel d)
        {
            List<string> r = new List<string>();
            if (d.programs == null) return r;
            foreach (DroneModel.ProgramData p in d.programs)
            {
                if (string.IsNullOrEmpty(p.target) || p.target.EndsWith("none") || p.target == DroneMetadata.TARGET_NONE_ID) continue;
                r.Add(G.Text("ui", p.target, p.target) + " : " + G.Text("ui", p.source, p.source) + " > " + G.Text("ui", p.destination, p.destination));
            }
            return r;
        }
    }
}
