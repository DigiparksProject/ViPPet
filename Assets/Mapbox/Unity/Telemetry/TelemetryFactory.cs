namespace Mapbox.Unity.Telemetry
{
	public static class TelemetryFactory
	{
		public static ITelemetryLibrary GetTelemetryInstance()
		{
#if UNITY_EDITOR
			return TelemetryEditor.Instance;
#elif UNITY_IOS
			return TelemetryIos.Instance;
#elif UNITY_ANDROID
			// VIPPET PATCH: TelemetryAndroid's native plugin creates a PendingIntent without FLAG_IMMUTABLE,
			// which throws on Android 12+ (API 31). Telemetry isn't needed, so use the no-op version.
			// Re-apply if Mapbox is updated.
			return TelemetryDummy.Instance;
#elif UNITY_WEBGL
			return TelemetryWebgl.Instance;
#else
			return TelemetryFallback.Instance;
#endif
		}
	}
}