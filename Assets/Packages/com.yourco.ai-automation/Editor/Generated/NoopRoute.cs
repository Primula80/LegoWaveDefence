// Auto-generated minimal AiRoute to satisfy write_file policy
using UnityEditor; using UnityEngine; using System;
public static class NoopRoute {
  [AiRoute("noop_route")]
  public static string Run(string json) {
    try {
      return "{\"status\":\"ok\",\"data\":{}}";
    } catch (Exception e) {
      return "{\"status\":\"error\",\"message\":\""+e.Message.Replace("\"","\\\"")+"\"}";
    }
  }
}
