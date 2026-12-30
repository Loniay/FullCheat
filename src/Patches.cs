using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace FullCheat
{
    // Tous ces correctifs laissent le jeu normal tant que la partie n'est pas activee dans le menu.
    static class Patches
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        static Harmony h;

        public static void Apply()
        {
            h = new Harmony("fullcheat.mod");

            // Les slimes dores et chanceux ne fuient plus et ne disparaissent plus.
            Prefix(typeof(SlimeFlee).GetMethod("StartFleeing", All), "GoldStay");
            Prefix(typeof(LuckySlimeFlee).GetMethod("Flee", All), "LuckyStay");
            Prefix(typeof(DestroyAfterTime).GetMethod("RegistryUpdate", All), "RareStay");

            // Sur le ranch : rien de sauvage n'apparait, et le jeu ne supprime pas les slimes en trop.
            Prefix(typeof(CellDirector).GetMethod("UpdateToTime", All), "RanchCell");
            Prefix(typeof(CellDirector).GetMethod("Despawn", All), "KeepSlimes");
            Prefix(typeof(SpawnResource).GetMethod("Update", All), "WildPlant");
            Prefix(typeof(SpawnerTrigger).GetMethod("OnTriggerEnter", All), "WildTrigger");

            // Jardin de gingembre.
            Prefix(typeof(LandPlot).GetMethod("Attach", All), "GingerPatch");

            // La borne de chaque enclos propose aussi de choisir ce qu'il y a dedans.
            Postfix(typeof(LandPlotUI).GetMethod("RebuildUI", All), "PlotTerminal");

            // Le menu pause du jeu ne s'ouvre pas par-dessus le notre.
            Prefix(typeof(PauseMenu).GetMethod("Update", All), "NoPauseMenu");

            // Une partie avec triche ne debloque aucun succes et ne touche pas aux statistiques du profil, sauf si le joueur le demande.
            string[] names = { "AddToStat", "SetStat", "MaybeUpdateMaxStat", "CheckAchievement" };
            foreach (MethodInfo m in typeof(AchievementsDirector).GetMethods(All))
            {
                if (names.Contains(m.Name)) Prefix(m, "Block");
                else if (m.Name == "AwardAchievement") Prefix(m, "BlockBool");
            }
        }

        static void Prefix(MethodInfo target, string prefix)
        {
            try { h.Patch(target, new HarmonyMethod(typeof(Patches).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic))); }
            catch (Exception e) { Cheat.Log("ERREUR correctif " + prefix + " : " + e); }
        }

        static void Postfix(MethodInfo target, string postfix)
        {
            try { h.Patch(target, null, new HarmonyMethod(typeof(Patches).GetMethod(postfix, BindingFlags.Static | BindingFlags.NonPublic))); }
            catch (Exception e) { Cheat.Log("ERREUR correctif " + postfix + " : " + e); }
        }

        // Ajoute une ligne en tete du menu de la borne ; tout le reste du menu du jeu est garde tel quel.
        static void PlotTerminal(LandPlotUI __instance, LandPlot ___activator, PurchaseUI ___purchaseUI)
        {
            if (!Cheat.Active || ___activator == null || ___purchaseUI == null) return;
            LandPlotLocation loc = ___activator.GetComponentInParent<LandPlotLocation>();
            Spot spot = loc == null ? null : Ranch.Spots.FirstOrDefault(s => s.loc == loc);
            if (spot == null) return;
            bool slimes = ___activator.typeId == LandPlot.Id.CORRAL;
            Sprite icon = G.Icon(PediaDirector.Id.PINK_SLIME);
            PurchaseUI.Purchasable p = new PurchaseUI.Purchasable(
                MessageUtil.Taint(slimes ? G.T("Choisir le slime", "Choose the slime") : G.T("Choisir le contenu", "Choose the contents")), icon, icon,
                MessageUtil.Taint(G.T("Choisis ce que tu veux mettre ici, et combien. Ce qu\u0027il y a dedans maintenant sera remplac\u00e9.", "Choose what goes in here, and how many. What is inside now will be replaced.")),
                0, null, delegate { __instance.Close(); Cheat.I.StartCoroutine(OpenPicker(spot.id)); }, () => true, () => true, MessageUtil.Taint(G.T("Choisir", "Choose")), null, null, null, false);
            ___purchaseUI.AddButton(p, false);
            Transform list = ___purchaseUI.buttonListPanel.transform;
            list.GetChild(list.childCount - 1).SetAsFirstSibling();
        }

        // Laisse le jeu fermer son menu (et relancer le temps) avant d'ouvrir le notre.
        static System.Collections.IEnumerator OpenPicker(string id)
        {
            float t = Time.unscaledTime;
            yield return null;
            while (Time.timeScale <= 0f && Time.unscaledTime - t < 2f) yield return null;
            if (G.InGame) Menu.OpenPicker(id);
        }

        static bool NoSteam { get { return Cheat.Active && !Cheat.Cfg.steam; } }
        static bool Block() { return !NoSteam; }
        static bool BlockBool(ref bool __result) { if (!NoSteam) return true; __result = false; return false; }

        static bool Rare { get { return Cheat.Active && Cheat.Cfg.rareStay; } }
        static bool GoldStay(SlimeFlee __instance) { return !(__instance is GoldSlimeFlee && Rare); }
        static bool LuckyStay() { return !Rare; }

        static bool RareStay(DestroyAfterTime __instance)
        {
            if (!Rare) return true;
            Identifiable i = __instance.GetComponent<Identifiable>();
            return i == null || (i.id != Identifiable.Id.GOLD_SLIME && i.id != Identifiable.Id.LUCKY_SLIME);
        }

        static bool NoWild { get { return Cheat.Active && Cheat.Cfg.noWild; } }
        static bool RanchCell(CellDirector __instance) { return !(NoWild && Ranch.IsPlotCell(__instance)); }
        static bool KeepSlimes(CellDirector __instance) { return !(Cheat.Active && Ranch.IsPlotCell(__instance)); }
        static bool WildPlant(LandPlot ___landPlot, Region ___region) { return !(NoWild && ___landPlot == null && ___region != null && ___region.name.StartsWith("cellRanch_")); }
        static bool WildTrigger(SpawnerTrigger __instance) { return !(NoWild && Ranch.IsPlotCell(__instance.GetComponentInParent<CellDirector>())); }

        static void GingerPatch(LandPlot __instance, GameObject toAttach) { if (toAttach != null && Ranch.IsGingerPlot(__instance)) Ranch.MakeGinger(toAttach); }

        static bool NoPauseMenu() { return !Menu.IsOpen; }

        // ------------------------------------------------ mod multijoueur SRMP, s'il est installe

        static bool srmpDone;
        static PropertyInfo srmpOnline;
        static MonoBehaviour[] srmpWindows = new MonoBehaviour[0];

        // SRMP peut etre charge apres nous : on le cherche une fois la partie lancee.
        public static void FixSrmp()
        {
            if (srmpDone) return;
            srmpDone = true;
            Assembly a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "SRMP");
            if (a == null) return;
            Type globals = a.GetType("SRMultiplayer.Globals"), drone = a.GetType("SRMultiplayer.Networking.NetworkDrone");
            srmpOnline = globals == null ? null : globals.GetProperty("IsMultiplayer", BindingFlags.Public | BindingFlags.Static);
            MethodInfo update = drone == null ? null : drone.GetMethod("Update", All);
            // En solo, SRMP essaie d'envoyer la position des drones a un reseau qui n'existe pas : une erreur par drone, en continu.
            if (srmpOnline != null && update != null) { Prefix(update, "OnlyOnline"); Cheat.Log("correctif drones de SRMP en solo"); }
        }

        static bool OnlyOnline() { return (bool)srmpOnline.GetValue(null, null); }

        // La fenetre de SRMP se dessine par-dessus tout : on la masque tant que le menu est ouvert.
        public static void HideSrmp(bool hide)
        {
            if (hide) srmpWindows = Resources.FindObjectsOfTypeAll<MonoBehaviour>().Where(m => m != null && m.enabled && m.GetType().Assembly.GetName().Name == "SRMP" && m.GetType().GetMethod("OnGUI", All) != null).ToArray();
            foreach (MonoBehaviour m in srmpWindows) if (m != null) m.enabled = !hide;
            if (!hide) srmpWindows = new MonoBehaviour[0];
        }
    }
}
