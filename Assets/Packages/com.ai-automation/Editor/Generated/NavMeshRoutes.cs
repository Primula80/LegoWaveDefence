#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation; // NavMeshSurface

namespace AI.Automation.Routes
{
    public static class NavMeshRoutes
    {
        // Ensures at least one NavMeshSurface exists in the active scene (creates on a "NavMesh" GameObject if missing).
        // POST /nav_ensure_surface {}
        [AiRoute("nav_ensure_surface")]
        public static object EnsureSurface(Dictionary<string, object> body)
        {
            var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            NavMeshSurface surface = surfaces.FirstOrDefault();
            if (surface == null)
            {
                var go = GameObject.Find("/NavMesh") ?? new GameObject("NavMesh");
                surface = go.GetComponent<NavMeshSurface>();
                if (surface == null) surface = go.AddComponent<NavMeshSurface>();
                EditorUtility.SetDirty(go);
            }
            return new { created = true, count = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length };
        }

        // Bakes NavMesh for all NavMeshSurface components in all OPEN scenes.
        // Optionally saves scenes after bake: {"saveAfterBake":true}
        // POST /navmesh_bake_open_scenes {"saveAfterBake":true}
        [AiRoute("navmesh_bake_open_scenes")]
        public static object BakeOpenScenes(Dictionary<string, object> body)
        {
            bool save = body != null && body.TryGetValue("saveAfterBake", out var s) && (s is bool b ? b : false);
            var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int baked = 0;
            foreach (var srf in surfaces)
            {
                try
                {
                    srf.BuildNavMesh();
                    baked++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[navmesh_bake_open_scenes] {srf.name}: {e.Message}");
                }
            }
            if (save) EditorSceneManager.SaveOpenScenes();
            return new { bakedSurfaces = baked, saved = save };
        }
    }
}
#endif
