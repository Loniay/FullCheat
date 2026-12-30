using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using Achievement = AchievementsDirector.Achievement;

namespace FullCheat
{
    // Debloque ou retire les succes choisis, sur le profil du jeu et sur Steam. Seulement quand le joueur le demande et confirme.
    static class Achievements
    {
        public static readonly Achievement[] All = Enum.GetValues(typeof(Achievement)).Cast<Achievement>().ToArray();
        public static readonly HashSet<Achievement> Picked = new HashSet<Achievement>();

        static AchievementsDirector Director { get { return G.Ctx.AchievementsDirector; } }
        static string Key(Achievement a) { return a.ToString().ToLowerInvariant(); }
        public static string Name(Achievement a) { return G.Text("achieve", "t." + Key(a), a.ToString()); }
        public static string Goal(Achievement a) { return G.Text("achieve", "m.reqmt." + Key(a), ""); }
        public static Sprite Icon(Achievement a) { try { return Director.GetAchievementImage(Key(a), a); } catch { return null; } }

        static HashSet<Achievement> Earned
        {
            get { return ((MonomiPark.SlimeRancher.DataModel.ProfileAchievesModel)HarmonyLib.AccessTools.Field(typeof(AchievementsDirector), "profileAchievesModel").GetValue(Director)).earnedAchievements; }
        }

        // Succes obtenus : ceux que Steam connait, ou ceux du jeu si Steam ne repond pas.
        public static HashSet<Achievement> Done()
        {
            Dictionary<Achievement, uint> steam = OnSteam();
            return new HashSet<Achievement>(steam != null ? steam.Keys : All.Where(a => Director.HasAchievement(a)));
        }

        // Succes arrives tous ensemble (debloques par ce menu) : au moins 5 a moins de 5 secondes les uns des autres.
        public static List<Achievement> LastBatch()
        {
            Dictionary<Achievement, uint> steam = OnSteam();
            List<Achievement> batch = new List<Achievement>(), last = new List<Achievement>();
            if (steam == null) return last;
            uint before = 0;
            foreach (KeyValuePair<Achievement, uint> k in steam.Where(k => k.Value > 0).OrderBy(k => k.Value))
            {
                if (k.Value - before > 5) batch = new List<Achievement>();
                batch.Add(k.Key);
                before = k.Value;
                if (batch.Count >= 5) last = batch;
            }
            return last;
        }

        public static IEnumerator Unlock(List<Achievement> list)
        {
            return Run(list, delegate(Achievement a) { SteamDirector.AddAchievement(a); Earned.Add(a); }, delegate(Dictionary<Achievement, uint> steam)
            {
                Cheat.I.Say(G.T("Succ\u00e8s re\u00e7us par Steam : ", "Achievements received by Steam: ") + list.Count(a => steam.ContainsKey(a)) + " / " + list.Count);
            });
        }

        // Sans couper les succes de la partie, un ranch deja rempli les redonnerait aussitot.
        public static IEnumerator Remove(List<Achievement> list)
        {
            Cheat.Cfg.steam = false;
            Cheat.Cfg.Save();
            return Run(list, delegate(Achievement a) { if (!SteamClear(a.ToString())) throw new Exception("refus de Steam"); Earned.Remove(a); }, delegate(Dictionary<Achievement, uint> steam)
            {
                Cheat.I.Say(G.T("Succ\u00e8s retir\u00e9s : ", "Achievements removed: ") + list.Count(a => !steam.ContainsKey(a)) + " / " + list.Count + G.T(". Les succ\u00e8s sont coup\u00e9s dans cette partie.", ". Achievements are now off in this save."));
            });
        }

        static IEnumerator Run(List<Achievement> list, Action<Achievement> one, Action<Dictionary<Achievement, uint>> report)
        {
            int n = 0;
            foreach (Achievement a in list)
            {
                Achievement x = a;
                if (Cheat.Step("succes " + x, delegate { one(x); })) Picked.Remove(x);
                Cheat.I.Progress = ++n / (float)list.Count;
                if (n % 5 == 0) Cheat.I.Say(G.T("Succ\u00e8s : ", "Achievements: ") + n + " / " + list.Count);
                yield return new WaitForSecondsRealtime(0.1f);
            }
            Cheat.Step("envoi a Steam", delegate { SteamStore(); });
            Cheat.Step("profil", delegate { G.Game.AutoSaveDirector.SaveProfile(); });
            yield return new WaitForSecondsRealtime(1f);
            Dictionary<Achievement, uint> steam = OnSteam();
            if (steam == null) Cheat.I.Say(G.T("Steam n'a pas r\u00e9pondu : v\u00e9rifie sur ton profil.", "Steam did not answer: check your profile."));
            else report(steam);
        }

        // ------------------------------------------------ Steam (la bibliotheque est celle du jeu)

        static MethodInfo SteamCall(string name, params Type[] args)
        {
            return AppDomain.CurrentDomain.GetAssemblies().Select(d => d.GetType("Steamworks.SteamUserStats")).First(z => z != null).GetMethod(name, args);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool SteamClear(string name) { return (bool)SteamCall("ClearAchievement", typeof(string)).Invoke(null, new object[] { name }); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool SteamStore() { return (bool)SteamCall("StoreStats").Invoke(null, null); }

        // Succes obtenus sur Steam et leur date (secondes depuis 1970), null si Steam ne repond pas.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Dictionary<Achievement, uint> OnSteam()
        {
            try
            {
                MethodInfo get = SteamCall("GetAchievementAndUnlockTime", typeof(string), typeof(bool).MakeByRefType(), typeof(uint).MakeByRefType());
                Dictionary<Achievement, uint> r = new Dictionary<Achievement, uint>();
                bool answered = false;
                foreach (Achievement a in All)
                {
                    object[] args = { a.ToString(), false, 0u };
                    if (!(bool)get.Invoke(null, args)) continue;
                    answered = true;
                    if ((bool)args[1]) r[a] = (uint)args[2];
                }
                return answered ? r : null;
            }
            catch (Exception e) { Cheat.Log("lecture des succes Steam impossible : " + e.Message); return null; }
        }
    }
}