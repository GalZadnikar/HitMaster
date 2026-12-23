using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // What is on each tab. To add something: one more B(...) in a Row(...).
    public partial class DebugMenu
    {
        static readonly string[] Tabs = { "TUTORIAL", "MONEY", "HEROES", "FRIENDS", "PROGRESS", "MATCH", "SYSTEM" };
        const int MatchPage = 5;

        // these stay on until they are switched off again
        bool _cantDie, _endless, _still, _fps;
        float _speed = 1f;
        int _frames, _counted;
        float _countUntil;

        void Fill(int tab)
        {
            switch (tab)
            {
                case 0: TutorialTab(); break;
                case 1: MoneyTab(); break;
                case 2: HeroesTab(); break;
                case 3: FriendsTab(); break;
                case 4: ProgressTab(); break;
                case MatchPage: MatchTab(); break;
                default: SystemTab(); break;
            }
        }

        static string NameOf(int hero) => Champions.Get(hero).displayName.ToUpperInvariant();

        // ------------------------------------------------------------------ tutorial

        void TutorialTab()
        {
            if (Tutorial.Running)
            {
                Head("ON NOW");
                Note(() => Tutorial.Live != null ? "Step: " + Tutorial.Live.At : "Loading...");
                Row(B("NEXT STEP", () => { Live(t => t.NextStep()); Close(); }, Look.Green),
                    B("SKIP TO THE NAME", () => { Live(t => t.Skip()); Close(); }));
                Row(B("STOP, IT IS DONE", () => LeaveTutorial(true)),
                    B("STOP, IT COMES AGAIN", () => LeaveTutorial(false)));
            }
            Head(Tutorial.Running ? "AGAIN" : "PLAY IT");
            Row(B("FROM THE START", () => PlayTutorial(Tutorial.Step.Pick), Look.Green));
            Row(B("MOVE", () => PlayTutorial(Tutorial.Step.Move)), B("JUST TAP", () => PlayTutorial(Tutorial.Step.Tap)), B("DODGE", () => PlayTutorial(Tutorial.Step.Dodge)));
            Row(B("BONUS BOX", () => PlayTutorial(Tutorial.Step.Box)), B("K.O.", () => PlayTutorial(Tutorial.Step.Fight)), B("NAME", () => PlayTutorial(Tutorial.Step.Name)));
            Head("WHEN THE GAME STARTS");
            Note(() => PlayerProfile.NeedsTutorial ? "The tutorial comes at the next start." : "The tutorial is done. It does not come again.");
            Row(Switch("TUTORIAL AT THE NEXT START", () => PlayerProfile.NeedsTutorial, on => PlayerProfile.Cheat.TutorialDone(!on)));
            Note(() => "To see all of it as a new player does, with one hero and no coins: SYSTEM > NEW PLAYER.", 2);
        }

        static void Live(System.Action<Tutorial> act)
        {
            if (Tutorial.Live != null) act(Tutorial.Live);
        }

        void PlayTutorial(Tutorial.Step from)
        {
            Close();
            Live(t => t.Stop());
            lobby.ShowMenu(null);
            if (Tutorial.Open(from)) lobby.root.SetActive(false);
        }

        void LeaveTutorial(bool done)
        {
            Close();
            Live(t => t.Stop());
            // whoever has no hero yet gets the first one: the menu needs one
            if (done || PlayerProfile.OwnedCount == 0) PlayerProfile.FinishTutorial(Tutorial.Common());
            PlayerProfile.Cheat.TutorialDone(done);
            lobby.ShowMenu(null);
        }

        // ------------------------------------------------------------------ money

        void MoneyTab()
        {
            Head("COINS");
            Row(Coins(100), Coins(1000), Coins(10000), B("TO 0", () => PlayerProfile.Cheat.Give(coins: -PlayerProfile.Coins), Look.Red));
            Head("GEMS");
            Row(Gems(10), Gems(100), Gems(1000), B("TO 0", () => PlayerProfile.Cheat.Give(gems: -PlayerProfile.Gems), Look.Red));
            Head("PACKS");
            Row(Packs(1), Packs(10), B("TO 0", () => PlayerProfile.Cheat.Give(packs: -PlayerProfile.Packs), Look.Red), B("OPEN ONE", OpenPack, Look.Green));
            Head("ACCOUNT LEVEL");
            Note(() => "Level " + PlayerProfile.AccountLevel);
            Row(B("+1 LEVEL", () => PlayerProfile.Cheat.Give(xp: PlayerProfile.XpPerLevel)), B("+10 LEVELS", () => PlayerProfile.Cheat.Give(xp: 10 * PlayerProfile.XpPerLevel)));
            Head("SHOP");
            Row(B("FRESH DAILY OFFERS", () => { PlayerProfile.Cheat.FreshShop(); Said("Gift, hero of the day and bundles are back"); }));
            Row(Switch("STARTER PACK", () => PlayerProfile.StarterOwned, PlayerProfile.Cheat.Starter), Switch("PREMIUM PASS", () => PlayerProfile.PremiumPass, PlayerProfile.UnlockPremium));
        }

        static Knob Coins(int n) => B("+" + n.ToString("N0"), () => PlayerProfile.Cheat.Give(coins: n));
        static Knob Gems(int n) => B("+" + n.ToString("N0"), () => PlayerProfile.Cheat.Give(gems: n));
        static Knob Packs(int n) => B("+" + n, () => PlayerProfile.Cheat.Give(packs: n));

        void OpenPack()
        {
            if (match.InMatch || Tutorial.Running) { Said("Only in the menu"); return; }
            if (PlayerProfile.Packs == 0) PlayerProfile.Cheat.Give(packs: 1);
            Close();
            menu.ShowTab(2);
            menu.OpenOnePack();
        }

        // ------------------------------------------------------------------ heroes

        void HeroesTab()
        {
            Head("ALL HEROES");
            Row(B("UNLOCK ALL", () => PlayerProfile.Cheat.OwnAll(true), Look.Green), B("LOCK ALL BUT MINE", () => PlayerProfile.Cheat.OwnAll(false), Look.Red, true));
            Row(B("LEVEL 1", () => AllTo(1)), B("LEVEL " + PlayerProfile.UltiLevel + ": ULTI", () => AllTo(PlayerProfile.UltiLevel)), B("TOP LEVEL", () => AllTo(PlayerProfile.MaxLevel)), B("+50 CARDS", () => AllCards(50)));
            Head("ONE BY ONE");
            for (int i = 0; i < Champions.Count; i++)
            {
                int hero = i;
                float y = _y;
                var info = Rarities.Of(hero);
                string color = ColorUtility.ToHtmlStringRGB(info.color);
                var label = Copy("Note", 8f, 262f, 96f).GetComponent<TMPro.TMP_Text>();
                label.alignment = TMPro.TextAlignmentOptions.Left;
                _notes.Add((label, () => "<size=38>" + NameOf(hero) + "</size>\n<size=25><color=#" + color + ">" + info.name + "</color>  LV" + PlayerProfile.Level(hero) + " · " + PlayerProfile.Cards(hero) + "</size>"));
                _y = y;
                Row(276f, 5, 0, new[]
                {
                    Switch("", () => PlayerProfile.Owned(hero), on => { PlayerProfile.Cheat.Own(hero, on); if (!on && PlayerProfile.Owned(hero)) Said("One hero has to stay"); }),
                    B("LV -", () => PlayerProfile.Cheat.SetLevel(hero, PlayerProfile.Level(hero) - 1)),
                    B("LV +", () => PlayerProfile.Cheat.SetLevel(hero, PlayerProfile.Level(hero) + 1)),
                    B("+10", () => PlayerProfile.Cheat.AddCards(hero, 10)),
                    Choice("PLAY", () => Champions.Selected == hero, () => PlayAs(hero)),
                });
            }
            Note(() => "ON / OFF = unlocked or locked.  +10 = cards.  PLAY works for locked heroes too, until the game is closed.", 2);
            Head("SKINS");
            Row(B("GIVE ME ALL SKINS", () => { PlayerProfile.Cheat.OwnAllSkins(true); Said("Heroes > a hero > SKINS"); }, Look.Green), B("TAKE ALL SKINS AWAY", () => { PlayerProfile.Cheat.OwnAllSkins(false); Redress(); }, Look.Red));
            Row(Switch("BOTS ALWAYS WEAR ONE", () => Skins.BotsAlways, on => Skins.BotsAlways = on));
            for (int i = 0; i < Champions.Count; i++)
            {
                int hero = i;
                var skins = Skins.Of(hero);
                if (skins.Length == 0) continue;
                var knobs = new List<Knob>();
                for (int s = 0; s <= skins.Length; s++)
                {
                    int skin = s;
                    knobs.Add(Choice(skin == 0 ? NameOf(hero) : skins[skin - 1].displayName.ToUpperInvariant(), () => match.player.Look == Skins.Look(hero, skin), () => PlayAs(hero, skin)));
                }
                Rows(4, knobs);
            }
            Note(() => "A tap puts the skin on, also in the middle of a match against bots.");
        }

        static void AllTo(int level)
        {
            for (int i = 0; i < Champions.Count; i++) PlayerProfile.Cheat.SetLevel(i, level);
        }

        static void AllCards(int count)
        {
            for (int i = 0; i < Champions.Count; i++) PlayerProfile.Cheat.AddCards(i, count);
        }

        void PlayAs(int hero, int skin)
        {
            var which = Skins.Get(Skins.Look(hero, skin));
            if (!PlayerProfile.SkinOwned(which)) PlayerProfile.Cheat.OwnSkin(which);
            PlayerProfile.WearSkin(hero, skin);
            PlayAs(hero);
        }

        /// <summary>The hero on the screen puts on what it wears now.</summary>
        void Redress() { if (!NetGame.Online && !Tutorial.Running) PlayAs(match.player.ChampionIndex); }

        void PlayAs(int hero)
        {
            if (Tutorial.Running) { Said("Not in the tutorial"); return; }
            Champions.AnyHero = true;
            Champions.Selected = hero;
            if (match.InMatch) { if (!NetGame.Online) match.ChangeHero(match.player, Skins.Worn(hero)); }
            else if (menu.isActiveAndEnabled)
            {
                match.player.loadout = PlayerProfile.LoadoutOf(hero);
                match.player.SetChampion(Skins.Worn(hero));
                PlayerProfile.FocusHero = hero;
            }
        }

        // ------------------------------------------------------------------ friends

        /// <summary>A party without a second phone: bots that join and leave like friends who typed the code.</summary>
        void FriendsTab()
        {
            Head("MY PARTY");
            if (Tutorial.Running || match.InMatch) { Note(() => "Go back to the main screen to change the party."); return; }
            Note(Party, NetSession.MaxTeamPlayers);
            Row(B("ADD A BOT FRIEND", AddFriend, Look.Green), B("REMOVE A BOT FRIEND", RemoveFriend, Look.Red));
            Note(() => "They stand next to you like a friend who typed your code, and a bot plays them in the match. Works without internet. One friend: duel or 2v2. Two or three: always 2v2.", 3);
        }

        string Party()
        {
            string text = "";
            foreach (var m in lobby.net.Party)
                text += (text.Length > 0 ? "\n" : "") + (m.you ? "YOU" : m.name.ToUpperInvariant()) + "   <color=#9DB4F0>" + NameOf(m.champion) + (m.host ? ", host" : "") + "</color>";
            return text.Length > 0 ? text : "You are alone.";
        }

        void AddFriend()
        {
            string no = lobby.net.AddPretendFriend();
            if (no != null) { Said(no); return; }
            Close();    // to see them arrive
            menu.ShowTab(2);
        }

        void RemoveFriend()
        {
            if (!lobby.net.RemovePretendFriend()) { Said("There is no bot friend"); return; }
            Close();
            menu.ShowTab(2);
        }

        // ------------------------------------------------------------------ progress

        void ProgressTab()
        {
            Head("TROPHIES");
            Row(B("-15", () => PlayerRank.Force(PlayerRank.Trophies - 15)), B("+15", () => PlayerRank.Set(PlayerRank.Trophies + 15)), B("+100", () => PlayerRank.Set(PlayerRank.Trophies + 100)));
            var leagues = new List<Knob>();
            for (int i = 0; i < PlayerRank.Leagues.Length; i++)
            {
                int league = i;
                leagues.Add(Choice(PlayerRank.Leagues[i].name.ToUpperInvariant(), () => PlayerRank.LeagueIndex(PlayerRank.Trophies) == league, () => PlayerRank.Force(PlayerRank.Leagues[league].from)));
            }
            Rows(3, leagues);
            Row(B("RANK REWARDS AGAIN", () => { PlayerProfile.Cheat.RoadAgain(); Said("All reached rewards can be claimed again"); }));
            Head("WIN STREAK");
            Row(Streak(0), Streak(2), Streak(3), Streak(10));
            Head("QUESTS");
            Row(B("FINISH TODAY'S", () => { PlayerProfile.Cheat.FinishQuests(false); Said("Daily quests can be claimed"); }, Look.Green), B("FINISH THE WEEK'S", () => { PlayerProfile.Cheat.FinishQuests(true); Said("Weekly quests can be claimed"); }, Look.Green));
            Row(B("NEW DAY", () => { PlayerProfile.Cheat.NewDay(); Said("New quests, shop and daily wins"); }), B("NEW WEEK", () => { PlayerProfile.Cheat.NewWeek(); Said("New weekly quests"); }));
            Head("SEASON PASS");
            Note(() => "Tier " + PlayerProfile.PassTier + " of " + PlayerProfile.PassTiers + (PlayerProfile.PremiumPass ? ", premium" : ""));
            Row(B("+1 TIER", () => PlayerProfile.Cheat.PassTiers(1)), B("ALL TIERS", () => PlayerProfile.Cheat.PassTiers(PlayerProfile.PassTiers)), B("START OVER", PlayerProfile.Cheat.PassAgain, Look.Red));
        }

        static Knob Streak(int wins) => Choice(wins.ToString(), () => PlayerRank.Streak == wins, () => PlayerRank.ForceStreak(wins));

        // ------------------------------------------------------------------ match

        void MatchTab()
        {
            if (NetGame.Online) { Note(() => "Online with friends: nothing here may change the match.", 2); return; }
            Head("SPEED");
            Row(Speed("SLOW x0.25", 0.25f), Speed("x0.5", 0.5f), Speed("NORMAL", 1f), Speed("FAST x2", 2f));
            if (Tutorial.Running) { Note(() => "The tutorial is on: its buttons are on the TUTORIAL tab."); return; }
            Head("STAYS ON UNTIL SWITCHED OFF");
            Row(Switch("I CAN'T DIE", () => _cantDie, on => _cantDie = on), Switch("ENDLESS THROWS", () => _endless, on => _endless = on));
            Row(Switch("ENEMIES STAND STILL", () => _still, on => { _still = on; if (!on) Wake(); }));

            if (!match.InMatch)
            {
                Head("DUEL AGAINST");
                var foes = new List<Knob>();
                for (int i = 0; i < Champions.Count; i++) { int hero = i; foes.Add(B(NameOf(i), () => Fight(hero, false))); }
                foes.Add(B("ANYBODY", () => Fight(-1, false), Look.Green));
                Rows(4, foes);
                Row(B("2v2 WITH BOTS", () => Fight(-1, true), Look.Green));
                var arena = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
                if (arena == null) return;
                Head("ARENA");
                var stages = new List<Knob> { Choice("RANDOM", () => arena.caption.text == "RANDOM", () => arena.Select(-1)) };
                for (int i = 0; i < arena.stages.Length; i++) { int stage = i; stages.Add(Choice(arena.stages[i].title.ToUpperInvariant(), () => arena.caption.text == arena.stages[stage].title, () => arena.Select(stage))); }
                Rows(3, stages);
                Head("EVENT TIMER");
                Note(() => GameEvent.Name + (GameEvent.Open ? " is open, ends in " : " is closed, opens in ") + GameEvent.Clock);
                Row(Event("REAL TIME", GameEvent.Test.Calendar), Event("OPEN", GameEvent.Test.Open), Event("1 MINUTE LEFT", GameEvent.Test.LastMinute), Event("CLOSED", GameEvent.Test.Closed));
                Row(B("SHOW IT AS NEW AGAIN", () => { GameEvent.Unsee(); Said("The NEW tag and the tips are back"); }));
                return;
            }

            Head("END IT");
            Row(B("WIN", () => { Close(); match.DecideNow(true); }, Look.Green), B("LOSE", () => { Close(); match.DecideNow(false); }, Look.Red));
            Row(B("K.O. HIM", () => Knock(match.enemy, match.player)), B("K.O. ME", () => Knock(match.player, match.enemy)));
            Head("ME");
            Row(B("FULL HEALTH", () => match.player.SetNetworkHealth(match.player.maxHealth)), B("ULTI READY", Ulti, Look.Purple));
            var mine = new List<Knob>();
            for (int i = 0; i < Champions.Count; i++) { int hero = i; mine.Add(Choice(NameOf(i), () => match.player.ChampionIndex == hero, () => PlayAs(hero))); }
            Rows(4, mine);
            Head("BONUS FOR ME");
            var bonuses = new List<Knob>();
            foreach (BonusType type in System.Enum.GetValues(typeof(BonusType)))
            {
                var bonus = type;
                bonuses.Add(B(() => Bonus.Label(bonus, match.player.Champion).ToUpperInvariant(), () => { match.player.ApplyBonus(bonus); Said(Bonus.Label(bonus, match.player.Champion)); }));
            }
            Rows(4, bonuses);
            Head("DROP");
            Row(B("BOX ON MY SIDE", () => Drop(Team.Player)), B("BOX ON HIS SIDE", () => Drop(Team.Enemy)), B("MAP HAZARD", () => { match.director.SpawnTrapWave(2); Close(); }));
            Head("THE ENEMY PLAYS");
            var his = new List<Knob>();
            for (int i = 0; i < Champions.Count; i++) { int hero = i; his.Add(Choice(NameOf(i), () => match.enemy.ChampionIndex == hero, () => match.ChangeHero(match.enemy, hero))); }
            Rows(4, his);
            if (match.enemyAI == null) return;
            Head("WHO HE IS");
            var bot = match.enemyAI;
            Note(() => bot.Character + ", skill " + Mathf.RoundToInt(bot.Skill * 100f) + "%, hero level " + match.enemy.powerLevel + ".  Your rank asks for " + Mathf.RoundToInt(PlayerRank.BotSkill * 100f) + "%.");
            var styles = new List<Knob>();
            foreach (BotStyle style in System.Enum.GetValues(typeof(BotStyle))) { var s = style; styles.Add(Choice(s.ToString().ToUpperInvariant(), () => bot.Character == s, () => bot.Become(bot.Skill, s))); }
            Rows(3, styles);
            var skills = new List<Knob>();
            foreach (int percent in new[] { 5, 25, 50, 75, 95 }) { float skill = percent * 0.01f; skills.Add(Choice(percent + "%", () => Mathf.Abs(bot.Skill - skill) < 0.01f, () => bot.Become(skill, bot.Character))); }
            Rows(5, skills);
        }

        Knob Event(string text, GameEvent.Test what) => Choice(text, () => GameEvent.Pretend == what, () => { GameEvent.SetPretend(what); menu.ShowTab(2); });

        Knob Speed(string text, float speed) => Choice(text, () => Mathf.Approximately(_speed, speed), () => _speed = speed);

        void Fight(int hero, bool teams)
        {
            Close();
            menu.ShowTab(2);
            lobby.PlayAgainst(hero, teams);
        }

        void Knock(Fighter who, Fighter by)
        {
            Close();
            _cantDie &= who != match.player;
            if (who.IsAlive) who.TakeHit(9999f, Arena.Forward(by.team), by);
        }

        void Ulti()
        {
            match.player.ultiUnlocked = true;
            match.player.AddUltiCharge(9999f);
        }

        void Drop(Team side)
        {
            match.director.SpawnBox(side, match.director.PickBonus(side));
            Close();
        }

        void KeepCheats()
        {
            if (!match.InMatch || !match.MatchLive || Tutorial.Running || NetGame.Online) return;
            var me = match.player;
            if (_cantDie && me.IsAlive) me.SetNetworkHealth(me.maxHealth);
            if (_endless && me.IsAlive) me.SetNetworkAmmo(me.maxAmmo);
            if (!_still) return;
            foreach (var f in Fighter.All)
            {
                if (f.team != Team.Enemy || !f.TryGetComponent<EnemyAI>(out var bot) || !bot.enabled) continue;
                bot.enabled = false;
                f.MoveInput = Vector2.zero;
                f.AimOverride = null;
            }
        }

        /// <summary>The enemy bots go on where they stopped.</summary>
        void Wake()
        {
            if (match.Mode != MatchMode.Bot && match.Mode != MatchMode.TeamBots) return;
            foreach (var f in Fighter.All)
                if (f.team == Team.Enemy && f.TryGetComponent<EnemyAI>(out var bot)) bot.enabled = true;
        }

        // ------------------------------------------------------------------ system

        void SystemTab()
        {
            Head("MY PROGRESS");
            Note(() => PlayerProfile.Cheat.HasAside ? "You play as a new player. Your own progress is kept." : "NEW PLAYER starts from nothing with the tutorial and keeps your progress.", 2);
            Row(B("NEW PLAYER", NewPlayer, Look.Green, true), B("BACK TO MY PROGRESS", BackToMine, Look.Yellow));
            Row(B("DELETE EVERYTHING", DeleteAll, Look.Red, true));
            Head("SHOW");
            Row(Switch("FRAMES PER SECOND", () => _fps, on => _fps = on), Switch("VIBRATION", () => Haptics.Enabled, on => Haptics.Enabled = on));
            Row(B("HIDE THIS BUTTON UNTIL THE NEXT START", () => { _hidden = true; Close(); }, Look.Gray));
            Head("ABOUT");
            Note(() => Application.productName + " " + Application.version + (Debug.isDebugBuild ? ", development build" : "") + Kind + ", Unity " + Application.unityVersion
                + "\n" + SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem
                + "\n" + Screen.width + " x " + Screen.height + ", quality " + QualitySettings.names[QualitySettings.GetQualityLevel()] + ", " + _frames + " fps", 3);
        }

        void NewPlayer()
        {
            PlayerProfile.Cheat.PutAside();
            Champions.AnyHero = false;
            PlayTutorial(Tutorial.Step.Pick);
        }

        void BackToMine()
        {
            if (!PlayerProfile.Cheat.HasAside) { Said("Nothing was put aside"); return; }
            Close();
            Live(t => t.Stop());
            PlayerProfile.Cheat.BringBack();
            Champions.AnyHero = false;
            lobby.ShowMenu(null);
        }

        void DeleteAll()
        {
            PlayerProfile.Cheat.Wipe();
            Champions.AnyHero = false;
            PlayTutorial(Tutorial.Step.Pick);
        }

        void CountFrames()
        {
            _counted++;
            if (Time.unscaledTime < _countUntil) return;
            float seconds = 1f + Time.unscaledTime - _countUntil;
            _frames = Mathf.RoundToInt(_counted / Mathf.Max(0.01f, seconds));
            _counted = 0;
            _countUntil = Time.unscaledTime + 1f;
        }
    }
}
