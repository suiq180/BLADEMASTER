// 보완목록 CD-2: 원격 조작 HTTP 서버(스태미나 회복 등)는 개발용 — 배포 빌드에 들어가지 않게 에디터에서만 컴파일.
#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;

public sealed class RemoteCommandServer : MonoBehaviour
{
    [Header("HTTP Server")]
    [Tooltip("Bind address. Use 127.0.0.1 for local-only.")]
    public string bindAddress = "127.0.0.1";

    [Tooltip("Listening port.")]
    public int port = 8787;

    [Tooltip("Optional shared secret. If set, requests must include matching sharedSecret.")]
    public string sharedSecret = "";

    [Header("Command Targeting")]
    [Tooltip("If set, commands will first try to find Player by this tag.")]
    public string playerTag = "Player";

    private HttpListener _listener;
    private Thread _thread;
    private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
    private volatile bool _running;

    void OnEnable()
    {
        StartServer();
    }

    void OnDisable()
    {
        StopServer();
    }

    void Update()
    {
        while (_mainThreadQueue.TryDequeue(out var a))
        {
            try { a(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }

    public void StartServer()
    {
        if (_running) return;

        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://{bindAddress}:{port}/");
        _listener.Start();
        _running = true;

        _thread = new Thread(ListenerLoop) { IsBackground = true, Name = "RemoteCommandServer" };
        _thread.Start();

        Debug.Log($"[RemoteCommandServer] Listening on http://{bindAddress}:{port}/command");
    }

    public void StopServer()
    {
        _running = false;

        try { _listener?.Stop(); } catch { }
        try { _listener?.Close(); } catch { }
        _listener = null;

        try { _thread?.Join(250); } catch { }
        _thread = null;
    }

    private void ListenerLoop()
    {
        while (_running)
        {
            HttpListenerContext ctx = null;
            try
            {
                ctx = _listener.GetContext();
                HandleRequest(ctx);
            }
            catch (HttpListenerException)
            {
                // listener stopped
            }
            catch (ObjectDisposedException)
            {
                // listener disposed
            }
            catch (Exception e)
            {
                if (ctx != null) TryWriteJson(ctx.Response, 500, new Response { ok = false, error = e.Message });
            }
        }
    }

    private void HandleRequest(HttpListenerContext ctx)
    {
        if (ctx.Request.HttpMethod != "POST")
        {
            TryWriteJson(ctx.Response, 405, new Response { ok = false, error = "POST only" });
            return;
        }

        if (ctx.Request.Url == null || ctx.Request.Url.AbsolutePath != "/command")
        {
            TryWriteJson(ctx.Response, 404, new Response { ok = false, error = "Not found" });
            return;
        }

        string body;
        using (var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding))
        {
            body = sr.ReadToEnd();
        }

        Request req;
        try
        {
            req = JsonUtility.FromJson<Request>(body);
        }
        catch
        {
            TryWriteJson(ctx.Response, 400, new Response { ok = false, error = "Invalid JSON" });
            return;
        }

        if (!string.IsNullOrEmpty(sharedSecret))
        {
            if (req == null || req.sharedSecret != sharedSecret)
            {
                TryWriteJson(ctx.Response, 401, new Response { ok = false, error = "Unauthorized" });
                return;
            }
        }

        if (req == null || string.IsNullOrWhiteSpace(req.command))
        {
            TryWriteJson(ctx.Response, 400, new Response { ok = false, error = "Missing command" });
            return;
        }

        // Run on main thread and synchronously reply.
        string result = null;
        string error = null;
        using (var done = new ManualResetEvent(false))
        {
            _mainThreadQueue.Enqueue(() =>
            {
                try { result = ExecuteCommand(req.command.Trim()); }
                catch (Exception e) { error = e.Message; }
                finally { done.Set(); }
            });

            done.WaitOne(TimeSpan.FromSeconds(2));
        }

        if (error != null)
        {
            TryWriteJson(ctx.Response, 500, new Response { ok = false, error = error });
            return;
        }

        TryWriteJson(ctx.Response, 200, new Response { ok = true, result = result ?? "" });
    }

    private string ExecuteCommand(string cmd)
    {
        // Commands:
        // ping
        // help
        // set <field> <value>
        // stamina refill
        // heal full

        var parts = cmd.Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "";

        var verb = parts[0].ToLowerInvariant();
        if (verb == "ping") return "pong";
        if (verb == "help")
        {
            return "Commands: ping | help | set <field> <value> | stamina refill | heal full";
        }

        var pc = FindPlayerController();
        if (pc == null) return "PlayerController not found";

        if (verb == "set" && parts.Length == 3)
        {
            var field = parts[1];
            var value = parts[2];
            return SetPlayerField(pc, field, value);
        }

        if (verb == "stamina" && parts.Length >= 2 && parts[1].ToLowerInvariant() == "refill")
        {
            pc.SendMessage("RefillStamina", SendMessageOptions.DontRequireReceiver);
            return "stamina refilled (if supported)";
        }

        if (verb == "heal" && parts.Length >= 2 && parts[1].ToLowerInvariant() == "full")
        {
            pc.HealToFull();
            return "healed to full";
        }

        return "Unknown command. Try: help";
    }

    private PlayerController FindPlayerController()
    {
        if (!string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go != null)
            {
                var pc = go.GetComponent<PlayerController>();
                if (pc != null) return pc;
            }
        }

        return FindAnyObjectByType<PlayerController>();
    }

    private static string SetPlayerField(PlayerController pc, string fieldName, string value)
    {
        var t = pc.GetType();
        var f = t.GetField(fieldName);
        if (f == null) return $"No public field '{fieldName}' on PlayerController";

        object converted;
        try
        {
            converted = ConvertTo(value, f.FieldType);
        }
        catch (Exception e)
        {
            return $"Convert failed: {e.Message}";
        }

        f.SetValue(pc, converted);
        return $"set {fieldName} = {converted}";
    }

    private static object ConvertTo(string s, Type type)
    {
        if (type == typeof(string)) return s;
        if (type == typeof(int)) return int.Parse(s);
        if (type == typeof(float)) return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        if (type == typeof(bool)) return bool.Parse(s);
        if (type == typeof(KeyCode)) return (KeyCode)Enum.Parse(typeof(KeyCode), s, true);
        throw new NotSupportedException($"Type not supported: {type.Name}");
    }

    private static void TryWriteJson(HttpListenerResponse res, int status, Response payload)
    {
        try
        {
            var json = JsonUtility.ToJson(payload);
            var bytes = Encoding.UTF8.GetBytes(json);
            res.StatusCode = status;
            res.ContentType = "application/json";
            res.ContentEncoding = Encoding.UTF8;
            res.ContentLength64 = bytes.Length;
            using (var os = res.OutputStream)
            {
                os.Write(bytes, 0, bytes.Length);
            }
        }
        catch
        {
            // ignore
        }
    }

    [Serializable]
    private sealed class Request
    {
        public string command;
        public string sharedSecret;
    }

    [Serializable]
    private sealed class Response
    {
        public bool ok;
        public string result;
        public string error;
    }
}
#endif
