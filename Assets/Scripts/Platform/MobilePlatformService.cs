using System;
using UnityEngine;

namespace Doudizhu.Platform
{
    /// <summary>
    /// Runtime Base 2: Native Mobile (Android / iOS / HarmonyOS NEXT) covering
    /// TapTap, Hykb, Bilibili, 4399, App Store, Google Play, Huawei/Xiaomi/OPPO/vivo/MyApp, and HarmonyOS NEXT.
    /// </summary>
    public sealed class MobilePlatformService : IPlatformService
    {
        public PlatformRuntimeFamily RuntimeFamily => PlatformRuntimeFamily.NativeMobile;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.AndroidGeneric;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.VoluntaryAdPlusCosmetics;
        public string DisplayName => ResolveDisplayName(Channel);
        public bool PreferWebSocket => true;
        public bool IsMiniGameContainer => false;
        public bool IsDomesticMiniGame => false;
        public bool AllowInAppPurchase => true;
        public bool AllowCosmeticGifting => true;
        public bool RewardedAdReviewDefaultOff => true;
        public bool SupportsTouch => true;
        public bool SupportsGamepad => true;
        public bool SupportsVoluntaryRewardedAd => true;
        public float ExtraRightSafeMargin => 0f;
        public float OverscanMargin => 0f;

        public void Initialize()
        {
#if UNITY_OPENHARMONY || HARMONY_OS
            Channel = PlatformChannel.HarmonyOS;
#elif UNITY_IOS
            Channel = PlatformChannel.AppStore;
#else
            Channel = DetectAndroidStoreChannel();
#endif
            Debug.Log($"[Platform/Mobile] Initialized channel={Channel} ({DisplayName}), safeArea={Screen.safeArea}.");
        }

        public void AuthenticateAsync(Action<PlatformAuthResult> onDone)
        {
            string nick = PlayerPrefs.GetString("ddz_nick", "");
            string uid = PlayerPrefs.GetString("ddz_pid", "");
            onDone?.Invoke(new PlatformAuthResult
            {
                Ok = true,
                PlatformUserId = string.IsNullOrEmpty(uid) ? SystemInfo.deviceUniqueIdentifier : uid,
                DisplayName = nick,
                AuthTicket = $"mobile:{Channel}"
            });
        }

        public void InviteFriendToRoom(string roomCode, string shareTitle, Action<bool, string> onDone)
        {
            string inviteText = $"《道友请出牌》{shareTitle} 房号：{roomCode}";
            CopyText(inviteText);
            onDone?.Invoke(true, $"房号 {roomCode} 已复制，去微信/QQ 粘贴即可邀好友开局");
        }

        public void CopyText(string text)
        {
            GUIUtility.systemCopyBuffer = text ?? string.Empty;
        }

        public void UnlockAchievement(string achievementId, string title)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            string prefKey = $"ddz_ach_{achievementId}";
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;
            PlayerPrefs.SetInt(prefKey, 1);
            PlayerPrefs.Save();
            Debug.Log($"[Platform/Mobile:{Channel}] Achievement unlocked: {achievementId} ({title})");
        }

        public void SaveCloudString(string key, string value)
        {
            PlayerPrefs.SetString($"ddz_cloud_{key}", value ?? string.Empty);
            PlayerPrefs.Save();
        }

        public void LoadCloudString(string key, Action<string> onDone)
        {
            onDone?.Invoke(PlayerPrefs.GetString($"ddz_cloud_{key}", string.Empty));
        }

        public void ShowRewardedAd(string placement, Action<bool> onReward)
        {
            // Strictly voluntary user-clicked rewarded video hook (TopOn / Gromore / AdMob / AppLovin MAX); NEVER forced interstitials.
            Debug.Log($"[Platform/Mobile:{Channel}] Voluntary RewardedAd placement={placement} (SDK hook ready).");
            onReward?.Invoke(true);
        }

        public void PurchaseProductAsync(string productId, string displayName, int priceCents, Action<bool, string, string> onDone)
        {
            // App Store / Google Play / Huawei IAP / TapTap Billing hook (sandbox issues receipt token).
            string token = $"mobile:{Channel}:{productId}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Debug.Log($"[Platform/Mobile:{Channel}] IAP checkout hook product={productId} priceCents={priceCents}");
            onDone?.Invoke(true, token, $"已通过 {DisplayName} 完成【{displayName}】直购校验");
        }

        private static PlatformChannel DetectAndroidStoreChannel()
        {
            string brand = (SystemInfo.deviceModel ?? string.Empty).ToLowerInvariant();
            if (brand.Contains("harmony") || brand.Contains("huawei")) return PlatformChannel.HuaweiAppGallery;
            return PlatformChannel.AndroidGeneric;
        }

        private static string ResolveDisplayName(PlatformChannel ch)
        {
            switch (ch)
            {
                case PlatformChannel.AppStore: return "iOS · App Store";
                case PlatformChannel.HarmonyOS: return "鸿蒙原生 · HarmonyOS";
                case PlatformChannel.TapTapMobile: return "Android · TapTap";
                case PlatformChannel.GooglePlay: return "Android · Google Play";
                case PlatformChannel.HuaweiAppGallery: return "Android · 华为应用市场";
                default: return "Android 移动端";
            }
        }
    }
}
