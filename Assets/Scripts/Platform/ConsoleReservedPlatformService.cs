using System;
using UnityEngine;

namespace Doudizhu.Platform
{
    /// <summary>
    /// Reserved Console adapter for Nintendo Switch (incl. Switch 2), PlayStation 5,
    /// and Xbox Series X|S with gamepad-first UI focus navigation and TV overscan safe area.
    /// </summary>
    public sealed class ConsoleReservedPlatformService : IPlatformService
    {
        public PlatformRuntimeFamily RuntimeFamily => PlatformRuntimeFamily.ConsoleReserved;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.NintendoSwitch;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.BuyoutPlusDlc;
        public string DisplayName => ResolveDisplayName(Channel);
        public bool PreferWebSocket => true;
        public bool IsMiniGameContainer => false;
        public bool IsDomesticMiniGame => false;
        public bool AllowInAppPurchase => true;
        public bool AllowCosmeticGifting => true;
        public bool RewardedAdReviewDefaultOff => false;
        public bool SupportsTouch => Channel == PlatformChannel.NintendoSwitch;
        public bool SupportsGamepad => true;
        public bool SupportsVoluntaryRewardedAd => false;
        public float ExtraRightSafeMargin => 0f;
        public float OverscanMargin => 0.03f;

        public void Initialize()
        {
#if UNITY_PS5
            Channel = PlatformChannel.PlayStation5;
#elif UNITY_GAMECORE
            Channel = PlatformChannel.XboxSeries;
#else
            Channel = PlatformChannel.NintendoSwitch;
#endif
            Debug.Log($"[Platform/Console] Initialized reserved console adapter={Channel}, overscan={OverscanMargin:F2}.");
        }

        public void AuthenticateAsync(Action<PlatformAuthResult> onDone)
        {
            onDone?.Invoke(new PlatformAuthResult
            {
                Ok = true,
                PlatformUserId = PlayerPrefs.GetString("ddz_pid", ""),
                DisplayName = PlayerPrefs.GetString("ddz_nick", ""),
                AuthTicket = $"console:{Channel}"
            });
        }

        public void InviteFriendToRoom(string roomCode, string shareTitle, Action<bool, string> onDone)
        {
            onDone?.Invoke(true, $"请告诉好友输入 6 位房号：{roomCode}（主机平台好友邀请接口已预留）");
        }

        public void CopyText(string text) { }

        public void UnlockAchievement(string achievementId, string title)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            PlayerPrefs.SetInt($"ddz_ach_{achievementId}", 1);
            PlayerPrefs.Save();
            Debug.Log($"[Platform/Console:{Channel}] Trophy/Achievement hook: {achievementId} ({title})");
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
            // Console buyout/DLC channel NEVER shows ads.
            onReward?.Invoke(false);
        }

        public void PurchaseProductAsync(string productId, string displayName, int priceCents, Action<bool, string, string> onDone)
        {
            string token = $"console:{Channel}:{productId}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Debug.Log($"[Platform/Console:{Channel}] eShop/PSStore/Xbox Store DLC hook product={productId} priceCents={priceCents}");
            onDone?.Invoke(true, token, $"已通过 {DisplayName} 商店接口完成【{displayName}】解锁");
        }

        private static string ResolveDisplayName(PlatformChannel ch)
        {
            switch (ch)
            {
                case PlatformChannel.PlayStation5: return "PlayStation 5";
                case PlatformChannel.XboxSeries: return "Xbox Series X|S";
                default: return "Nintendo Switch";
            }
        }
    }
}
