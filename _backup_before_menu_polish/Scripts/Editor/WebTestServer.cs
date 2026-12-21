using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Tiny web server inside the editor for testing the web build: serves Builds/WebGL on http://localhost:8090/
    /// (and on this computer's Wi-Fi address when "Phones on this Wi-Fi" is on), and collects the performance lines a
    /// page sends with ?hmreport into Logs/web-test-reports.txt (shown in the Web Build and Check window).
    /// Keeps running across script reloads and Play mode; stops when the editor closes.
    /// </summary>
    [InitializeOnLoad]
    public static class WebTestServer
    {
        public const int Port = 8090;
        const string KeyRunning = "HitMasterWeb.ServerRunning";
        const string KeyLan = "HitMasterWeb.ServerLan";

        static HttpListener _listener;
        static Thread _thread;
        static string _root;
        static string _reports;
        static readonly object ReportLock = new object();

        public static bool Running => _listener != null && _listener.IsListening;
        public static bool Lan { get => EditorPrefs.GetBool(KeyLan, false); set => EditorPrefs.SetBool(KeyLan, value); }
        public static string LocalUrl => "http://localhost:" + Port + "/";

        static WebTestServer()
        {
            AssemblyReloadEvents.beforeAssemblyReload += StopQuietly;
            EditorApplication.quitting += Stop;
            if (SessionState.GetBool(KeyRunning, false)) Start(Lan); // back up after a script reload or entering Play mode
        }

        public static bool Start(bool lan)
        {
            StopQuietly();
            string project = Path.GetDirectoryName(Application.dataPath);
            _root = Path.GetFullPath(HitMasterWebTool.BuildDir) + Path.DirectorySeparatorChar;
            _reports = Path.Combine(project, "Logs", "web-test-reports.txt");
            try
            {
                _listener = new HttpListener();
                if (lan) _listener.Prefixes.Add("http://*:" + Port + "/");
                else
                {
                    _listener.Prefixes.Add("http://localhost:" + Port + "/");
                    _listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
                }
                _listener.Start();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WebTestServer] couldn't start on port " + Port + ": " + e.Message);
                _listener = null;
                SessionState.SetBool(KeyRunning, false);
                return false;
            }
            var listener = _listener;
            _thread = new Thread(() => Loop(listener)) { IsBackground = true, Name = "HitMaster web test server" };
            _thread.Start();
            SessionState.SetBool(KeyRunning, true);
            Debug.Log("[WebTestServer] serving " + _root + " on " + LocalUrl + (lan ? " and " + string.Join(", ", LanUrls()) : ""));
            return true;
        }

        public static void Stop()
        {
            StopQuietly();
            SessionState.SetBool(KeyRunning, false);
        }

        static void StopQuietly()
        {
            var l = _listener;
            _listener = null;
            if (l == null) return;
            try { l.Stop(); l.Close(); } catch (Exception) { }
        }

        static void Loop(HttpListener listener)
        {
            while (listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = listener.GetContext(); }
                catch (Exception) { return; }
                ThreadPool.QueueUserWorkItem(_ => Serve(ctx));
            }
        }

        static void Serve(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            try
            {
                string path = Uri.UnescapeDataString(req.Url.AbsolutePath);
                if (req.HttpMethod == "POST" && path.EndsWith("/hm-report"))
                {
                    string body;
                    using (var reader = new StreamReader(req.InputStream, Encoding.UTF8)) body = reader.ReadToEnd();
                    if (body.Length > 2000) body = body.Substring(0, 2000);
                    string agent = req.UserAgent ?? "";
                    string line = DateTime.Now.ToString("HH:mm:ss") + " " + req.RemoteEndPoint.Address + " " + Device(agent) + " " + body.Replace('\n', ' ');
                    lock (ReportLock) File.AppendAllText(_reports, line + "\n");
                    Reply(res, 200, "text/plain", Encoding.UTF8.GetBytes("ok"));
                    return;
                }
                if (path.EndsWith("/")) path += "index.html";
                string file = Path.GetFullPath(Path.Combine(_root, path.TrimStart('/')));
                if (!file.StartsWith(_root, StringComparison.Ordinal) || !File.Exists(file))
                {
                    Reply(res, 404, "text/plain", Encoding.UTF8.GetBytes("not found: " + path));
                    return;
                }
                var modified = File.GetLastWriteTimeUtc(file);
                string since = req.Headers["If-Modified-Since"];
                if (since != null && DateTime.TryParse(since, out DateTime sinceTime) && sinceTime.ToUniversalTime() >= modified.AddSeconds(-1))
                {
                    res.StatusCode = 304;
                    res.Close();
                    return;
                }
                res.AddHeader("Last-Modified", modified.ToString("R"));
                res.AddHeader("Cache-Control", "no-cache");
                Reply(res, 200, ContentType(file), File.ReadAllBytes(file));
            }
            catch (Exception e)
            {
                try { Reply(res, 500, "text/plain", Encoding.UTF8.GetBytes(e.Message)); } catch (Exception) { }
            }
        }

        static void Reply(HttpListenerResponse res, int status, string type, byte[] body)
        {
            res.StatusCode = status;
            res.ContentType = type;
            res.ContentLength64 = body.Length;
            res.OutputStream.Write(body, 0, body.Length);
            res.OutputStream.Close();
        }

        static string ContentType(string file)
        {
            string name = file.ToLowerInvariant();
            if (name.EndsWith(".unityweb") || name.EndsWith(".data")) return "application/octet-stream";
            if (name.EndsWith(".html")) return "text/html; charset=utf-8";
            if (name.EndsWith(".js")) return "application/javascript";
            if (name.EndsWith(".css")) return "text/css";
            if (name.EndsWith(".wasm")) return "application/wasm";
            if (name.EndsWith(".json")) return "application/json";
            if (name.EndsWith(".png")) return "image/png";
            if (name.EndsWith(".ico")) return "image/x-icon";
            if (name.EndsWith(".md") || name.EndsWith(".txt")) return "text/plain; charset=utf-8";
            return "application/octet-stream";
        }

        static string Device(string agent)
        {
            if (agent.Contains("iPhone")) return "[iPhone]";
            if (agent.Contains("iPad")) return "[iPad]";
            if (agent.Contains("Android")) return "[Android]";
            if (agent.Contains("Macintosh")) return "[Mac]";
            if (agent.Contains("Windows")) return "[Windows]";
            return "[browser]";
        }

        /// <summary>Addresses a phone on the same Wi-Fi can open (only while "Phones on this Wi-Fi" is on).</summary>
        public static List<string> LanUrls()
        {
            var list = new List<string>();
            if (!Lan) return list;
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var a in ni.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                            list.Add("http://" + a.Address + ":" + Port + "/");
                }
            }
            catch (Exception) { }
            return list;
        }

        /// <summary>The last lines pages sent back (performance results), oldest first.</summary>
        public static List<string> RecentReports(int count)
        {
            var list = new List<string>();
            string file = _reports ?? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "web-test-reports.txt");
            try
            {
                if (!File.Exists(file)) return list;
                string[] lines;
                lock (ReportLock) lines = File.ReadAllLines(file);
                for (int i = Math.Max(0, lines.Length - count); i < lines.Length; i++) list.Add(lines[i]);
            }
            catch (Exception) { }
            return list;
        }
    }
}
