namespace YourCo.AI.Runner
{
// Auto-generated. Minimal AiRoute helper for asset refresh/save.
using UnityEditor; using UnityEngine; using System;
public static class AssetHelpers {
  [AiRoute("asset_refresh")]
  public static string Run(string json) {
    try {
      AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
      return "{\"status\":\"ok\",\"data\":{}}";
    } catch (Exception e) {
      return "{\"status\":\"error\",\"message\":\""+e.Message.Replace("\"","\\\"")+"\"}";
    }
  }
}

}
