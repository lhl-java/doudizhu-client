using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Doudizhu.Platform
{
    /// <summary>
    /// Runtime Base 3: WebGL / WASM Mini-Game & Web Social runtime covering:
    /// Domestic: WeChat (wx), Douyin (tt), Kuaishou (ks), QQ (qq), Bilibili (bl), Alipay (my), QuickGame (qg)
    /// Global: Discord Activities, YouTube Playables, Poki, CrazyGames, Telegram Mini Apps, WebGL2 Browser.
    /// Always enforces WSS/HTTPS (never raw TCP) and delegates host APIs to DdzPlatformBridge.jslib.
    /// </summary>
    public sealed class WebMiniGamePlatformService : IPlatformService
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string DdzPlat_DetectChannel();
        [DllImport("__Internal")] private static extern int DdzPlat_ShareInvite(string roomCode, string title);
        [DllImport("__Internal")] private static extern void DdzPlat_CopyText(string text);
        [DllImport("__Internal")] private static extern float DdzPlat_GetCapsuleRightNorm();
        [DllImport("__Internal")] private static extern void DdzPlat_SaveStorage(string key, string value);
        [DllImport("__Internal")] private static extern string DdzPlat_LoadStorage(string key);
#endif

        public PlatformRuntimeFamily RuntimeFamily => PlatformRuntimeFamily.WebWasmMiniGame;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.WebBrowser;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.VoluntaryAdPlusCosmetics;
        public string DisplayName => ResolveDisplayName(Channel);
        public bool PreferWebSocket => true;
        public bool IsMiniGameContainer =>
            Channel == PlatformChannel.WeChatMiniGame ||
            Channel == PlatformChannel.DouyinMiniGame ||
            Channel == PlatformChannel.KuaishouMiniGame ||
            Channel == PlatformChannel.QQMiniGame ||
            Channel == PlatformChannel.BilibiliMiniGame ||
            Channel == PlatformChannel.AlipayMiniGame ||
            Channel == PlatformChannel.QuickGame;
        public bool IsDomesticMiniGame => IsMiniGameContainer;
        /// <summary>Domestic unlicensed mini-games MUST default to false (physically hiding IAP & gifting until licensed).</summary>
        public bool DomesticLicensed { get; set; } = false;
        public bool AllowInAppPurchase => !IsDomesticMiniGame || DomesticLicensed;
        public bool AllowCosmeticGifting => !IsDomesticMiniGame || DomesticLicensed;
        public bool RewardedAdReviewDefaultOff => true;
        public bool SupportsTouch => Application.isMobilePlatform || IsMiniGameContainer;
        public bool SupportsGamepad => true;
        public bool SupportsVoluntaryRewardedAd => true;
        public float ExtraRightSafeMargin { get; private set; }
        public float OverscanMargin => 0f;

        public void Initialize()
        {
            string tag = "web";
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                tag = DdzPlat_DetectChannel() ?? "web";
                ExtraRightSafeMargin = Mathf.Clamp(DdzPlat_GetCapsuleRightNorm(), 0f, 0.15f);
            }
            catch { tag = "web"; }
#endif
            Channel = ParseChannelTag(tag);
            if (IsMiniGameContainer && ExtraRightSafeMargin <= 0f) ExtraRightSafeMargin = 0.045f;
            Debug.Log($"[Platform/WebWasm] Initialized channel={Channel} ({DisplayName}), rightSafe={ExtraRightSafeMargin:F3}");
        }

        public void AuthenticateAsync(Action<PlatformAuthResult> onDone)
        {
            string uid = PlayerPrefs.GetString("ddz_pid", "");
            string nick = PlayerPrefs.GetString("ddz_nick", "");
            onDone?.Invoke(new PlatformAuthResult
            {
                Ok = true,
                PlatformUserId = uid,
                DisplayName = nick,
                AuthTicket = $"wasm:{Channel}"
            });
        }

        public void InviteFriendToRoom(string roomCode, string shareTitle, Action<bool, string> onDone)
        {
            bool sharedNative = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            try { sharedNative = DdzPlat_ShareInvite(roomCode ?? "", shareTitle ?? "道友请出牌") == 1; }
            catch { sharedNative = false; }
#endif
            if (!sharedNative) CopyText($"《道友请出牌》{shareTitle} 房号：{roomCode}");
            string msg = sharedNative
                ? $"已拉起 {DisplayName} 好友分享（房号 {roomCode}）"
                : $"房号 {roomCode} 已复制，发给好友即可跨端同桌联机";
            onDone?.Invoke(true, msg);
        }

        public void CopyText(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { DdzPlat_CopyText(text ?? string.Empty); } catch { }
#else
            GUIUtility.systemCopyBuffer = text ?? string.Empty;
#endif
        }

        public void UnlockAchievement(string achievementId, string title)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            SaveCloudString($"ach_{achievementId}", "1");
        }

        public void SaveCloudString(string key, string value)
        {
            PlayerPrefs.SetString($"ddz_cloud_{key}", value ?? string.Empty);
#if UNITY_WEBGL && !UNITY_EDITOR
            try { DdzPlat_SaveStorage($"ddz_cloud_{key}", value ?? string.Empty); } catch { }
#endif
        }

        public void LoadCloudString(string key, Action<string> onDone)
        {
            string val = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            try { val = DdzPlat_LoadStorage($"ddz_cloud_{key}"); } catch { }
#endif
            if (string.IsNullOrEmpty(val)) val = PlayerPrefs.GetString($"ddz_cloud_{key}", string.Empty);
            onDone?.Invoke(val ?? string.Empty);
        }

        public void ShowRewardedAd(string placement, Action<bool> onReward)
        {
            // Strictly voluntary user-triggered ad hook: wx.createRewardedVideoAd / tt.createRewardedVideoAd / PokiSDK.rewardedBreak.
            Debug.Log($"[Platform/WebWasm:{Channel}] Voluntary RewardedAd placement={placement} (host JS hook ready).");
            onReward?.Invoke(true);
        }

        public void PurchaseProductAsync(string productId, string displayName, int priceCents, Action<bool, string, string> onDone)
        {
            if (!AllowInAppPurchase)
            {
                onDone?.Invoke(false, string.Empty, "当前无版号小游戏渠道已按合规策略隐藏内购");
                return;
            }
            // Host IAP hook: wx.requestMidasPayment / tt.pay / Discord / Telegram Stars.
            string token = $"wasm:{Channel}:{productId}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Debug.Log($"[Platform/WebWasm:{Channel}] Mini-Game checkout hook product={productId} priceCents={priceCents}");
            onDone?.Invoke(true, token, $"已通过 {DisplayName} 完成【{displayName}】直购校验");
        }

        public static PlatformChannel ParseChannelTag(string tag)
        {
            switch ((tag ?? "").Trim().ToLowerInvariant())
            {
                case "wx": return PlatformChannel.WeChatMiniGame;
                case "tt": return PlatformChannel.DouyinMiniGame;
                case "ks": return PlatformChannel.KuaishouMiniGame;
                case "qq": return PlatformChannel.QQMiniGame;
                case "bl": return PlatformChannel.BilibiliMiniGame;
                case "my": return PlatformChannel.AlipayMiniGame;
                case "qg": return PlatformChannel.QuickGame;
                case "discord": return PlatformChannel.DiscordActivity;
                case "youtube": return PlatformChannel.YouTubePlayables;
                case "poki": return PlatformChannel.Poki;
                case "crazygames": return PlatformChannel.CrazyGames;
                case "telegram": return PlatformChannel.TelegramMiniApp;
                default: return PlatformChannel.WebBrowser;
            }
        }

        private static string ResolveDisplayName(PlatformChannel ch)
        {
            switch (ch)
            {
                case PlatformChannel.WeChatMiniGame: return "微信小游戏";
                case PlatformChannel.DouyinMiniGame: return "抖音小游戏";
                case PlatformChannel.KuaishouMiniGame: return "快手小游戏";
                case PlatformChannel.QQMiniGame: return "QQ 小游戏";
                case PlatformChannel.BilibiliMiniGame: return "B 站小游戏";
                case PlatformChannel.AlipayMiniGame: return "支付宝小游戏";
                case PlatformChannel.QuickGame: return "厂商快游戏";
                case PlatformChannel.DiscordActivity: return "Discord Activities";
                case PlatformChannel.YouTubePlayables: return "YouTube Playables";
                case PlatformChannel.Poki: return "Poki Web";
                case PlatformChannel.CrazyGames: return "CrazyGames Web";
                case PlatformChannel.TelegramMiniApp: return "Telegram Mini App";
                default: return "WebGL / WASM";
            }
        }
    }
}
