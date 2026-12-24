using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    // What the debug panel (DebugMenu) may change. Nothing else in the game calls this.
    public static partial class PlayerProfile
    {
        /// <summary>With "Enter Play Mode without domain reload" nothing in memory is new by itself.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            _d = null;
            Changed = null;
            LateRewards = LateSeason = LateEvent = 0;
            _silent = false;
        }

        public static partial class Cheat
        {
            // ---- money
            public static void Give(int coins = 0, int gems = 0, int packs = 0, int xp = 0)
            {
                D.coins = Mathf.Max(0, _d.coins + coins);
                _d.gems = Mathf.Max(0, _d.gems + gems);
                _d.packs = Mathf.Max(0, _d.packs + packs);
                _d.xp = Mathf.Max(0, _d.xp + xp);
                Save();
            }

            /// <summary>The daily gift, the hero of the day and the card bundles can be bought again.</summary>
            public static void FreshShop()
            {
                D.bundlesBought = 0;
                _d.giftTaken = _d.dealTaken = false;
                Save();
            }

            public static void Starter(bool owned)
            {
                if (owned) GrantStarter();
                else { D.starterOwned = false; Save(); }
            }

            // ---- heroes
            /// <summary>Unlocks or locks a hero. The last one stays: without a hero nothing works.</summary>
            public static void Own(int hero, bool own)
            {
                if (hero < 0 || hero >= Champions.Count || (!own && OwnedCount <= 1)) return;
                D.heroOwned[hero] = own;
                Save();
            }

            public static void OwnAll(bool own)
            {
                int keep = Champions.Selected;
                for (int i = 0; i < Champions.Count; i++) D.heroOwned[i] = own || i == keep;
                Save();
            }

            public static void SetLevel(int hero, int level)
            {
                D.heroLevel[hero] = Mathf.Clamp(level, 1, MaxLevel);
                Save();
            }

            public static void AddCards(int hero, int count)
            {
                D.heroCards[hero] = Mathf.Max(0, D.heroCards[hero] + count);
                Save();
            }

            public static void OwnAllSkins(bool own) => AllSkins(own);
            public static void OwnSkin(HeroSkin skin)
            {
                if (SkinOwned(skin)) return;
                AddSkin(skin);
                Save();
            }

            // ---- the tutorial
            public static void TutorialDone(bool done)
            {
                D.tutorialDone = done;
                Save();
            }

            // ---- quests, daily wins and the season
            /// <summary>The date was just cleared: the profile looks at the calendar again and pays what was left to claim.</summary>
            static void Turn(QuestSpan span)
            {
                _ = D;
                Deal(span, Random.Range(1, 1000000));
                Save();
            }

            public static void FinishQuests(QuestSpan span)
            {
                var sheet = Sheet(span);
                for (int i = 0; i < sheet.quests.Length; i++)
                {
                    var q = QuestAt(span, i);
                    Add(sheet, q.goal, Mathf.Max(0, q.need - Have(sheet, q.goal)));
                }
                Save();
            }

            /// <summary>As if it was tomorrow: other quests, a new shop, new daily wins.</summary>
            public static void NewDay()
            {
                D.day = "";
                Turn(QuestSpan.Day);
            }

            public static void NewWeek()
            {
                D.week = "";
                Turn(QuestSpan.Week);
            }

            /// <summary>As if a new month began: a full set of its quests.</summary>
            public static void NewMonth()
            {
                D.month = "";
                Turn(QuestSpan.Month);
            }

            public static void PassTiers(int tiers)
            {
                D.passXp = PassXpAt(Mathf.Min(PassTier + tiers, PlayerProfile.PassTiers));
                Save();
            }

            public static void PassAgain()
            {
                D.passXp = _d.passClaimed = _d.passFree = _d.passPaid = 0;
                Save();
            }

            /// <summary>Stars of the event; 0 = the prizes start over.</summary>
            public static void EventStars(int stars)
            {
                D.eventStars = stars == 0 ? 0 : _d.eventStars + stars;
                if (stars == 0)
                {
                    _d.eventTaken = 0;
                    _d.eventDay = "";
                }
                Save();
            }

            public static void RoadAgain()
            {
                D.roadTaken = 0;
                Save();
            }

            // ---- the whole save
            const string AsideKey = "hm.test.aside";
            static readonly string[] TextKeys = { Key, BotPeople.Key };
            static readonly string[] NumberKeys = { "hm.trophies", "hm.trophiesBest", "hm.streak", "hm.losses", "hm.champion", "hm.introGroup3" };

            [Serializable]
            class Progress { public string[] texts; public int[] numbers; }

            /// <summary>There is a progress that was put aside.</summary>
            public static bool HasAside => PlayerPrefs.HasKey(AsideKey);

            /// <summary>Starts from nothing, like a new player. The progress so far is kept and can be brought back.</summary>
            public static void PutAside()
            {
                if (!HasAside)
                {
                    var p = new Progress { texts = new string[TextKeys.Length], numbers = new int[NumberKeys.Length] };
                    for (int i = 0; i < TextKeys.Length; i++) p.texts[i] = PlayerPrefs.GetString(TextKeys[i], "");
                    for (int i = 0; i < NumberKeys.Length; i++) p.numbers[i] = PlayerPrefs.GetInt(NumberKeys[i], int.MinValue);
                    PlayerPrefs.SetString(AsideKey, JsonUtility.ToJson(p));
                }
                Wipe();
            }

            /// <summary>Forgets everything. A progress that was put aside stays.</summary>
            public static void Wipe()
            {
                foreach (string key in TextKeys) PlayerPrefs.DeleteKey(key);
                foreach (string key in NumberKeys) PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Reread();
            }

            /// <summary>The progress that was put aside is the player's again. False when there is none.</summary>
            public static bool BringBack()
            {
                if (!HasAside) return false;
                var p = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(AsideKey));
                for (int i = 0; i < TextKeys.Length; i++)
                    if (i < p.texts.Length && p.texts[i].Length > 0) PlayerPrefs.SetString(TextKeys[i], p.texts[i]);
                    else PlayerPrefs.DeleteKey(TextKeys[i]);
                for (int i = 0; i < NumberKeys.Length; i++)
                    if (i < p.numbers.Length && p.numbers[i] != int.MinValue) PlayerPrefs.SetInt(NumberKeys[i], p.numbers[i]);
                    else PlayerPrefs.DeleteKey(NumberKeys[i]);
                PlayerPrefs.DeleteKey(AsideKey);
                PlayerPrefs.Save();
                Reread();
                return true;
            }

            static void Reread()
            {
                _d = null;
                BotPeople.Reread();
                Changed?.Invoke();
            }
        }
    }
}
