using System;

namespace Doudizhu.Platform
{
    public enum PlatformRuntimeFamily
    {
        DesktopPC = 0,
        NativeMobile = 1,
        WebWasmMiniGame = 2,
        ConsoleReserved = 3
    }

    public enum PlatformMonetizationTier
    {
        /// <summary>PC / Console: low-price buyout + high-value content DLC + zero-stat cosmetics (NO ads).</summary>
        BuyoutPlusDlc = 0,
        /// <summary>Mini-Game / Web / Mobile: strictly voluntary rewarded video + one-time Permanent Ad-Free Card + zero-stat cosmetics (NEVER forced interstitials).</summary>
        VoluntaryAdPlusCosmetics = 1
    }

    public enum PlatformChannel
    {
        // Desktop PC (Windows / macOS)
        StandalonePC = 10,
        Steam = 11,
        SteamDeck = 12,
        WeGame = 13,
        EpicGames = 14,
        TapTapPC = 15,
        ItchIO = 16,

        // Native Mobile (Android / iOS / HarmonyOS NEXT)
        AndroidGeneric = 20,
        TapTapMobile = 21,
        GooglePlay = 22,
        AppStore = 23,
        HuaweiAppGallery = 24,
        HarmonyOS = 25,

        // Domestic WebGL / WASM Mini-Games
        WebBrowser = 30,
        WeChatMiniGame = 31,
        DouyinMiniGame = 32,
        KuaishouMiniGame = 33,
        QQMiniGame = 34,
        BilibiliMiniGame = 35,
        AlipayMiniGame = 36,
        QuickGame = 37,

        // Global Web & Social Mini-Games
        DiscordActivity = 40,
        YouTubePlayables = 41,
        Poki = 42,
        CrazyGames = 43,
        TelegramMiniApp = 44,

        // Reserved Console Targets (Gamepad-first focus navigation)
        NintendoSwitch = 50,
        PlayStation5 = 51,
        XboxSeries = 52
    }

    public sealed class PlatformAuthResult
    {
        public bool Ok;
        public string PlatformUserId;
        public string DisplayName;
        public string AuthTicket;
        public string Error;
    }

    /// <summary>
    /// Unified cross-platform adapter contract decoupling gameplay & networking
    /// from Desktop (Steam/WeGame/Epic/TapTap/itch), Mobile (Android/iOS/HarmonyOS),
    /// Web/WASM Mini-Games (WeChat/Douyin/Kuaishou/QQ/Bilibili/Alipay/QuickGame/Discord/YouTube/Poki/CrazyGames/Telegram),
    /// and reserved Consoles (Switch/PS5/Xbox).
    /// </summary>
    public interface IPlatformService
    {
        PlatformRuntimeFamily RuntimeFamily { get; }
        PlatformChannel Channel { get; }
        PlatformMonetizationTier MonetizationTier { get; }
        string DisplayName { get; }

        bool PreferWebSocket { get; }
        bool IsMiniGameContainer { get; }
        bool IsDomesticMiniGame { get; }
        bool AllowInAppPurchase { get; }
        bool AllowCosmeticGifting { get; }
        bool RewardedAdReviewDefaultOff { get; }
        bool SupportsTouch { get; }
        bool SupportsGamepad { get; }
        bool SupportsVoluntaryRewardedAd { get; }

        /// <summary>Extra normalized right margin (0..0.15) for mini-game capsule buttons or TV overscan.</summary>
        float ExtraRightSafeMargin { get; }

        /// <summary>Extra normalized uniform overscan margin (0..0.06) for consoles / TV displays.</summary>
        float OverscanMargin { get; }

        void Initialize();
        void AuthenticateAsync(Action<PlatformAuthResult> onDone);
        void InviteFriendToRoom(string roomCode, string shareTitle, Action<bool, string> onDone);
        void CopyText(string text);
        void UnlockAchievement(string achievementId, string title);
        void SaveCloudString(string key, string value);
        void LoadCloudString(string key, Action<string> onDone);
        void ShowRewardedAd(string placement, Action<bool> onReward);
        void PurchaseProductAsync(string productId, string displayName, int priceCents, Action<bool, string, string> onDone);
    }
}
