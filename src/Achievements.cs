using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Achievement = AchievementsDirector.Achievement;

namespace FullCheat
{
    // Debloque les succes choisis, sur le profil du jeu et sur Steam. Seulement quand le joueur le demande et confirme.
    static class Achievements
    {
        public static readonly Achievement[] All = Enum.GetValues(typeof(Achievement)).Cast<Achievement>().ToArray();
        public static readonly HashSet<Achievement> Picked = new HashSet<Achievement>();

        static AchievementsDirector Director { get { return G.Ctx.AchievementsDirector; } }
        static string Key(Achievement a) { return a.ToString().ToLowerInvariant(); }
        public static string Name(Achievement a) { return G.Text("achieve", "t." + Key(a), a.ToString()); }
        public static string Goal(Achievement a) { return G.Text("achieve", "m.reqmt." + Key(a), ""); }
        public static Sprite Icon(Achievement a) { try { return Director.GetAchievementImage(Key(a), a); } catch { return null; } }

        // Succes deja obtenus : dans le jeu et, si Steam repond, sur Steam aussi.
        public static HashSet<Achievement> Done()
        {
            HashSet<Achievement> steam = OnSteam();
            return new HashSet<Achievement>(All.Where(a => Director.HasAchievement(a) && (steam == null || steam.Contains(a))));
        }

        public static IEnumerator Unlock(List<Achievement> list)
        {
            object profile = HarmonyLib.AccessTools.Field(typeof(AchievementsDirector), "profileAchievesModel").GetValue(Director);
            HashSet<Achievement> earned = ((MonomiPark.SlimeRancher.DataModel.ProfileAchievesModel)profile).earnedAchievements;
            int n = 0;
            foreach (Achievement a in list)
            {
                Achievement x = a;
                if (Cheat.Step("succes " + x, delegate { SteamDirector.AddAchievement(x); })) { earned.Add(x); Picked.Remove(x); }
                Cheat.I.Progress = ++n / (float)list.Count;
                if (n % 5 == 0) Cheat.I.Say(G.T("Succ\u00e8s : ", "Achievements: ") + n + " / " + list.Count);
                yield return new WaitForSecondsRealtime(0.1f);
            }
            Cheat.Step("profil", delegate { G.Game.AutoSaveDirector.SaveProfile(); });
            yield return new WaitForSecondsRealtime(1f);
            HashSet<Achievement> steam = OnSteam();
            if (steam == null) Cheat.I.Say(G.T("Steam n'a pas r\u00e9pondu : v\u00e9rifie sur ton profil.", "Steam did not answer: check your profile."));
            else Cheat.I.Say(G.T("Succ\u00e8s re\u00e7us par Steam : ", "Achievements received by Steam: ") + list.Count(a => steam.Contains(a)) + " / " + list.Count);
        }

        // Succes que Steam connait comme debloques, null si Steam ne repond pas.
        public static HashSet<Achievement> OnSteam()
        {
            try
            {
                Type t = AppDomain.CurrentDomain.GetAssemblies().Select(d => d.GetType("Steamworks.SteamUserStats")).First(z => z != null);
                MethodInfo get = t.GetMethod("GetAchievement", new[] { typeof(string), typeof(bool).MakeByRefType() });
                HashSet<Achievement> r = new HashSet<Achievement>();
                bool answered = false;
                foreach (Achievement a in All)
                {
                    object[] args = { a.ToString(), false };
                    if (!(bool)get.Invoke(null, args)) continue;
                    answered = true;
                    if ((bool)args[1]) r.Add(a);
                }
                return answered ? r : null;
            }
            catch (Exception e) { Cheat.Log("lecture des succes Steam impossible : " + e.Message); return null; }
        }
    }
}