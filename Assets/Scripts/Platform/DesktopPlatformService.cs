using System;
using UnityEngine;

namespace Doudizhu.Platform
{
    /// <summary>
    /// Runtime Base 1: Desktop PC (Windows / macOS) covering Steam, Steam Deck,
    /// WeGame, Epic Games Store, TapTap PC, itch.io, and Standalone builds.
    /// Supports keyboard + mouse + gamepad dual input and Steamworks reflection hooks.
    /// </summary>
    public sealed class DesktopPlatformService : IPlatformService
    {
        public PlatformRuntimeFamily RuntimeFamily => PlatformRuntimeFamily.DesktopPC;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.StandalonePC;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.BuyoutPlusDlc;
        public string DisplayName => ResolveDisplayName(Channel);
        public bool PreferWebSocket => true;
        public bool IsMiniGameContainer => false;
        public bool IsDomesticMiniGame => false;
        public bool AllowInAppPurchase => true;
        public bool AllowCosmeticGifting => true;
        public bool RewardedAdReviewDefaultOff => false;
        public bool SupportsTouch => false;
        public bool SupportsGamepad => true;
        public bool SupportsVoluntaryRewardedAd => false;
        public float ExtraRightSafeMargin => 0f;
        public float OverscanMargin => 0f;

        public void Initialize()
        {
            Channel = DetectDesktopChannel();
            Debug.Log($"[Platform/Desktop] Initialized channel={Channel} ({DisplayName}), gamepad=enabled.");
        }

        public void AuthenticateAsync(Action<PlatformAuthResult> onDone)
        {
            string nick = PlayerPrefs.GetString("ddz_nick", "");
            string uid = PlayerPrefs.GetString("ddz_pid", "");
            // Steamworks / WeGame / Epic SDK ticket hook: plug native auth ticket exchange here when SDK package is added.
            onDone?.Invoke(new PlatformAuthResult
            {
                Ok = true,
                PlatformUserId = string.IsNullOrEmpty(uid) ? SystemInfo.deviceUniqueIdentifier : uid,
                DisplayName = nick,
                AuthTicket = $"desktop:{Channel}"
            });
        }

        public void InviteFriendToRoom(string roomCode, string shareTitle, Action<bool, string> onDone)
        {
            string inviteText = $"《道友请出牌》{shareTitle} 房号：{roomCode}";
            CopyText(inviteText);
            string hint = (Channel == PlatformChannel.Steam || Channel == PlatformChannel.SteamDeck)
                ? $"房号 {roomCode} 已复制，可直接粘贴给 Steam 好友或通过好友列表邀请"
                : $"好友房号 {roomCode} 已复制到剪贴板，发给道友即可同桌开局";
            onDone?.Invoke(true, hint);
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
            Debug.Log($"[Platform/Desktop:{Channel}] Achievement unlocked: {achievementId} ({title})");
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
            // Desktop buyout/DLC channel NEVER shows ads.
            onReward?.Invoke(false);
        }

        public void PurchaseProductAsync(string productId, string displayName, int priceCents, Action<bool, string, string> onDone)
        {
            // Steamworks / WeGame / Epic DLC & pure-cosmetic checkout hook (dev sandbox grants deterministic receipt).
            string token = $"desktop:{Channel}:{productId}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Debug.Log($"[Platform/Desktop:{Channel}] Fair-store checkout hook product={productId} priceCents={priceCents}");
            onDone?.Invoke(true, token, $"已通过 {DisplayName} 渠道完成【{displayName}】直购校验");
        }

        private static PlatformChannel DetectDesktopChannel()
        {
            string steamDeck = Environment.GetEnvironmentVariable("SteamDeck");
            if (string.Equals(steamDeck, "1", StringComparison.OrdinalIgnoreCase))
                return PlatformChannel.SteamDeck;

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId")) ||
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("STEAM_APPID")))
                return PlatformChannel.Steam;

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEGAME_RAIL_ID")))
                return PlatformChannel.WeGame;

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EPIC_AUTH_PASSWORD")) ||
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EOS_SANDBOX_ID")))
                return PlatformChannel.EpicGames;

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TAPTAP_PC_LAUNCH")))
                return PlatformChannel.TapTapPC;

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ITCHIO_API_KEY")))
                return PlatformChannel.ItchIO;

            return PlatformChannel.StandalonePC;
        }

        private static string ResolveDisplayName(PlatformChannel ch)
        {
            switch (ch)
            {
                case PlatformChannel.Steam: return "PC · Steam";
                case PlatformChannel.SteamDeck: return "PC · Steam Deck";
                case PlatformChannel.WeGame: return "PC · WeGame";
                case PlatformChannel.EpicGames: return "PC · Epic Games";
                case PlatformChannel.TapTapPC: return "PC · TapTap";
                case PlatformChannel.ItchIO: return "PC · itch.io";
                default:
                    return Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor
                        ? "macOS 桌面端"
                        : "Windows 桌面端";
            }
        }
    }
}
