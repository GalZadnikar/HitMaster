using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Test helper driven by command-line arguments (does nothing without them), e.g. for a desktop build:
    ///   -hmhost              host straight away
    ///   -hmjoin [address]    join (the address, or the first game found on the network)
    ///   -hmbot               the local player is played by the bot (hands-free testing)
    ///   -hmquit 90           quit after 90 seconds
    ///   -hmshots folder      save a screenshot every 3 seconds into that folder
    /// Every 2 seconds it logs a status line starting with [NetTest].
    /// </summary>
    public class NetTestDriver : MonoBehaviour
    {
        public LobbyMenu lobby;
        public NetSession net;
        public MatchManager match;
        public Fighter player;

        bool _host, _join, _bot;
        string _address, _shots;
        float _quitAt = -1f, _nextShot, _nextLog;
        int _shotIndex;

        void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : null;
                switch (args[i])
                {
                    case "-hmhost": _host = true; break;
                    case "-hmjoin": _join = true; _address = next; break;
                    case "-hmbot": _bot = true; break;
                    case "-hmquit": if (next != null && float.TryParse(next, out float q)) _quitAt = q; break;
                    case "-hmshots": _shots = next; break;
                }
            }
            if (!_host && !_join && !_bot && _quitAt < 0f && _shots == null)
            {
                enabled = false;
                return;
            }
            Application.runInBackground = true;
            if (_shots != null) Directory.CreateDirectory(_shots);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (_host)
            {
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
            if (_bot && match.InMatch) KeepBotDriving();

            if (_shots != null && now >= _nextShot)
            {
                _nextShot = now + 3f;
                ScreenCapture.CaptureScreenshot(Path.Combine(_shots, "shot_" + (_shotIndex++).ToString("000") + ".png"));
            }

            if (now >= _nextLog)
            {
                _nextLog = now + 2f;
                var enemy = match.enemy;
                Debug.Log("[NetTest] t=" + now.ToString("F1") + " mode=" + match.Mode + " round=" + match.RoundId + " live=" + match.RoundLive +
                          " score=" + match.PlayerScore + ":" + match.EnemyScore +
                          " me hp=" + player.Health.ToString("F0") + " pos=" + Fmt(player.transform.position) +
                          " them hp=" + enemy.Health.ToString("F0") + " pos=" + Fmt(enemy.transform.position) + " remote=" + enemy.isRemote +
                          " projectiles=" + Projectile.Active.Count + " traps=" + Trap.All.Count + " boxes=" + BonusBox.All.Count +
                          " online=" + NetGame.Online);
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

        static string Fmt(Vector3 v) => "(" + v.x.ToString("F1") + "," + v.z.ToString("F1") + ")";
    }
}
