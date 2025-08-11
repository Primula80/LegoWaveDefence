// Assets/Packages/com.yourco.ai-automation/Editor/AiAutomationServer.cs
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Compilation; // <— reload/compile hooks

[InitializeOnLoad]
public static class AiAutomationServer
{
    // CONFIG
    private const string k_Prefix127 = "http://127.0.0.1:17890/";
    private const string k_PrefixLocalhost = "http://localhost:17890/";
    private const string k_HeaderToken = "X-AI-Token";
    private static readonly string k_Token =
        Environment.GetEnvironmentVariable("AI_AUTOMATION_TOKEN") ?? "CHANGE_ME";

    // AI shared folder (project root / AI)
    private static readonly string k_ProjectRoot = Directory.GetCurrentDirectory().Replace('\\', '/');
    private static readonly string k_AIDir = Path.Combine(k_ProjectRoot, "AI").Replace('\\', '/');
    private static readonly string k_MemDir = Path.Combine(k_AIDir, "memory").Replace('\\', '/');
    private static readonly string k_ArtDir = Path.Combine(k_MemDir, "artifacts").Replace('\\', '/');

    // runtime state
    static HttpListener _listener;
    static Thread _thread;
    static volatile bool _stop;
    static volatile bool _starting;
    static volatile bool _busyCompilation; // <— gate requests during compile/reload

    [Serializable] class IdReq { public int id; public string type; public string path; public string menu; }
    [Serializable] class HasGoReq { public string path; public string name; }

    static AiAutomationServer()
    {
        Directory.CreateDirectory(k_ArtDir);

        // Start on domain load
        EditorApplication.delayCall += Start;
        EditorApplication.quitting += Stop;

        // Compilation + domain reload awareness
        CompilationPipeline.compilationStarted += _ => { _busyCompilation = true; };
        CompilationPipeline.compilationFinished += _ => { _busyCompilation = false; };

        AssemblyReloadEvents.beforeAssemblyReload += () =>
        {
            _busyCompilation = true;
            Stop();
        };
        AssemblyReloadEvents.afterAssemblyReload += () =>
        {
            _busyCompilation = false;
            // delay a tick so the editor is stable
            EditorApplication.delayCall += Start;
        };
    }


    [MenuItem("AI Automation/Toggle Server")]
    static void Toggle()
    {
        if (_listener == null) Start();
        else Stop();
    }

    static void Start()
    {
        if (_starting) return;
        if (_listener != null) return;

        _starting = true;
        try
        {
            Debug.Log("AI_AUTOMATION_TOKEN=" + (Environment.GetEnvironmentVariable("AI_AUTOMATION_TOKEN") ?? "<not set>"));

            _stop = false;
            _listener = new HttpListener();
            _listener.Prefixes.Add(k_Prefix127);
            _listener.Prefixes.Add(k_PrefixLocalhost);

            // Port may still be in TIME_WAIT after reload — retry a few times
            const int maxAttempts = 5;
            int attempt = 0;
            while (true)
            {
                try
                {
                    _listener.Start();
                    break;
                }
                catch (HttpListenerException e)
                {
                    attempt++;
                    if (attempt >= maxAttempts)
                    {
                        Debug.LogError($"[AI Server] Start failed after {attempt} attempts: {e.Message}");
                        throw;
                    }
                    Debug.LogWarning($"[AI Server] Start failed (attempt {attempt}): {e.Message}. Retrying…");
                    Thread.Sleep(200 + attempt * 200);
                }
            }

            _thread = new Thread(Loop) { IsBackground = true, Name = "AiAutomationServer" };
            _thread.Start();

            Debug.Log($"[AI Server] Listening at {k_Prefix127} (and {k_PrefixLocalhost})");
        }
        catch (Exception e)
        {
            Debug.LogError($"[AI Server] Start failed: {e}");
            Stop();
        }
        finally
        {
            _starting = false;
        }
    }

    static string Sanitize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s
            .Replace("\\", "\\\\")   // escape backslashes first
            .Replace("\"", "\\\"")   // quotes
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t");
    }

    static void Stop()
    {
        try { _stop = true; _listener?.Stop(); _listener?.Close(); } catch { }
        _listener = null;
        try { _thread?.Join(500); } catch { }
        _thread = null;
        Debug.Log("[AI Server] Stopped");
    }

    static void Loop()
    {
        while (!_stop && _listener != null && _listener.IsListening)
        {
            HttpListenerContext ctx = null;
            try
            {
                ctx = _listener.GetContext();

                // Fast-path routes handled on the background thread (no Unity API)
                var route = ctx.Request?.Url?.AbsolutePath?.Trim('/')?.ToLowerInvariant() ?? "";

                if (route == "ping" || route == "health")
                {
                    // Keep health lightweight and available even during reloads.
                    Write(ctx, 200, "{\"status\":\"ok\",\"data\":{\"alive\":true}}");
                    continue;
                }

                // For everything else, hop to main thread
                var captured = ctx;
                EditorApplication.delayCall += () => Handle(captured);
            }
            catch (ObjectDisposedException) { break; }
            catch (HttpListenerException) { break; }
            catch (Exception ex)
            {
                if (ctx != null) { try { Write(ctx, 500, JsonErr(ex.Message)); } catch { } }
            }
        }
    }

    static void Handle(HttpListenerContext ctx)
    {
        try
        {
            // If editor is compiling/updating (or we’re crossing a reload), return a consistent 503
            if (_busyCompilation || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Write(ctx, 503, JsonErr("busy: compiling/reloading"));
                return;
            }

            // Token check (allow health/ping without token — already fast-pathed)
            if (ctx.Request.Headers[k_HeaderToken] != k_Token)
            {
                Write(ctx, 401, JsonErr("unauthorized"));
                return;
            }

            var route = ctx.Request.Url.AbsolutePath.Trim('/').ToLowerInvariant();
            string body = "";
            using (var reader = new StreamReader(
                       ctx.Request.InputStream,
                       ctx.Request.ContentEncoding ?? Encoding.UTF8,
                       detectEncodingFromByteOrderMarks: true,
                       bufferSize: 8192,
                       leaveOpen: false))
            {
                body = reader.ReadToEnd();
            }

            string res;
            switch (route)
            {
                // Core editor ops
                case "open_scene": res = OpenScene(body); break;
                case "save_scene": res = SaveScene(); break;
                case "create_game_object": res = CreateGameObject(body); break;
                case "ensure_game_object": res = EnsureGameObject(body); break;
                case "has_game_object": res = HasGameObject(body); break;
                case "has_component": res = HasComponent(body); break;
                case "add_component": res = AddComponent(body); break;
                case "list_components": res = ListComponents(body); break;
                case "resolve_path": res = ResolvePath(body); break;
                case "add_component_id": res = AddComponentById(body); break;
                case "list_components_id": res = ListComponentsById(body); break;
                case "add_component_menu": res = AddComponentViaMenu(body); break;
                case "set_property": res = SetProperty(body); break;
                case "set_transform": res = SetTransform(body); break;
                case "create_prefab": res = CreatePrefab(body); break;
                case "link_reference": res = LinkReference(body); break;
                case "execute_menu_item": res = ExecuteMenuItem(body); break;
                case "read_file": res = ReadFile(body); break;
                case "list_dir": res = ListDir(body); break;
                case "find_script_by_class": res = FindScriptByClass(body); break;
                case "move_asset": res = MoveAsset(body); break;
                case "delete_asset": res = DeleteAsset(body); break;

                // Authoring/lookup
                case "write_file": res = WriteFile(body); break;
                case "search_assets": res = SearchAssets(body); break;

                // Orchestrator support
                case "mem_append": res = MemAppend(body); break;
                case "mem_kv_set": res = MemKvSet(body); break;
                case "mem_kv_get": res = MemKvGet(body); break;
                case "wait_compilation": res = WaitCompilation(); break;
                case "reload_routes": res = ReloadRoutes(); break;
                case "index_project": res = IndexProject(); break;
                case "get_console": res = GetConsole(body); break;
                case "run_tests": res = RunTests(body); break;
                case "set_build_scenes": res = SetBuildScenes(body); break;
                case "build_player": res = BuildPlayer(body); break;
                case "get_state": res = GetState(); break;

                default:
                    res = JsonErr($"unknown route: {route}");
                    break;
            }

            Write(ctx, 200, res);

            if (!route.StartsWith("mem_") && route != "get_console" && route != "run_tests" && route != "index_project")
                TryAutoCommit($"AI:{route}");
        }
        catch (Exception e)
        {
            try { Write(ctx, 500, JsonErr(e.ToString())); } catch { }
        }
    }

    // ---------- Core endpoints ----------

    // { "path":"Assets/_Game/Scenes/Proto.unity" }
    static string OpenScene(string json)
    {
        try
        {
            var req = string.IsNullOrEmpty(json) ? new OpenSceneReq() : JsonUtility.FromJson<OpenSceneReq>(json);
            if (req == null || string.IsNullOrEmpty(req.path)) return JsonErr("missing 'path'");

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(req.path);
            if (sceneAsset == null) return JsonErr($"scene not found: {req.path}");

            // autosave dirty
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc.isDirty) { EditorSceneManager.SaveOpenScenes(); break; }
            }

            var scene = EditorSceneManager.OpenScene(req.path, OpenSceneMode.Single);
            return JsonOkObj(new { path = scene.path });
        }
        catch (Exception e) { return JsonErr(e.Message); }
    }

    static string SaveScene()
    {
        var s = SceneManager.GetActiveScene();
        if (!s.IsValid()) return JsonErr("no active scene");
        EditorSceneManager.SaveScene(s);
        AssetDatabase.SaveAssets();
        return JsonOkObj(new { path = s.path });
    }

    [Serializable] class ReadFileReq { public string relPath; }
    [Serializable] class ListDirReq { public string relPath; public bool recursive; }

    static string ReadFile(string json)
    {
        var r = JsonUtility.FromJson<ReadFileReq>(json);
        if (r == null || string.IsNullOrEmpty(r.relPath)) return JsonErr("read_file requires 'relPath'");
        var abs = Path.Combine(k_ProjectRoot, r.relPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(abs)) return JsonErr($"not found: {r.relPath}");
        var text = File.ReadAllText(abs, Encoding.UTF8);
        // return as string (escaped)
        return $"{{\"status\":\"ok\",\"data\":{{\"path\":{ToJsonString(Rel(abs))},\"text\":{ToJsonString(text)}}}}}";
    }

    static string ListDir(string json)
    {
        var r = JsonUtility.FromJson<ListDirReq>(json);
        if (r == null || string.IsNullOrEmpty(r.relPath)) return JsonErr("list_dir requires 'relPath'");
        var abs = Path.Combine(k_ProjectRoot, r.relPath.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(abs)) return JsonErr($"dir not found: {r.relPath}");
        var files = Directory.GetFiles(abs, "*.*", r.recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++) files[i] = Rel(files[i]);
        return JsonOkObj(new { files });
    }

    [Serializable] class FindClassReq { public string className; }

    // Very cheap regex class name search; good enough for avoiding duplicates.
    static string FindScriptByClass(string json)
    {
        var r = JsonUtility.FromJson<FindClassReq>(json);
        if (r == null || string.IsNullOrEmpty(r.className)) return JsonErr("find_script_by_class requires 'className'");
        var guids = AssetDatabase.FindAssets("t:Script");
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (!p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var abs = Path.Combine(k_ProjectRoot, p);
                var text = File.ReadAllText(abs, Encoding.UTF8);
                // naive but effective: matches 'class Foo' or 'partial class Foo' (ignore namespace)
                if (System.Text.RegularExpressions.Regex.IsMatch(
                    text, $@"\b(partial\s+)?class\s+{System.Text.RegularExpressions.Regex.Escape(r.className)}\b"))
                {
                    return JsonOkObj(new { path = p });
                }
            }
            catch { }
        }
        return JsonOkObj(new { path = "" });
    }

    [Serializable] class MoveAssetReq { public string from; public string to; }
    [Serializable] class DeleteAssetReq { public string relPath; }

    static string MoveAsset(string json)
    {
        var r = JsonUtility.FromJson<MoveAssetReq>(json);
        if (r == null || string.IsNullOrEmpty(r.from) || string.IsNullOrEmpty(r.to)) return JsonErr("move_asset requires 'from' and 'to'");
        var dir = Path.GetDirectoryName(r.to);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(Path.Combine(k_ProjectRoot, dir))) Directory.CreateDirectory(Path.Combine(k_ProjectRoot, dir));
        var msg = AssetDatabase.MoveAsset(r.from, r.to);
        if (!string.IsNullOrEmpty(msg)) return JsonErr("move failed: " + msg);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return JsonOkObj(new { from = r.from, to = r.to });
    }

    static string DeleteAsset(string json)
    {
        var r = JsonUtility.FromJson<DeleteAssetReq>(json);
        if (r == null || string.IsNullOrEmpty(r.relPath)) return JsonErr("delete_asset requires 'relPath'");
        bool ok = AssetDatabase.DeleteAsset(r.relPath);
        if (!ok) return JsonErr("delete failed");
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return JsonOkObj(new { deleted = r.relPath });
    }



    // { "name":"Player", "parent":"/Root" }
    static string CreateGameObject(string json)
    {
        var req = JsonUtility.FromJson<CreateGoReq>(json);
        var wantName = string.IsNullOrEmpty(req.name) ? "GameObject" : req.name;

        // Idempotent: if a root object with that name exists, reuse it
        GameObject go = GameObject.Find("/" + wantName) ?? GameObject.Find(wantName);
        if (!go)
        {
            go = new GameObject(wantName);
            if (!string.IsNullOrEmpty(req.parent))
            {
                var parent = GameObject.Find(req.parent);
                if (parent) go.transform.SetParent(parent.transform, false);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        Selection.activeGameObject = go;
        return JsonOkObj(new { name = go.name, path = GetPath(go.transform) });
    }


    // { "name":"Player", "parent":"/Root" } -> ensures exists, returns path
    static string EnsureGameObject(string json)
    {
        var req = JsonUtility.FromJson<CreateGoReq>(json);
        if (req == null || string.IsNullOrEmpty(req.name)) return JsonErr("missing 'name'");

        var go = GameObject.Find("/" + req.name) ?? GameObject.Find(req.name);
        if (!go)
        {
            go = new GameObject(req.name);
            if (!string.IsNullOrEmpty(req.parent))
            {
                var parent = GameObject.Find(req.parent);
                if (parent) go.transform.SetParent(parent.transform, false);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        Selection.activeGameObject = go;
        return JsonOkObj(new { name = go.name, path = GetPath(go.transform) });
    }

    static Type ResolveTypeLoose(string typeSpec)
    {
        if (string.IsNullOrEmpty(typeSpec)) return null;

        var t = Type.GetType(typeSpec, throwOnError: false);
        if (t != null) return t;

        // common Unity assemblies
        foreach (var asmName in new[] { "UnityEngine.PhysicsModule", "UnityEngine.CoreModule", "UnityEngine.UI", "UnityEngine" })
        {
            t = Type.GetType($"{typeSpec}, {asmName}", throwOnError: false);
            if (t != null) return t;
        }

        var comma = typeSpec.IndexOf(',');
        var shortSpec = comma > 0 ? typeSpec.Substring(0, comma).Trim() : typeSpec.Trim();
        var shortName = shortSpec.Contains(".") ? shortSpec.Substring(shortSpec.LastIndexOf('.') + 1) : shortSpec;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                foreach (var type in asm.GetTypes())
                {
                    if (type == null) continue;
                    if (string.Equals(type.FullName, shortSpec, StringComparison.Ordinal)) return type;
                    if (string.Equals(type.Name, shortSpec, StringComparison.Ordinal)) return type;
                    if (string.Equals(type.FullName, shortName, StringComparison.Ordinal)) return type;
                    if (string.Equals(type.Name, shortName, StringComparison.Ordinal)) return type;
                }
            }
            catch { }
        }
        return null;
    }

    static bool GameObjectHasComponentByString(GameObject go, string typeSpec)
    {
        if (!go || string.IsNullOrEmpty(typeSpec)) return false;
        var comma = typeSpec.IndexOf(',');
        var targetFull = (comma > 0 ? typeSpec.Substring(0, comma) : typeSpec).Trim();
        var targetShort = targetFull.Contains(".") ? targetFull.Substring(targetFull.LastIndexOf('.') + 1) : targetFull;

        var comps = go.GetComponents<Component>();
        foreach (var c in comps)
        {
            if (!c) continue;
            var ct = c.GetType();
            if (ct == null) continue;
            if (string.Equals(ct.FullName, targetFull, StringComparison.Ordinal)) return true;
            if (string.Equals(ct.Name, targetShort, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    static Type ResolveType(string typeSpec)
    {
        if (string.IsNullOrEmpty(typeSpec)) return null;
        if (typeSpec.Contains(","))
        {
            var t0 = Type.GetType(typeSpec, throwOnError: false);
            if (t0 != null) return t0;
        }

        string[] guesses = new[] {
            $"UnityEngine.{typeSpec}, UnityEngine",
            $"UnityEngine.{typeSpec}, UnityEngine.CoreModule",
            $"UnityEngine.{typeSpec}, UnityEngine.PhysicsModule",
            $"UnityEngine.{typeSpec}, UnityEngine.UI",
            typeSpec
        };
        foreach (var g in guesses)
        {
            var t = Type.GetType(g, throwOnError: false);
            if (t != null) return t;
        }

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                foreach (var t in asm.GetTypes())
                {
                    if (t.Name == typeSpec || t.FullName == typeSpec) return t;
                }
            }
            catch { }
        }
        return null;
    }

    static string ResolvePath(string json)
    {
        var r = JsonUtility.FromJson<HasGoReq>(json);
        if (r == null || (string.IsNullOrEmpty(r.path) && string.IsNullOrEmpty(r.name)))
            return JsonErr("resolve_path requires 'path' or 'name'");

        GameObject go = null;
        if (!string.IsNullOrEmpty(r.path))
            go = GameObject.Find(r.path);
        else if (!string.IsNullOrEmpty(r.name))
            go = GameObject.Find("/" + r.name) ?? GameObject.Find(r.name);

        if (!go) return JsonErr($"gameobject not found: {(r.path ?? r.name)}");
        return JsonOkObj(new
        {
            id = go.GetInstanceID(),
            name = go.name,
            path = GetPath(go.transform),
            scene = go.scene.path,
            active = go.activeInHierarchy
        });
    }

    static string AddComponentById(string json)
    {
        var r = JsonUtility.FromJson<IdReq>(json);
        if (r == null || r.id == 0 || string.IsNullOrEmpty(r.type)) return JsonErr("add_component_id requires 'id' and 'type'");
        var go = EditorUtility.InstanceIDToObject(r.id) as GameObject;
        if (!go) return JsonErr($"object not found by id: {r.id}");

        var t = ResolveTypeLoose(r.type);
        if (t == null) return JsonErr($"type not found: {r.type}");

        if (GameObjectHasComponentByString(go, r.type))
            return JsonOkObj(new { component = t.FullName, alreadyHad = true });

        var comp = go.GetComponent(t) ?? go.AddComponent(t);
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { component = comp.GetType().FullName, onId = r.id });
    }

    static string ListComponentsById(string json)
    {
        var r = JsonUtility.FromJson<IdReq>(json);
        if (r == null || r.id == 0) return JsonErr("list_components_id requires 'id'");
        var go = EditorUtility.InstanceIDToObject(r.id) as GameObject;
        if (!go) return JsonErr($"object not found by id: {r.id}");
        var comps = go.GetComponents<Component>();
        var names = new List<string>();
        foreach (var c in comps) if (c) names.Add(c.GetType().FullName);
        return JsonOkObj(new { count = names.Count, components = names.ToArray(), id = r.id, name = go.name });
    }

    static string AddComponentViaMenu(string json)
    {
        var r = JsonUtility.FromJson<IdReq>(json);
        GameObject go = null;
        if (r != null)
        {
            if (r.id != 0) go = EditorUtility.InstanceIDToObject(r.id) as GameObject;
            else if (!string.IsNullOrEmpty(r.path)) go = GameObject.Find(r.path);
        }
        if (!go) return JsonErr("add_component_menu requires 'id' or 'path' to resolve the GameObject");

        var menu = string.IsNullOrEmpty(r?.menu) ? "Component/Physics/Character Controller" : r.menu;

        var prev = Selection.activeGameObject;
        Selection.activeGameObject = go;
        var ok = EditorApplication.ExecuteMenuItem(menu);
        Selection.activeGameObject = prev;

        if (!ok) return JsonErr($"menu failed: {menu}");
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { viaMenu = true, menu, id = go.GetInstanceID(), name = go.name });
    }

    // { "path":"/Player" } or { "name":"Player" }
    static string HasGameObject(string json)
    {
        var r = JsonUtility.FromJson<HasGoReq>(json);
        if (r == null || (string.IsNullOrEmpty(r.path) && string.IsNullOrEmpty(r.name)))
            return JsonErr("has_game_object requires 'path' or 'name'");

        GameObject go = null;
        if (!string.IsNullOrEmpty(r.path))
            go = GameObject.Find(r.path);
        else if (!string.IsNullOrEmpty(r.name))
            go = GameObject.Find("/" + r.name) ?? GameObject.Find(r.name);

        return JsonOkObj(new { exists = go != null });
    }

    // { "path":"/Player" }
    static string ListComponents(string json)
    {
        var r = JsonUtility.FromJson<HasGoReq>(json);
        var go = (!string.IsNullOrEmpty(r?.path) ? GameObject.Find(r.path) : null);
        if (!go) return JsonErr($"gameobject not found: {r?.path}");
        var comps = go.GetComponents<Component>();
        var names = new List<string>();
        foreach (var c in comps) if (c) names.Add(c.GetType().FullName);
        return JsonOkObj(new { count = names.Count, components = names.ToArray() });
    }

    // { "path":"/Player", "type":"CharacterController" }
    static string HasComponent(string json)
    {
        var o = JsonUtility.FromJson<AddCompReq>(json);
        if (o == null || string.IsNullOrEmpty(o.path) || string.IsNullOrEmpty(o.type))
            return JsonErr("has_component requires 'path' and 'type'");

        var go = GameObject.Find(o.path);
        if (!go) return JsonOkObj(new { exists = false });

        var exists = GameObjectHasComponentByString(go, o.type);
        return JsonOkObj(new { exists });
    }

    // { "path":"/Player", "type":"UnityEngine.CharacterController, UnityEngine.PhysicsModule" }
    static string AddComponent(string json)
    {
        var req = JsonUtility.FromJson<AddCompReq>(json);
        var go = GameObject.Find(req.path);
        if (!go) return JsonErr($"gameobject not found: {req.path}");

        var t = ResolveTypeLoose(req.type);
        if (t == null) return JsonErr($"type not found: {req.type}");

        if (GameObjectHasComponentByString(go, req.type))
            return JsonOkObj(new { component = t.FullName, alreadyHad = true });

        var comp = go.GetComponent(t) ?? go.AddComponent(t);
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { component = comp.GetType().FullName });
    }

    // { "path":"/Player", "position":[0,1,0], "rotation":[0,0,0], "scale":[1,1,1] }
    static string SetTransform(string json)
    {
        var req = JsonUtility.FromJson<SetTransformReq>(json);
        var go = GameObject.Find(req.path);
        if (!go) return JsonErr($"gameobject not found: {req.path}");
        if (req.position != null && req.position.Length == 3)
            go.transform.position = new Vector3(req.position[0], req.position[1], req.position[2]);
        if (req.rotation != null && req.rotation.Length == 3)
            go.transform.eulerAngles = new Vector3(req.rotation[0], req.rotation[1], req.rotation[2]);
        if (req.scale != null && req.scale.Length == 3)
            go.transform.localScale = new Vector3(req.scale[0], req.scale[1], req.scale[2]);
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { ok = true });
    }

    // { "from":"/Enemy", "to":"Assets/_Game/Prefabs/Enemy.prefab" }
    static string CreatePrefab(string json)
    {
        var req = JsonUtility.FromJson<CreatePrefabReq>(json);
        var go = GameObject.Find(req.from);
        if (!go) return JsonErr($"gameobject not found: {req.from}");
        var dir = Path.GetDirectoryName(req.to);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, req.to);
        AssetDatabase.SaveAssets();
        return JsonOkObj(new { guid = AssetDatabase.AssetPathToGUID(req.to) });
    }

    // { "path":"/Player", "component":"Namespace.Type, Assembly", "property":"speed", "value":"7.5" }
    static string SetProperty(string json)
    {
        var req = JsonUtility.FromJson<SetPropReq>(json);
        var go = GameObject.Find(req.path);
        if (!go) return JsonErr($"gameobject not found: {req.path}");
        var t = ResolveType(req.component) ?? Type.GetType(req.component, throwOnError: false);
        if (t == null) return JsonErr($"type not found: {req.component}");
        var comp = go.GetComponent(t);
        if (!comp) return JsonErr($"component missing: {req.component}");

        var so = new SerializedObject(comp);
        var sp = so.FindProperty(req.property);
        if (sp == null) return JsonErr($"property not found: {req.property}");

        if (float.TryParse(req.value, out var f) && sp.propertyType == SerializedPropertyType.Float) sp.floatValue = f;
        else if (int.TryParse(req.value, out var i) && sp.propertyType == SerializedPropertyType.Integer) sp.intValue = i;
        else if (bool.TryParse(req.value, out var b) && sp.propertyType == SerializedPropertyType.Boolean) sp.boolValue = b;
        else if (sp.propertyType == SerializedPropertyType.String) sp.stringValue = req.value;
        else return JsonErr($"unsupported property type for '{req.property}'");

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { ok = true });
    }

    // { "target":"/Gun", "component":"Namespace.Inventory, Assembly", "property":"equippedItem", "source":"/GunPrefab" }
    static string LinkReference(string json)
    {
        var req = JsonUtility.FromJson<LinkRefReq>(json);
        var targetGo = GameObject.Find(req.target);
        var sourceGo = GameObject.Find(req.source);
        if (!targetGo) return JsonErr($"target not found: {req.target}");
        if (!sourceGo) return JsonErr($"source not found: {req.source}");
        var t = ResolveType(req.component) ?? Type.GetType(req.component, throwOnError: false);
        if (t == null) return JsonErr($"type not found: {req.component}");
        var comp = targetGo.GetComponent(t);
        if (!comp) return JsonErr($"component missing: {req.component}");

        var so = new SerializedObject(comp);
        var sp = so.FindProperty(req.property);
        if (sp == null) return JsonErr($"property not found: {req.property}");
        if (sp.propertyType != SerializedPropertyType.ObjectReference)
            return JsonErr($"property '{req.property}' is not an object reference");

        sp.objectReferenceValue = sourceGo;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(targetGo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return JsonOkObj(new { ok = true });
    }

    // { "menu":"File/Save" }
    static string ExecuteMenuItem(string json)
    {
        var req = JsonUtility.FromJson<MenuReq>(json);
        var ok = EditorApplication.ExecuteMenuItem(req.menu);
        return ok ? JsonOkObj(new { ok = true }) : JsonErr($"menu failed: {req.menu}");
    }

    // ---------- Authoring/Lookup ----------

    // write_file: lets the planner create new Editor endpoints or utilities
    // { "relPath":"Assets/Packages/com.ai-automation/Editor/Generated/MyRoute.cs",
    //   "contents":"<string>", OR "contentsBase64":"<b64>", "overwrite":true }
    static string WriteFile(string json)
    {
        var o = JsonUtility.FromJson<WriteFileReq>(json);
        if (o == null || string.IsNullOrEmpty(o.relPath))
            return JsonErr("write_file requires 'relPath'");

        var abs = Path.Combine(k_ProjectRoot, o.relPath.Replace('/', Path.DirectorySeparatorChar));
        var dir = Path.GetDirectoryName(abs);
        Directory.CreateDirectory(dir);

        if (File.Exists(abs) && !o.overwrite)
            return JsonErr($"exists: {o.relPath} (set overwrite=true)");

        var bytes = !string.IsNullOrEmpty(o.contentsBase64)
            ? Convert.FromBase64String(o.contentsBase64)
            : Encoding.UTF8.GetBytes(o.contents ?? "");

        File.WriteAllBytes(abs, bytes);
        AssetDatabase.Refresh();
        return JsonOkObj(new { path = Rel(abs) });
    }

    // search_assets: cheap on-demand path lookup
    // { "query":"Player", "type":"prefab|scene|script|mat|shader|any", "limit":50 }
    static string SearchAssets(string json)
    {
        var req = JsonUtility.FromJson<SearchReq>(json);
        var q = (req?.query ?? "").ToLowerInvariant();
        var type = (req?.type ?? "any").ToLowerInvariant();
        int limit = Mathf.Clamp(req?.limit ?? 50, 1, 500);

        string filter = type switch
        {
            "scene" => "t:Scene",
            "prefab" => "t:Prefab",
            "script" => "t:Script",
            "mat" => "t:Material",
            "shader" => "t:Shader",
            _ => ""
        };

        var guids = AssetDatabase.FindAssets(filter);
        var hits = new List<string>();
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(q) || p.ToLowerInvariant().Contains(q))
            {
                hits.Add(p);
                if (hits.Count >= limit) break;
            }
        }
        return JsonOkObj(new { results = hits.ToArray(), count = hits.Count });
    }

    // ---------- Orchestrator support ----------

    static string MemAppend(string json)
    {
        var req = JsonUtility.FromJson<MemAppendReq>(json);
        if (req == null || string.IsNullOrEmpty(req.file) || string.IsNullOrEmpty(req.lineJson))
            return JsonErr("mem_append requires 'file' and 'lineJson'");

        Directory.CreateDirectory(k_MemDir);
        var path = Path.Combine(k_MemDir, req.file);
        File.AppendAllText(path, req.lineJson + "\n", Encoding.UTF8);
        AssetDatabase.Refresh();
        return JsonOkObj(new { written = true, file = Rel(path) });
    }

    static string KvDir()
    {
        var d = Path.Combine(k_MemDir, "kv");
        Directory.CreateDirectory(d);
        return d;
    }
    static string KvPath(string key)
    {
        // very small sanitize: file per key
        var safe = string.Join("_", (key ?? "").Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(KvDir(), safe + ".txt");
    }

    static string MemKvSet(string json)
    {
        var req = JsonUtility.FromJson<KvSetReq>(json);
        if (req == null || string.IsNullOrEmpty(req.key))
            return JsonErr("mem_kv_set requires 'key'");

        var path = KvPath(req.key);
        File.WriteAllText(path, req.value ?? "", Encoding.UTF8);
        AssetDatabase.Refresh();
        return JsonOkObj(new { ok = true });
    }

    static string MemKvGet(string json)
    {
        var req = JsonUtility.FromJson<KvGetReq>(json);
        if (req == null || string.IsNullOrEmpty(req.key))
            return JsonErr("mem_kv_get requires 'key'");

        var path = KvPath(req.key);
        string val = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
        return $"{{\"status\":\"ok\",\"data\":{ToJsonString(val)}}}";
    }

    static string WaitCompilation()
    {
        var start = DateTime.UtcNow;
        while (_busyCompilation || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            if ((DateTime.UtcNow - start).TotalSeconds > 120)
                return JsonErr("timeout waiting for compilation");
            Thread.Sleep(100);
        }
        return JsonOkObj(new { ready = true });
    }

    static string ReloadRoutes()
    {
        // no-op; routes are static in this server
        return JsonOkObj(new { reloaded = true });
    }

    static string IndexProject()
    {
        try
        {
            Directory.CreateDirectory(k_AIDir);
            var indexPath = Path.Combine(k_AIDir, "index.json");
            var scenes = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(p)) scenes.Add(p);
            }
            var payload = $"{{\"projectRoot\":{ToJsonString(k_ProjectRoot)},\"scenes\":[{string.Join(",", scenes.ConvertAll(ToJsonString))}]}}";
            File.WriteAllText(indexPath, payload, Encoding.UTF8);
            AssetDatabase.Refresh();
            return JsonOkObj(new { path = Rel(indexPath), scenes = scenes.Count });
        }
        catch (Exception e) { return JsonErr(e.Message); }
    }

    [Serializable] class ConsoleReq { public int limit = 200; public string level = "all"; } // "error"|"warning"|"log"|"all"

    static string GetConsole(string json)
    {
        var req = string.IsNullOrEmpty(json) ? new ConsoleReq() : JsonUtility.FromJson<ConsoleReq>(json) ?? new ConsoleReq();
        var asm = typeof(Editor).Assembly;
        var logEntriesType = asm.GetType("UnityEditor.LogEntries");
        var logEntryType = asm.GetType("UnityEditor.LogEntry");
        if (logEntriesType == null || logEntryType == null) return JsonErr("LogEntries reflection failed");

        var startGettingEntries = logEntriesType.GetMethod("StartGettingEntries", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        var endGettingEntries = logEntriesType.GetMethod("EndGettingEntries", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        var getEntry = logEntriesType.GetMethod("GetEntryInternal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        var getCount = logEntriesType.GetMethod("GetCount", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);

        int count = (int)getCount.Invoke(null, null);
        var entry = System.Activator.CreateInstance(logEntryType);
        var field_mode = logEntryType.GetField("mode");
        var field_message = logEntryType.GetField("message");
        var field_file = logEntryType.GetField("file");
        var field_line = logEntryType.GetField("line");

        var list = new List<object>();
        startGettingEntries.Invoke(null, null);
        try
        {
            int taken = 0;
            for (int i = Mathf.Max(0, count - req.limit); i < count; i++)
            {
                getEntry.Invoke(null, new object[] { i, entry });
                int mode = (int)(field_mode.GetValue(entry) ?? 0);
                string msg = (string)(field_message.GetValue(entry) ?? "");
                string file = (string)(field_file.GetValue(entry) ?? "");
                int line = (int)(field_line.GetValue(entry) ?? 0);

                // filter
                bool isError = (mode & 1) != 0 || (mode & 2) != 0;
                bool isWarning = (mode & 16) != 0;
                bool isLog = (mode & 4) != 0;

                if (req.level == "error" && !isError) continue;
                if (req.level == "warning" && !isWarning) continue;
                if (req.level == "log" && !isLog) continue;

                // Apply sanitization here
                list.Add(new { mode, message = Sanitize(msg), file = Sanitize(file), line });
                taken++;
                if (taken >= req.limit) break;
            }
        }
        finally { endGettingEntries.Invoke(null, null); }

        int errors = 0, warnings = 0, logs = 0;
        foreach (var o in list)
        {
            var m = (int)o.GetType().GetProperty("mode").GetValue(o);
            if ((m & 1) != 0 || (m & 2) != 0) errors++;
            else if ((m & 16) != 0) warnings++;
            else if ((m & 4) != 0) logs++;
        }

        return JsonOkObj(new { summary = new { errors, warnings, logs }, entries = list.ToArray() });
    }


    static string RunTests(string json)
    {
        // Wire up TestRunner API if needed; placeholder summary for now
        return JsonOkObj(new { summary = new { passed = 0, failed = 0, inconclusive = 0, skipped = 0 } });
    }

    // { "scenePaths":["Assets/_Game/Scenes/Proto.unity", ...] }
    static string SetBuildScenes(string json)
    {
        var req = JsonUtility.FromJson<BuildScenesReq>(json);
        if (req == null || req.scenePaths == null || req.scenePaths.Length == 0)
            return JsonErr("set_build_scenes requires 'scenePaths'");

        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in req.scenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null)
                list.Add(new EditorBuildSettingsScene(p, true));
            else
                Debug.LogWarning($"[set_build_scenes] missing: {p}");
        }
        EditorBuildSettings.scenes = list.ToArray();
        return JsonOkObj(new { count = list.Count });
    }

    // { "outputPath":"Builds/Win64/Proto/Proto.exe","target":"StandaloneWindows64","development":true }
    static string BuildPlayer(string json)
    {
        var req = JsonUtility.FromJson<BuildReq>(json);
        if (req == null || string.IsNullOrEmpty(req.outputPath))
            return JsonErr("build_player requires 'outputPath'");

        var sceneList = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        if (sceneList == null || sceneList.Length == 0)
            return JsonErr("no build scenes set; call set_build_scenes first");

        var opts = new BuildPlayerOptions
        {
            scenes = sceneList,
            locationPathName = req.outputPath,
            target = ParseTarget(req.target),
            options = req.development ? BuildOptions.Development : BuildOptions.None
        };

        Directory.CreateDirectory(Path.GetDirectoryName(req.outputPath));
        var r = BuildPipeline.BuildPlayer(opts);
        bool ok = r.summary.result == BuildResult.Succeeded;

        return JsonOkObj(new
        {
            success = ok,
            result = r.summary.result.ToString(),
            totalSize = r.summary.totalSize,
            outputPath = req.outputPath
        });
    }

    static BuildTarget ParseTarget(string s)
    {
        if (string.IsNullOrEmpty(s)) return BuildTarget.StandaloneWindows64;
        try { return (BuildTarget)Enum.Parse(typeof(BuildTarget), s, ignoreCase: true); }
        catch { return BuildTarget.StandaloneWindows64; }
    }

    static string GetState()
    {
        try
        {
            var s = SceneManager.GetActiveScene();
            string scenePath = s.IsValid() ? s.path : "";
            string selectionPath = "";
            if (Selection.activeGameObject != null)
                selectionPath = GetPath(Selection.activeGameObject.transform);
            return JsonOkObj(new
            {
                activeScene = scenePath,
                selection = selectionPath,
                isPlaying = EditorApplication.isPlaying,
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating
            });
        }
        catch (Exception e) { return JsonErr(e.Message); }
    }

    static string GetPath(Transform t)
    {
        var sb = new System.Text.StringBuilder();
        while (t != null)
        {
            sb.Insert(0, "/" + t.name);
            t = t.parent;
        }
        return sb.ToString();
    }

    // ---------- Utils ----------

    static void Write(HttpListenerContext ctx, int code, string body)
    {
        try
        {
            var resp = ctx.Response;
            var payload = body ?? "";
            var bytes = Encoding.UTF8.GetBytes(payload);
            resp.StatusCode = code;
            resp.ContentType = "application/json; charset=utf-8";
            resp.ContentEncoding = Encoding.UTF8;
            resp.ContentLength64 = bytes.LongLength;
            using (var os = resp.OutputStream)
            {
                os.Write(bytes, 0, bytes.Length);
                os.Flush();
            }
            resp.Close();
        }
        catch (ObjectDisposedException) { }
        catch (Exception e)
        {
            Debug.LogError("[AI Server] Write error: " + e.Message);
            try { ctx.Response.Close(); } catch { }
        }
    }

    static void TryAutoCommit(string message)
    {
        try
        {
            RunGit("add -A");
            RunGit($"commit -m \"{message}\"");
        }
        catch { /* optional */ }
    }

    static void RunGit(string args)
    {
        var p = new System.Diagnostics.Process();
        p.StartInfo.FileName = "git";
        p.StartInfo.Arguments = args;
        p.StartInfo.WorkingDirectory = k_ProjectRoot;
        p.StartInfo.CreateNoWindow = true;
        p.StartInfo.UseShellExecute = false;
        p.Start();
        p.WaitForExit();
    }

    static string Rel(string abs)
    {
        var a = abs.Replace('\\', '/');
        if (a.StartsWith(k_ProjectRoot)) return a.Substring(k_ProjectRoot.Length).TrimStart('/');
        return a;
    }

    static Dictionary<string, string> LoadJsonDict(string path)
    {
        try
        {
            if (!File.Exists(path)) return new Dictionary<string, string>();
            var json = File.ReadAllText(path, Encoding.UTF8);
            return JsonUtility.FromJson<KvWrapper>(Wrap(json))?.dict ?? new Dictionary<string, string>();
        }
        catch { return new Dictionary<string, string>(); }
    }

    static void SaveJsonDict(string path, Dictionary<string, string> dict)
    {
        var wrapper = new KvWrapper { dict = dict };
        var json = JsonUtility.ToJson(wrapper, prettyPrint: true);
        File.WriteAllText(path, Unwrap(json), Encoding.UTF8);
    }

    [Serializable] class KvWrapper { public Dictionary<string, string> dict; }
    static string Wrap(string raw) => $"{{\"dict\":{(string.IsNullOrEmpty(raw) ? "{}" : raw)}}}";
    static string Unwrap(string wrapped)
    {
        int i = wrapped.IndexOf(":");
        return i >= 0 ? wrapped.Substring(i + 1).Trim().TrimEnd('}') : "{}";
    }

    static string JsonOkObj(object obj)
    {
        return "{\"status\":\"ok\",\"data\":" + MiniJson(obj) + "}";
    }

    static string JsonErr(string msg) => $"{{\"status\":\"error\",\"message\":{ToJsonString(msg)}}}";
    static string ToJsonString(string s) => $"\"{(s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";

    static string MiniJson(object o)
    {
        if (o == null) return "null";
        if (o is string s) return ToJsonString(s);
        if (o is bool b) return b ? "true" : "false";
        if (o is int || o is long || o is float || o is double || o is decimal)
            return Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture);
        if (o is Array arr)
        {
            var parts = new List<string>();
            foreach (var it in arr) parts.Add(MiniJson(it));
            return "[" + string.Join(",", parts) + "]";
        }
        if (o is System.Collections.IEnumerable en && !(o is string))
        {
            var parts = new List<string>();
            foreach (var it in en) parts.Add(MiniJson(it));
            return "[" + string.Join(",", parts) + "]";
        }
        var type = o.GetType();
        var props = type.GetProperties();
        var kvs = new List<string>();
        foreach (var p in props)
        {
            try { kvs.Add(ToJsonString(p.Name) + ":" + MiniJson(p.GetValue(o, null))); }
            catch { }
        }
        return "{" + string.Join(",", kvs) + "}";
    }

    // ----- DTOs -----
    [Serializable] class OpenSceneReq { public string path; }
    [Serializable] class CreateGoReq { public string name; public string parent; }
    [Serializable] class AddCompReq { public string path; public string type; }
    [Serializable] class SetTransformReq { public string path; public float[] position; public float[] rotation; public float[] scale; }
    [Serializable] class CreatePrefabReq { public string from; public string to; }
    [Serializable] class SetPropReq { public string path; public string component; public string property; public string value; }
    [Serializable] class LinkRefReq { public string target; public string component; public string property; public string source; }
    [Serializable] class MenuReq { public string menu; }
    [Serializable] class MemAppendReq { public string file; public string lineJson; }
    [Serializable] class KvSetReq { public string key; public string value; }
    [Serializable] class KvGetReq { public string key; }
    [Serializable] class BuildScenesReq { public string[] scenePaths; }
    [Serializable] class BuildReq { public string outputPath; public string target; public bool development; }
    [Serializable] class WriteFileReq { public string relPath; public string contents; public string contentsBase64; public bool overwrite; }
    [Serializable] class SearchReq { public string query; public string type; public int limit; }
}
#endif
