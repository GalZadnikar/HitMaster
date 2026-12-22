using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Test helper driven by command-line arguments (does nothing without them), e.g. for a desktop build.
    /// In the web build the same flags come from the page address: index.html?hmhost&amp;hmbot or ?hmjoin=K7QX2P&amp;hmbot
    /// (see WebPlatform.UrlArgs). From editor code: RunCommands("-hmjoin", "K7QX2P", "-hmbot").
    ///   -hmhost              host straight away
    ///   -hmonline            host online (Relay join code) instead of on the Wi-Fi (always online in a browser)
    ///   -hmjoin [address]    join (the address, or the first game found on the network)
    ///   -hmbot               the local player is played by the bot (hands-free testing)
    ///   -hmchamp 2           start as that champion (roster index)
    ///   -hmcycle             come back as the next champion after every K.O.
    ///   -hmrematch           press PLAY AGAIN a few seconds after every result screen
    ///   -hmquit 90           quit after 90 seconds
    ///   -hmshots folder      save a screenshot every 3 seconds into that folder
    ///   -hmteams             host a 2v2 waiting room instead of a 1v1
    ///   -hmstart 3           2v2 host: press START once that many players are in
    /// Every 2 seconds it logs a status line starting with [NetTest].
    /// </summary>
    public class NetTestDriver : MonoBehaviour
    {
        public LobbyMenu lobby;
        public NetSession net;
        public MatchManager match;
        public Fighter player;

        bool _host, _join, _bot, _cycle, _rematch, _teams, _online;
        int _startAt;
        string _address, _shots;
        float _quitAt = -1f, _nextShot, _nextLog, _endedAt = -1f;
        int _shotIndex;

        static System.Collections.Generic.List<string> Arguments()
        {
            var all = new System.Collections.Generic.List<string>(Environment.GetCommandLineArgs());
            all.AddRange(WebPlatform.UrlArgs());
            return all;
        }

        /// <summary>The game was started with test flags: straight to the menu, no tutorial.</summary>
        public static bool Asked => Arguments().Exists(a => a.StartsWith("-hm"));

        void Start()
        {
            if (!RunCommands(Arguments().ToArray())) enabled = false;
        }

        /// <summary>Starts the test from these flags (same as the command line). False when none of them is a test flag.</summary>
        public bool RunCommands(params string[] args)
        {
            bool any = false;
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : null;
                switch (args[i])
                {
                    case "-hmhost": _host = any = true; break;
                    case "-hmonline": _online = any = true; break;
                    case "-hmjoin": _join = any = true; _address = next; break;
                    case "-hmbot": _bot = any = true; break;
                    case "-hmcycle": _cycle = any = true; break;
                    case "-hmrematch": _rematch = any = true; break;
                    case "-hmchamp": if (next != null && int.TryParse(next, out int c)) { Champions.AnyHero = true; Champions.Selected = c; any = true; } break;
                    case "-hmquit": if (next != null && float.TryParse(next, out float q)) { _quitAt = q; any = true; } break;
                    case "-hmshots": _shots = next; any = true; break;
                    case "-hmteams": _teams = any = true; break;
                    case "-hmstart": if (next != null && int.TryParse(next, out int st)) { _startAt = st; any = true; } break;
                }
            }
            if (!any) return false;
            enabled = true;
            Application.runInBackground = true;
            if (_shots != null) Directory.CreateDirectory(_shots);
            if (_cycle) match.respawnChampionOverride = f => (f.ChampionIndex + 1) % Mathf.Max(1, Champions.Count);
            StartCoroutine(Run());
            return true;
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (_host)
            {
                if (_teams) lobby.SetTeams(true);
                if (_online) LobbyMenu.HostOnlinePreferred = true;
                lobby.HostGame();
            }
            else if (_join)
            {
                lobby.OpenJoin();
                if (!string.IsNullOrEmpty(_address))
                {
                    lobby.JoinAddress(_address);
                }
                else
                {
                    float until = Time.unscaledTime + 15f;
                    while (net.discovery.Found.Count == 0 && Time.unscaledTime < until) yield return null;
                    Debug.Log("[NetTest] discovery found " + net.discovery.Found.Count + " game(s)" +
                              (net.discovery.Found.Count > 0 ? " first=" + net.discovery.Found[0].address : ""));
                    if (net.discovery.Found.Count > 0) lobby.JoinAddress(net.discovery.Found[0].address);
                }
            }
            else if (_bot)
            {
                lobby.PlayBot();
            }
        }

        void Update()
        {
            float now = Time.unscaledTime;
            if (_bot && match.InMatch && match.MatchLive) KeepBotDriving();
            if (_startAt > 0 && net.CanStart && net.LobbyCount >= _startAt)
            {
                Debug.Log("[NetTest] START with " + net.LobbyCount + " players");
                _startAt = 0;
                lobby.StartTeamMatch();
            }

            if (_rematch && match.InMatch)
            {
                if (match.MatchLive || match.Starting) _endedAt = -1f;
                else if (_endedAt < 0f) _endedAt = now;
                else if (now - _endedAt > 5f)
                {
                    _endedAt = -1f;
                    Debug.Log("[NetTest] play again");
                    lobby.PlayAgain();
                }
            }

            if (_shots != null && now >= _nextShot)
            {
                _nextShot = now + 3f;
                ScreenCapture.CaptureScreenshot(Path.Combine(_shots, "shot_" + (_shotIndex++).ToString("000") + ".png"));
            }

            if (now >= _nextLog)
            {
                _nextLog = now + 2f;
                var enemy = match.enemy;
                Debug.Log("[NetTest] t=" + now.ToString("F1") + " mode=" + match.Mode + " live=" + match.MatchLive +
                          " score=" + match.PlayerScore + ":" + match.EnemyScore +
                          " me " + Name(player) + " hp=" + player.Health.ToString("F0") + " pos=" + Fmt(player.transform.position) +
                          " them " + Name(enemy) + " hp=" + enemy.Health.ToString("F0") + " pos=" + Fmt(enemy.transform.position) + " remote=" + enemy.isRemote +
                          " projectiles=" + Projectile.Active.Count + " fire=" + FirePatch.All.Count + " traps=" + Trap.All.Count + " boxes=" + BonusBox.All.Count +
                          " online=" + NetGame.Online +
                          (match.stats != null ? " dmg=" + match.stats.player.damage.ToString("F0") + "/" + match.stats.enemy.damage.ToString("F0") : "") +
                          " teams=" + match.Teams + " lobby=" + (net.InLobby ? net.LobbyCount.ToString() : "-") + " seats: " + net.DebugSeats());
            }

            if (_quitAt > 0f && now >= _quitAt)
            {
                _quitAt = -1f;
                Debug.Log("[NetTest] quitting");
                net.Leave();
                Application.Quit();
            }
        }

        void KeepBotDriving()
        {
            var pc = player.GetComponent<PlayerController>();
            if (pc != null && pc.enabled) pc.enabled = false;
            var ai = player.GetComponent<EnemyAI>();
            if (ai == null)
            {
                ai = player.gameObject.AddComponent<EnemyAI>();
                ai.fighter = player;
            }
            if (!ai.enabled) ai.enabled = true;
        }

        static string Name(Fighter f) => f.Champion != null ? f.Champion.displayName : "-";
        static string Fmt(Vector3 v) => "(" + v.x.ToString("F1") + "," + v.z.ToString("F1") + ")";
    }
}
