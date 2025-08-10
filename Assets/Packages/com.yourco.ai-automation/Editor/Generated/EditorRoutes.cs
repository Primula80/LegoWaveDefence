namespace YourCo.AI.Runner
{
// Auto-generated minimal AiRoute helper (single-responsibility)
using UnityEditor; using UnityEngine; using System;
public static class EditorRoutes {
  [AiRoute("noop_editor_route")]
  public static string Noop(string json) {
    return "{\"status\":\"ok\",\"data\":{}}";
  }
}

}
