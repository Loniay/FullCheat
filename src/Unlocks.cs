using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;
using P = ProgressDirector.ProgressType;
using U = PlayerState.Upgrade;

namespace FullCheat
{
    // Un lieu du menu "Zones".
    public class Place
    {
        public string name, icon, dest;
        public string[] doors = new string[0];
        public P[] progress = new P[0];
        public string[] slots = new string[0];     // morceaux du chemin des statues a remplir
        public bool canGo { get { return dest != null; } }
    }

    public static class Unlocks
    {
        static readonly System.Reflection.FieldInfo decoContents = AccessTools.Field(typeof(DecorizerModel), "contents");

        // ------------------------------------------------ joueur

        public static void GoHome()
        {
            WakeUpDestination home = G.Ctx.GetWakeUpDestination();
            if (home != null) Teleport(home.transform.position, home.GetRegionSetId(), new Vector3(0, home.transform.eulerAngles.y, 0));
        }

        static void Teleport(Vector3 pos, RegionRegistry.RegionSetId set, Vector3? rot)
        {
            G.Ctx.Player.GetComponent<TeleportablePlayer>().TeleportTo(pos, set, rot, true, true);
        }

        public static bool Has(U u) { return G.Player.upgrades.Contains(u); }

        public static void SetUpgrade(U u, bool on)
        {
            if (on) { if (!Has(u)) G.Ctx.PlayerState.AddUpgrade(u, false); return; }
            PlayerModel p = G.Player;
            if (!p.upgrades.Remove(u)) return;
            // Les effets s'additionnent : on repart de zero et on reapplique ce qui reste.
            p.maxHealth = p.maxEnergy = 100;
            p.maxAmmo = PlayerModel.DEFAULT_MAX_AMMO[0];
            p.jetpackEfficiency = p.runEfficiency = 1f;
            p.hasJetpack = p.hasAirBurst = false;
            foreach (U x in p.upgrades.OrderBy(x => x == U.AMMO_4 ? 99 : x == U.HEALTH_4 ? 99 : (int)x)) p.ApplyUpgrade(x, false);
            if (u == U.LIQUID_SLOT)
            {
                AmmoModel a = p.ammoDict[PlayerState.AmmoMode.DEFAULT];
                a.usableSlots = Mathf.Min(a.usableSlots, 4);
                if (a.slots != null && a.slots.Length > 4) a.slots[4] = null;
            }
            p.currHealth = Mathf.Min(p.currHealth, p.maxHealth);
            p.currEnergy = Mathf.Min(p.currEnergy, p.maxEnergy);
        }

        // Avance l'horloge jusqu'a la prochaine fois qu'il sera cette heure.
        public static void SetHour(float hour)
        {
            WorldModel w = G.Model.GetWorldModel();
            w.worldTime = G.Ctx.TimeDirector.GetNextHour(hour);
        }

        // ------------------------------------------------ club 7Zee

        public const int MaxRank = 28;

        // Ce que chaque niveau donne vraiment, en plus des decorations du ranch.
        static readonly Dictionary<U, int> rankUpgrades = new Dictionary<U, int> { { U.RUN_EFFICIENCY_2, 19 }, { U.AMMO_4, 20 }, { U.HEALTH_4, 21 }, { U.GOLDEN_SURESHOT, 22 } };
        static readonly Dictionary<Gadget.Id, int> rankGadgets = new Dictionary<Gadget.Id, int> {
            { Gadget.Id.MARKET_LINK, 11 }, { Gadget.Id.GORDO_SNARE_MASTER, 20 }, { Gadget.Id.EXTRACTOR_DRILL_TITAN, 23 }, { Gadget.Id.EXTRACTOR_PUMP_ABYSSAL, 24 },
            { Gadget.Id.EXTRACTOR_APIARY_ROYAL, 25 }, { Gadget.Id.LAMP_GOLD, 26 }, { Gadget.Id.WARP_DEPOT_GOLD, 27 }, { Gadget.Id.TELEPORTER_GOLD, 28 } };

        public static int RankOf(U u) { int r; return rankUpgrades.TryGetValue(u, out r) ? r : 0; }
        public static int RankOf(Gadget.Id g) { int r; return rankGadgets.TryGetValue(g, out r) ? r : 0; }
        public static int Rank { get { return G.Progress.GetProgress(P.CORPORATE_PARTNER); } }

        public static CorporatePartnerUI.RankEntry[] Ranks()
        {
            CorporatePartnerUI ui = Resources.FindObjectsOfTypeAll<CorporatePartnerUI>().FirstOrDefault(x => x.ranks != null && x.ranks.Length > 0);
            return ui == null ? new CorporatePartnerUI.RankEntry[0] : ui.ranks;
        }

        // Monte ou descend au niveau choisi. En descendant, les cadeaux des niveaux perdus sont retires.
        public static void SetRank(int level)
        {
            if (level > 0) Raise(P.CORPORATE_PARTNER_UNLOCK, 1);
            G.Progress.SetProgress(P.CORPORATE_PARTNER, level);
            GadgetsModel m = G.Model.GetGadgetsModel();
            foreach (KeyValuePair<U, int> kv in rankUpgrades) SetUpgrade(kv.Key, level >= kv.Value);
            foreach (KeyValuePair<Gadget.Id, int> kv in rankGadgets)
            {
                if (level >= kv.Value) G.Ctx.GadgetDirector.AddBlueprint(kv.Key);
                else { m.blueprints.Remove(kv.Key); m.availBlueprints.Remove(kv.Key); m.registeredBlueprints.Remove(kv.Key); m.gadgets.Remove(kv.Key); }
            }
        }

        static void Raise(P t, int v) { if (G.Progress.GetProgress(t) < v) G.Progress.SetProgress(t, v); }

        // ------------------------------------------------ zones

        static List<Place> places;
        public static List<Place> Places
        {
            get
            {
                if (places != null) return places;
                string[] none = new string[0];
                places = new List<Place>
                {
                    new Place { name = "t.grotto", icon = "iconExpanGrotto", dest = "RanchGrotto", doors = new[] { "door0231652753" }, progress = new[] { P.UNLOCK_GROTTO } },
                    new Place { name = "t.overgrowth", icon = "iconExpanOvergrowth", dest = "RanchOvergrowth", doors = new[] { "door0308232953" }, progress = new[] { P.UNLOCK_OVERGROWTH } },
                    new Place { name = "t.lab", icon = "iconZoneLab", dest = "RanchLabReceiver", doors = new[] { "door0826640170" }, progress = new[] { P.UNLOCK_LAB } },
                    new Place { name = "t.docks", icon = "iconExpanDocks", dest = "#docks", doors = new[] { "door0856585332" }, progress = new[] { P.UNLOCK_DOCKS } },
                    new Place { name = "t.reef", icon = "iconZoneReef", dest = "ReefBeach" },
                    new Place { name = "t.sea", icon = "iconZoneSea", dest = "SeaMustacheIsland" },
                    new Place { name = "t.quarry", icon = "iconZoneQuarry", dest = "QuarryCaveHub", doors = new[] { "door0646655257", "door1120662096" }, progress = new[] { P.UNLOCK_QUARRY } },
                    new Place { name = "t.moss", icon = "iconZoneMoss", dest = "HobsonVault002Entrance", doors = new[] { "door0220719619", "door1946130400" }, progress = new[] { P.UNLOCK_MOSS } },
                    new Place { name = "t.ruins", icon = "iconZoneRuins", dest = "RuinsTempleExitTeleporter", doors = new[] { "door1018046751" }, progress = new[] { P.UNLOCK_RUINS }, slots = new[] { "cellReef_RuinsGardenOfTranquility/" } },
                    new Place { name = "t.desert", icon = "iconZoneDesert", dest = "DesertTempleReceiver", progress = new[] { P.UNLOCK_DESERT }, slots = new[] { "cellRuins_TempleExitTeleporter/", "cellDesert_TempleReceiver/" } },
                    new Place { name = "t.wilds", icon = "iconZoneWilds", dest = "Wilds", progress = new[] { P.UNLOCK_OGDEN_MISSIONS, P.UNLOCK_WILDS } },
                    new Place { name = "t.ogden_retreat", icon = "iconZoneOgdensRetreat", dest = "OgdensOutpost", progress = new[] { P.UNLOCK_OGDEN_MISSIONS } },
                    new Place { name = "t.mochi_manor", icon = "iconZoneMochiEstate", dest = "MochiEstate", progress = new[] { P.UNLOCK_MOCHI_MISSIONS } },
                    new Place { name = "t.valley", icon = "iconZoneNimbleValley", progress = new[] { P.UNLOCK_MOCHI_MISSIONS, P.UNLOCK_VALLEY } },
                    new Place { name = "t.viktor_lab", icon = "iconZoneViktorLab", dest = "ViktorLabReceiver", progress = new[] { P.UNLOCK_VIKTOR_MISSIONS } },
                    new Place { name = "t.slimulations_world", icon = "iconZoneSlimeulation", progress = new[] { P.UNLOCK_VIKTOR_MISSIONS, P.UNLOCK_SLIMULATIONS } },
                    new Place { name = "#portes", icon = null, doors = new[] { "door0980758549", "door1357156934", "door1425199917", "door0093257359", "door0268859430", "door1605973474", "door1089650386" }, slots = new[] { "PlortSwitch_rockCanyon", "PlortSwitch_tangle", "PlortSwitch_dervishCourt", "PlortSwitch_mosaicTower" } }
                };
                return places;
            }
        }

        public static string NameOf(Place p) { return p.name == "#portes" ? G.T("Portes secr\u00e8tes et statues", "Secret doors and statues") : G.Text("pedia", p.name, p.name); }

        static string PathOf(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

        static List<PuzzleSlot> SlotsOf(Place p)
        {
            if (p.slots.Length == 0) return new List<PuzzleSlot>();
            return G.InScene<PuzzleSlot>().Where(s => { string path = PathOf(s.transform); return p.slots.Any(path.Contains); }).ToList();
        }

        public static bool IsOpen(Place p)
        {
            AccessDoorModel d;
            Dictionary<string, AccessDoorModel> doors = G.Model.AllDoors();
            return p.progress.All(G.Progress.HasProgress) && p.doors.All(x => doors.TryGetValue(x, out d) && d.state != AccessDoor.State.LOCKED) && SlotsOf(p).All(s => !s.IsLocked());
        }

        public static void SetOpen(Place p, bool open)
        {
            Dictionary<string, AccessDoorModel> doors = G.Model.AllDoors();
            HashSet<P> counted = new HashSet<P>();
            List<AccessDoor> inScene = p.doors.Length == 0 ? new List<AccessDoor>() : G.InScene<AccessDoor>().ToList();
            foreach (string id in p.doors)
            {
                AccessDoorModel m;
                if (!doors.TryGetValue(id, out m)) continue;
                m.state = open ? AccessDoor.State.OPEN : AccessDoor.State.LOCKED;
                if (m.progress != null) counted.UnionWith(m.progress);
                AccessDoor d = inScene.FirstOrDefault(x => x.id == id);
                if (d != null && d.gameObject.activeInHierarchy) Cheat.Step("porte " + id, delegate { d.CurrState = m.state; });
            }
            foreach (P t in counted) G.Progress.SetProgress(t, doors.Values.Count(m => m.state != AccessDoor.State.LOCKED && m.progress != null && m.progress.Contains(t)));
            foreach (P t in p.progress)
            {
                if (counted.Contains(t)) continue;
                if (open) Raise(t, 1);
                // Un acces partage avec un autre lieu encore ouvert (ex. Ogden + Archipel) n'est ferme que par ce lieu.
                else if (t == p.progress[p.progress.Length - 1]) G.Progress.SetProgress(t, 0);
            }
            Dictionary<string, PuzzleSlotModel> slots = G.Model.AllSlots();
            foreach (PuzzleSlot s in SlotsOf(p))
            {
                PuzzleSlotModel m;
                if (!slots.TryGetValue(s.id, out m)) continue;
                m.filled = open;
                Cheat.Step("statue " + s.id, m.NotifyParticipants);
            }
            if (open && p.progress.Contains(P.UNLOCK_QUARRY)) G.Progress.CheckTrackers();
        }

        public static void Go(Place p)
        {
            if (p.dest == "#docks")
            {
                Spot s = Ranch.Spots.FirstOrDefault(x => x.region.name.IndexOf("Docks", StringComparison.OrdinalIgnoreCase) >= 0);
                if (s == null) throw new Exception("docks introuvables");
                Teleport(s.Pos + s.loc.transform.forward * 8.5f + Vector3.up * 2f, s.region.setId, null);
                return;
            }
            TeleportDestination d = G.InScene<TeleportDestination>().FirstOrDefault(x => x.teleportDestinationName == p.dest);
            if (d == null) throw new Exception("destination introuvable : " + p.dest);
            Region r = G.RegionOf(d.transform);
            TeleportSource back = d.GetComponent<TeleportSource>();
            if (back != null) back.waitForTriggerExit = true;     // sinon on repart aussitot dans l'autre sens
            Teleport(d.GetPosition(), r != null ? r.setId : d.regionSetId, d.GetEulerAngles());
        }

        // ------------------------------------------------ defis

        public class Rancher
        {
            public string id;
            public ExchangeDirector.OfferType offer, again;
            public P rewards, missions, last;
        }

        public static readonly Rancher[] Ranchers =
        {
            new Rancher { id = "ogden", offer = ExchangeDirector.OfferType.OGDEN, again = ExchangeDirector.OfferType.OGDEN_RECUR, rewards = P.OGDEN_REWARDS, missions = P.UNLOCK_OGDEN_MISSIONS, last = P.UNLOCK_WILDS },
            new Rancher { id = "mochi", offer = ExchangeDirector.OfferType.MOCHI, again = ExchangeDirector.OfferType.MOCHI_RECUR, rewards = P.MOCHI_REWARDS, missions = P.UNLOCK_MOCHI_MISSIONS, last = P.UNLOCK_VALLEY },
            new Rancher { id = "viktor", offer = ExchangeDirector.OfferType.VIKTOR, again = ExchangeDirector.OfferType.VIKTOR_RECUR, rewards = P.VIKTOR_REWARDS, missions = P.UNLOCK_VIKTOR_MISSIONS, last = P.UNLOCK_SLIMULATIONS }
        };

        public static ExchangeDirector.ProgressOfferEntry Steps(Rancher r) { return G.Ctx.ExchangeDirector.progressOffers.First(o => o.specialOfferType == r.offer); }

        // Nombre de defis termines chez cet eleveur, de 0 a 3.
        public static void SetRancher(Rancher r, int done)
        {
            if (done > 0) { Raise(r.missions, 1); Raise(r.last, 1); }
            G.Progress.SetProgress(r.rewards, done);
            Dictionary<ExchangeDirector.OfferType, ExchangeDirector.Offer> offers = G.Model.GetWorldModel().currOffers;
            if (offers.ContainsKey(r.offer)) G.Ctx.ExchangeDirector.RewardsDidSpawn(r.offer);
            if (done < 3 && offers.ContainsKey(r.again)) G.Ctx.ExchangeDirector.RewardsDidSpawn(r.again);
        }

        public static bool HasDaily { get { return G.Model.GetWorldModel().currOffers.ContainsKey(ExchangeDirector.OfferType.GENERAL); } }

        public static void FinishDaily()
        {
            ExchangeDirector x = G.Ctx.ExchangeDirector;
            List<ExchangeDirector.ItemEntry> rewards = x.GetOfferRewards(ExchangeDirector.OfferType.GENERAL);
            if (rewards == null) return;
            foreach (ExchangeDirector.ItemEntry e in rewards.ToList())
            {
                if (e.specReward != ExchangeDirector.NonIdentReward.NONE) G.Ctx.PlayerState.AddCurrency(ExchangeBreakOnImpact.GetNewbucksRewardValue(e.specReward), PlayerState.CoinsType.NORM);
                else Give.InFront(e.id, e.count);
            }
            x.RewardsDidSpawn(ExchangeDirector.OfferType.GENERAL);
        }

        // ------------------------------------------------ labo

        public static bool HasBlueprint(Gadget.Id g) { return G.Model.GetGadgetsModel().blueprints.Contains(g); }

        public static void SetBlueprint(Gadget.Id g, bool on)
        {
            GadgetsModel m = G.Model.GetGadgetsModel();
            if (on) { m.registeredBlueprints.Add(g); m.availBlueprints.Add(g); m.blueprints.Add(g); }
            else m.blueprints.Remove(g);
        }

        public static void StockGadget(Gadget.Id g, int count) { G.Model.GetGadgetsModel().gadgets[g] = count; }

        public static IEnumerable<Identifiable.Id> RefineryItems { get { return Identifiable.CRAFT_CLASS.Union(Identifiable.PLORT_CLASS).Where(GadgetDirector.IsRefineryResource); } }

        public static void FillRefinery() { foreach (Identifiable.Id i in RefineryItems.ToList()) G.Model.GetGadgetsModel().craftMatCounts[i] = GadgetDirector.REFINERY_MAX; }

        // ------------------------------------------------ decorizateur

        public static int DecoCount(Identifiable.Id i) { return G.Model.GetDecorizerModel().GetCount(i); }

        public static void SetDeco(IEnumerable<Identifiable.Id> ids, int count)
        {
            DecorizerModel m = G.Model.GetDecorizerModel();
            Dictionary<Identifiable.Id, int> all = new Dictionary<Identifiable.Id, int>();
            foreach (KeyValuePair<Identifiable.Id, int> kv in (ReferenceCount<Identifiable.Id>)decoContents.GetValue(m)) all[kv.Key] = kv.Value;
            foreach (Identifiable.Id i in ids) { if (count > 0) all[i] = count; else all.Remove(i); }
            decoContents.SetValue(m, new ReferenceCount<Identifiable.Id>(all, Identifiable.idComparer));
            m.NotifyParticipants();
        }

        // ------------------------------------------------ slimepedia, styles, collections

        public static IEnumerable<PediaDirector.Id> PediaIds { get { return Enum.GetValues(typeof(PediaDirector.Id)).Cast<PediaDirector.Id>().Where(i => i != PediaDirector.Id.LOCKED && G.Icon(i) != null); } }

        public static void UnlockPedia()
        {
            foreach (PediaDirector.Id i in Enum.GetValues(typeof(PediaDirector.Id)))
                if (i != PediaDirector.Id.LOCKED) G.Ctx.PediaDirector.UnlockWithoutPopup(i);
        }

        public static bool OwnsStyles { get { try { return G.Game.DLCDirector.IsPackageInstalledAndEnabled(DLCPackage.Id.SECRET_STYLE); } catch { return false; } } }

        // Styles secrets : seulement si le jeu confirme que le DLC est possede et installe.
        public static bool SecretStyles()
        {
            if (!OwnsStyles) return false;
            foreach (SlimeDefinition d in G.Game.SlimeDefinitions.Slimes)
            {
                if (d.IsLargo || d.AppearancesDynamic == null) continue;
                foreach (SlimeAppearance a in d.AppearancesDynamic) G.Ctx.SlimeAppearanceDirector.UnlockAppearance(d, a);
            }
            return true;
        }

        static bool PodAllowed(TreasurePod p) { return OwnsStyles || !DLCDirector.SECRET_STYLE_TREASURE_PODS.Contains(p.id); }

        public static List<TreasurePod> Pods() { return G.InScene<TreasurePod>().Where(p => G.Model.AllPods().ContainsKey(p.id) && PodAllowed(p)).ToList(); }

        public static bool IsPodOpen(TreasurePod p) { return G.Model.AllPods()[p.id].state == TreasurePod.State.OPEN; }

        // Ouvre les capsules et range leur contenu : plans au labo, ressources a la raffinerie, decorations au Decorizateur.
        public static void OpenPods(IEnumerable<TreasurePod> pods, bool open)
        {
            foreach (TreasurePod pod in pods)
            {
                TreasurePod p = pod;
                if (IsPodOpen(p) == open) continue;
                Cheat.Step("capsule " + p.id, delegate
                {
                    p.CurrState = open ? TreasurePod.State.OPEN : TreasurePod.State.LOCKED;
                    if (!open) return;
                    if (p.blueprint != Gadget.Id.NONE) SetBlueprint(p.blueprint, true);
                    if (p.unlockedSlimeAppearance != null && p.unlockedSlimeAppearanceDefinition != null) G.Ctx.SlimeAppearanceDirector.UnlockAppearance(p.unlockedSlimeAppearanceDefinition, p.unlockedSlimeAppearance);
                    if (p.spawnObjs == null) return;
                    foreach (GameObject o in p.spawnObjs)
                    {
                        Identifiable.Id i = o == null ? Identifiable.Id.NONE : Identifiable.GetId(o);
                        if (GadgetDirector.IsRefineryResource(i)) G.Ctx.GadgetDirector.AddToRefinery(i, 1);
                        else if (Give.IsDeco(i)) G.Model.GetDecorizerModel().Add(i);
                    }
                });
            }
        }

        public static List<GordoEat> Gordos()
        {
            Dictionary<string, GordoModel> all = G.Model.AllGordos();
            return G.InScene<GordoEat>().Where(g => all.ContainsKey(g.id) && !g.name.Contains("Gold") && !g.name.Contains("Party")).ToList();
        }

        public static bool IsPopped(GordoEat g) { return G.Model.AllGordos()[g.id].gordoEatenCount == GordoEat.ALREADY_BURST_FLAG; }

        public static void SetGordos(IEnumerable<GordoEat> gordos, bool popped)
        {
            foreach (GordoEat gordo in gordos.ToList())
            {
                GordoEat g = gordo;
                if (IsPopped(g) == popped) continue;
                Cheat.Step("gordo " + g.name, delegate
                {
                    GordoModel m = G.Model.AllGordos()[g.id];
                    if (popped && g.DropsKey()) G.Player.keys++;
                    m.gordoEatenCount = popped ? GordoEat.ALREADY_BURST_FLAG : 0;
                    if (popped) m.NotifyParticipants(); else m.SetGameObjectActive(true);
                });
            }
        }

        public static void SetEchoGordos(bool popped)
        {
            foreach (EchoNoteGordoModel m in G.Model.AllEchoNoteGordos().Values)
            {
                m.state = popped ? EchoNoteGordoModel.State.POPPED : EchoNoteGordoModel.State.NOT_POPPED;
                Cheat.Step("slime scintillant", m.NotifyParticipants);
            }
            if (popped) foreach (InstrumentModel.Instrument i in G.Ctx.InstrumentDirector.unlockOrder) G.Ctx.InstrumentDirector.UnlockInstrument(i);
        }

        public static void WakeOases()
        {
            foreach (Oasis o in G.InScene<Oasis>())
            {
                Oasis oasis = o;
                OasisModel m;
                if (!G.Model.AllOases().TryGetValue(o.id, out m) || m.isLive) continue;
                if (o.gameObject.activeInHierarchy) Cheat.Step("oasis", delegate { oasis.SetLive(true); });
                m.isLive = true;
            }
        }

        // ------------------------------------------------ tout d'un coup (sauf le club 7Zee, que le joueur regle lui-meme)

        public static void Everything()
        {
            Cheat.Step("ameliorations", delegate { foreach (U u in Enum.GetValues(typeof(U))) if (RankOf(u) <= Rank) SetUpgrade(u, true); });
            Cheat.Step("cartes", G.Ctx.PlayerState.UnlockAllMaps);
            Cheat.Step("zones", delegate { foreach (Place p in Places) SetOpen(p, true); });
            Cheat.Step("defis", delegate { foreach (Rancher r in Ranchers) SetRancher(r, 3); });
            Cheat.Step("labo", delegate { foreach (Gadget.Id g in G.Gadgets) if (RankOf(g) <= Rank) { SetBlueprint(g, true); StockGadget(g, Cheat.Stock); } });
            Cheat.Step("raffinerie", FillRefinery);
            Cheat.Step("decorizateur", delegate { SetDeco(Identifiable.ECHO_CLASS.Union(Identifiable.ECHO_NOTE_CLASS).Union(Identifiable.ORNAMENT_CLASS), Cheat.Stock); });
            Cheat.Step("slimepedia", UnlockPedia);
            Cheat.Step("styles", delegate { SecretStyles(); });
        }
    }

    // Donner des objets.
    public static class Give
    {
        static readonly System.Reflection.PropertyInfo slotsProp = AccessTools.Property(typeof(Ammo), "Slots");

        public static bool IsDeco(Identifiable.Id i) { return Identifiable.IsEcho(i) || Identifiable.IsEchoNote(i) || Identifiable.IsOrnament(i); }
        public static bool CanVac(Identifiable.Id i) { return G.Ctx.PlayerState.GetPotentialAmmo().Contains(i); }
        public static bool CanRefine(Identifiable.Id i) { return GadgetDirector.IsRefineryResource(i); }
        public static bool CanSpawn(Identifiable.Id i) { return !Identifiable.IsLiquid(i) && G.Lookup.GetPrefab(i) != null; }

        // Dans l'aspipack : complete l'emplacement qui contient deja l'objet, sinon prend le premier vide.
        public static bool Vacpack(Identifiable.Id id, int count)
        {
            Ammo ammo = G.Ctx.PlayerState.GetAmmo(PlayerState.AmmoMode.DEFAULT);
            Ammo.Slot[] slots = (Ammo.Slot[])slotsProp.GetValue(ammo, null);
            int n = ammo.GetUsableSlotCount();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    if (pass == 0 ? slots[i] == null || slots[i].id != id : slots[i] != null) continue;
                    if (!ammo.MaybeAddToSpecificSlot(id, null, i, count, true)) continue;
                    if (slots[i].emotions == null) slots[i].emotions = new SlimeEmotionData();
                    return true;
                }
            return false;
        }

        public static void Refinery(Identifiable.Id id, int count)
        {
            Dictionary<Identifiable.Id, int> c = G.Model.GetGadgetsModel().craftMatCounts;
            int now;
            c.TryGetValue(id, out now);
            c[id] = Mathf.Min(GadgetDirector.REFINERY_MAX, now + count);
        }

        public static void Decorizer(Identifiable.Id id, int count) { Unlocks.SetDeco(new[] { id }, Mathf.Min(Cheat.Stock, Unlocks.DecoCount(id) + count)); }

        public const int MaxInFront = 100;

        public static void InFront(Identifiable.Id id, int count)
        {
            Transform p = G.Ctx.Player.transform;
            Vector3 centre = p.position + Quaternion.Euler(0, p.eulerAngles.y, 0) * Vector3.forward * 6f;
            GameObject prefab = G.Lookup.GetPrefab(id);
            count = Mathf.Min(count, MaxInFront);
            for (int i = 0; i < count; i++)
            {
                float r = 0.7f * Mathf.Sqrt(i), a = i * 2.39996f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(a) * r, 1.5f + i % 4 * 0.9f, Mathf.Sin(a) * r);
                SRBehaviour.InstantiateActor(prefab, G.Player.currRegionSetId, pos, Quaternion.identity, false);
            }
        }
    }
}
