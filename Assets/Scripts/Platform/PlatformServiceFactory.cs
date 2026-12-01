namespace Doudizhu.Platform
{
    /// <summary>
    /// Composition root selecting the matching runtime adapter across all 3 runtime bases
    /// (Desktop PC, Native Mobile/HarmonyOS, WebGL/WASM Mini-Games) plus reserved consoles.
    /// Keeps all platform #if guards out of gameplay code.
    /// </summary>
    public static class PlatformServiceFactory
    {
        public static IPlatformService Create()
        {
            IPlatformService svc;
#if UNITY_WEBGL && !UNITY_EDITOR
            svc = new WebMiniGamePlatformService();
#elif UNITY_SWITCH || UNITY_PS5 || UNITY_GAMECORE
            svc = new ConsoleReservedPlatformService();
#elif (UNITY_ANDROID || UNITY_IOS || UNITY_OPENHARMONY || HARMONY_OS) && !UNITY_EDITOR
            svc = new MobilePlatformService();
#else
            svc = new DesktopPlatformService();
#endif
            svc.Initialize();
            return svc;
        }
    }
}
