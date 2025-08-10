// Auto-generated. Minimal endpoint to toggle Play Mode.
using UnityEditor; using UnityEngine; using System;
namespace AI.Automation {
  public static class PlaymodeOps {
    [AiRoute("playmode_toggle")]
    public static string Run(string json) {
      try {
        var req = string.IsNullOrEmpty(json) ? new PlayReq() : JsonUtility.FromJson<PlayReq>(json);
        string action = (req != null && !string.IsNullOrEmpty(req.action)) ? req.action : "toggle";
        if (action == "play") EditorApplication.isPlaying = true;
        else if (action == "stop") EditorApplication.isPlaying = false;
        else EditorApplication.isPlaying = !EditorApplication.isPlaying;
        return "{\"status\":\"ok\",\"data\":{\"isPlaying\":" + (EditorApplication.isPlaying ? "true" : "false") + "}}";
      } catch (Exception e) {
        return "{\"status\":\"error\",\"message\":\"" + e.Message.Replace("\"","\\\"") + "\"}";
      }
    }
    [Serializable] private class PlayReq { public string action; }
  }
}
