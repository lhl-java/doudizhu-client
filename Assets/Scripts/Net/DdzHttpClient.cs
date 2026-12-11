using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Doudizhu.Net
{
    public class MatchTicketResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("table_id")] public ulong TableId;
        [JsonProperty("room_code")] public string RoomCode;
        [JsonProperty("ticket")] public string Ticket;
        [JsonProperty("is_spectator")] public bool IsSpectator;
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    public class TierItem
    {
        [JsonProperty("tier_id")] public uint TierId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("min_beans")] public long MinBeans;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("max_multiplier")] public int MaxMultiplier;
    }

    public class PublicMatchPoolDto
    {
        [JsonProperty("pool_id")] public string PoolId;
        [JsonProperty("title")] public string Title;
        [JsonProperty("subtitle")] public string Subtitle;
        [JsonProperty("tier_id")] public uint TierId;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("min_beans")] public long MinBeans;
        [JsonProperty("max_multiplier")] public int MaxMultiplier;
        [JsonProperty("is_weekly_featured")] public bool IsWeeklyFeatured;
        [JsonProperty("rotation_note")] public string RotationNote;
    }

    public class TiersResponse
    {
        [JsonProperty("tiers")] public List<TierItem> Tiers = new List<TierItem>();
        [JsonProperty("public_pools")] public List<PublicMatchPoolDto> PublicPools = new List<PublicMatchPoolDto>();
        [JsonProperty("weekly_featured_tier_id")] public uint WeeklyFeaturedTierId;
    }

    public class PlatformPolicyDto
    {
        [JsonProperty("channel")] public string Channel;
        [JsonProperty("domestic_minigame")] public bool DomesticMiniGame;
        [JsonProperty("domestic_licensed")] public bool DomesticLicensed;
        [JsonProperty("allow_iap")] public bool AllowIap;
        [JsonProperty("allow_gifting")] public bool AllowGifting;
        [JsonProperty("allow_dlc")] public bool AllowDlc;
        [JsonProperty("allow_rewarded_ad")] public bool AllowRewardedAd;
        [JsonProperty("rewarded_ad_enabled")] public bool RewardedAdEnabled;
        [JsonProperty("zero_pay_to_win")] public bool ZeroPayToWin;
        [JsonProperty("policy_notice")] public string PolicyNotice;
    }

    public class PlatformPolicyResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("policy")] public PlatformPolicyDto Policy;
    }

    public class ActiveTableItem
    {
        [JsonProperty("table_id")] public ulong TableId;
        [JsonProperty("room_code")] public string RoomCode;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("tier_id")] public uint TierId;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("player_count")] public int PlayerCount;
        [JsonProperty("spectator_count")] public int SpectatorCount;
        [JsonProperty("phase")] public string Phase;
    }

    public class ActiveTablesResponse { [JsonProperty("tables")] public List<ActiveTableItem> Tables = new List<ActiveTableItem>(); }

    public class PlayerProfileDto
    {
        [JsonProperty("player_id")] public ulong PlayerId;
        [JsonProperty("nickname")] public string Nickname;
        [JsonProperty("character_id")] public string CharacterId;
        [JsonProperty("costume_id")] public string CostumeId;
        [JsonProperty("beans")] public long Beans;
        [JsonProperty("games")] public int Games;
        [JsonProperty("wins")] public int Wins;
        [JsonProperty("rank_points")] public int RankPoints;
        [JsonProperty("rank_tier")] public int RankTier;
        [JsonProperty("rank_title")] public string RankTitle;
        [JsonProperty("win_streak")] public int WinStreak;
        [JsonProperty("best_streak")] public int BestStreak;
        [JsonProperty("sign_in_streak")] public int SignInStreak;
        [JsonProperty("owned_characters")] public List<string> OwnedCharacters = new List<string>();
        [JsonProperty("owned_costumes")] public List<string> OwnedCostumes = new List<string>();
        [JsonProperty("owned_themes")] public List<string> OwnedThemes = new List<string>();
        [JsonProperty("equipped_theme")] public string EquippedTheme;
        [JsonProperty("owned_frames")] public List<string> OwnedFrames = new List<string>();
        [JsonProperty("equipped_frame")] public string EquippedFrame;
        [JsonProperty("owned_bubbles")] public List<string> OwnedBubbles = new List<string>();
        [JsonProperty("equipped_bubble")] public string EquippedBubble;
        [JsonProperty("owned_card_backs")] public List<string> OwnedCardBacks = new List<string>();
        [JsonProperty("equipped_card_back")] public string EquippedCardBack;
        [JsonProperty("owned_fx_skins")] public List<string> OwnedFxSkins = new List<string>();
        [JsonProperty("equipped_fx_skin")] public string EquippedFxSkin;
        [JsonProperty("owned_share_cards")] public List<string> OwnedShareCards = new List<string>();
        [JsonProperty("equipped_share_card")] public string EquippedShareCard;
        [JsonProperty("celebration_bag")] public Dictionary<string, int> CelebrationBag = new Dictionary<string, int>();
        [JsonProperty("active_trials")] public Dictionary<string, int> ActiveTrials = new Dictionary<string, int>();
        [JsonProperty("owned_dlcs")] public List<string> OwnedDlcs = new List<string>();
        [JsonProperty("permanent_ad_free")] public bool PermanentAdFree;
        [JsonProperty("active_journey_pass_id")] public string ActiveJourneyPassId;
        [JsonProperty("journey_xp")] public int JourneyXp;
        [JsonProperty("journey_deluxe_unlocked")] public bool JourneyDeluxeUnlocked;
        [JsonProperty("tournament_tickets")] public long TournamentTickets;
        [JsonProperty("master_points")] public int MasterPoints;
        [JsonProperty("tournament_titles")] public int TournamentTitles;
        [JsonProperty("cleared_puzzles")] public List<string> ClearedPuzzles = new List<string>();
        [JsonProperty("weekly_rollover_bean_cap")] public long WeeklyRolloverBeanCap;
        [JsonProperty("weekly_rollover_beans_earned")] public long WeeklyRolloverBeansEarned;
    }

    public class ProfileResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class LeaderboardResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("entries")] public List<PlayerProfileDto> Entries = new List<PlayerProfileDto>();
    }

    public class SignInResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("streak")] public int Streak;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class ReliefResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("grant_beans")] public long GrantBeans;
        [JsonProperty("remaining_today")] public int RemainingToday;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class TaskItemDto
    {
        [JsonProperty("task_id")] public string TaskId;
        [JsonProperty("title")] public string Title;
        [JsonProperty("progress")] public int Progress;
        [JsonProperty("target")] public int Target;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("claimed")] public bool Claimed;
        [JsonProperty("can_claim")] public bool CanClaim;
    }

    public class TasksResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("tasks")] public List<TaskItemDto> Tasks = new List<TaskItemDto>();
    }

    public class TaskClaimResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class ShopItemDto
    {
        [JsonProperty("item_id")] public string ItemId;
        [JsonProperty("kind")] public string Kind;
        [JsonProperty("target_id")] public string TargetId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("category")] public string Category;
        [JsonProperty("price_beans")] public long PriceBeans;
        [JsonProperty("price_tickets")] public long PriceTickets;
        [JsonProperty("price_cents")] public int PriceCents;
        [JsonProperty("original_price_cents")] public int OriginalPriceCents;
        [JsonProperty("platform_scope")] public string PlatformScope;
        [JsonProperty("zero_stat_cosmetic")] public bool ZeroStatCosmetic;
        [JsonProperty("combat_bonus")] public int CombatBonus;
        [JsonProperty("shares_in_room")] public bool SharesInRoom;
        [JsonProperty("series_id")] public string SeriesId;
        [JsonProperty("giftable")] public bool Giftable;
        [JsonProperty("trial_rounds")] public int TrialRounds;
        [JsonProperty("grant_mode")] public string GrantMode;
        [JsonProperty("choice_options")] public List<string> ChoiceOptions = new List<string>();
        [JsonProperty("owned")] public bool Owned;
        [JsonProperty("trial_remaining")] public int TrialRemaining;
        [JsonProperty("owned_count")] public int OwnedCount;
    }

    public class SeriesBundleDto
    {
        [JsonProperty("series_id")] public string SeriesId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("discount_bps")] public int DiscountBps;
        [JsonProperty("total_count")] public int TotalCount;
        [JsonProperty("owned_count")] public int OwnedCount;
        [JsonProperty("missing_ids")] public List<string> MissingIds = new List<string>();
        [JsonProperty("original_price_cents")] public int OriginalPriceCents;
        [JsonProperty("discount_price_cents")] public int DiscountPriceCents;
        [JsonProperty("completed")] public bool Completed;
    }

    public class SeriesBundlesResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("series")] public List<SeriesBundleDto> Series = new List<SeriesBundleDto>();
    }

    public class SeriesBundleBuyResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("series")] public SeriesBundleDto Series;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class TrialResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("trial_rounds")] public int TrialRounds;
        [JsonProperty("skipped_ad")] public bool SkippedAd;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class TableCelebrationEventDto
    {
        [JsonProperty("celebration_id")] public string CelebrationId;
        [JsonProperty("item_id")] public string ItemId;
        [JsonProperty("item_name")] public string ItemName;
        [JsonProperty("bonus_beans")] public long BonusBeans;
    }

    public class TableCelebrateResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("event")] public TableCelebrationEventDto Event;
        [JsonProperty("remaining_count")] public int RemainingCount;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class TableCelebrateClaimResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("weekly_remaining_cap")] public long WeeklyRemainingCap;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class GiftOrderDto
    {
        [JsonProperty("gift_id")] public string GiftId;
        [JsonProperty("sender_id")] public ulong SenderId;
        [JsonProperty("recipient_id")] public ulong RecipientId;
        [JsonProperty("item_id")] public string ItemId;
        [JsonProperty("item_name")] public string ItemName;
        [JsonProperty("revoked")] public bool Revoked;
    }

    public class GiftSendResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("gift")] public GiftOrderDto Gift;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class JourneyBookshelfEntryDto
    {
        [JsonProperty("pass_id")] public string PassId;
        [JsonProperty("product_id")] public string ProductId;
        [JsonProperty("title")] public string Title;
        [JsonProperty("theme_tag")] public string ThemeTag;
        [JsonProperty("xp")] public int Xp;
        [JsonProperty("max_xp")] public int MaxXp;
        [JsonProperty("level")] public int Level;
        [JsonProperty("deluxe_unlocked")] public bool DeluxeUnlocked;
        [JsonProperty("deluxe_price_cents")] public int DeluxePriceCents;
        [JsonProperty("claimable_count")] public int ClaimableCount;
        [JsonProperty("is_active")] public bool IsActive;
        [JsonProperty("completed")] public bool Completed;
    }

    public class JourneyMilestoneDto
    {
        [JsonProperty("tier")] public int Tier;
        [JsonProperty("required_xp")] public int RequiredXp;
        [JsonProperty("free_label")] public string FreeLabel;
        [JsonProperty("deluxe_label")] public string DeluxeLabel;
        [JsonProperty("unlocked")] public bool Unlocked;
        [JsonProperty("free_claimed")] public bool FreeClaimed;
        [JsonProperty("deluxe_claimed")] public bool DeluxeClaimed;
        [JsonProperty("can_claim_free")] public bool CanClaimFree;
        [JsonProperty("can_claim_deluxe")] public bool CanClaimDeluxe;
    }

    public class JourneyPassStateDto
    {
        [JsonProperty("pass_id")] public string PassId;
        [JsonProperty("active_pass_id")] public string ActivePassId;
        [JsonProperty("product_id")] public string ProductId;
        [JsonProperty("title")] public string Title;
        [JsonProperty("never_expires")] public bool NeverExpires;
        [JsonProperty("zero_pay_to_win")] public bool ZeroPayToWin;
        [JsonProperty("xp")] public int Xp;
        [JsonProperty("max_xp")] public int MaxXp;
        [JsonProperty("level")] public int Level;
        [JsonProperty("deluxe_unlocked")] public bool DeluxeUnlocked;
        [JsonProperty("deluxe_price_cents")] public int DeluxePriceCents;
        [JsonProperty("milestones")] public List<JourneyMilestoneDto> Milestones = new List<JourneyMilestoneDto>();
        [JsonProperty("bookshelf")] public List<JourneyBookshelfEntryDto> Bookshelf = new List<JourneyBookshelfEntryDto>();
    }

    public class JourneyResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("journey")] public JourneyPassStateDto Journey;
    }

    public class JourneyClaimResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("granted_item")] public string GrantedItem;
        [JsonProperty("journey")] public JourneyPassStateDto Journey;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class RewardedBonusResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("skipped_ad")] public bool SkippedAd;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class ShopResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("items")] public List<ShopItemDto> Items = new List<ShopItemDto>();
    }

    public class ShopBuyResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("item")] public ShopItemDto Item;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class PuzzleDefDto
    {
        [JsonProperty("puzzle_id")] public string PuzzleId;
        [JsonProperty("title")] public string Title;
        [JsonProperty("description")] public string Description;
        [JsonProperty("tier_name")] public string TierName;
        [JsonProperty("difficulty")] public int Difficulty;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("cleared")] public bool Cleared;
    }

    public class PuzzlesResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("puzzles")] public List<PuzzleDefDto> Puzzles = new List<PuzzleDefDto>();
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    public class ReplaySeatDto
    {
        [JsonProperty("nickname")] public string Nickname;
        [JsonProperty("is_landlord")] public bool IsLandlord;
        [JsonProperty("is_winner")] public bool IsWinner;
        [JsonProperty("delta_beans")] public long DeltaBeans;
    }

    public class ReplayActionDto
    {
        [JsonProperty("seat_index")] public int SeatIndex;
        [JsonProperty("pass")] public bool Pass;
        [JsonProperty("hand_type")] public string HandType;
        [JsonProperty("cards")] public List<uint> Cards = new List<uint>();
    }

    public class ReplayItemDto
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("table_id")] public ulong TableId;
        [JsonProperty("round_no")] public uint RoundNo;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("landlord_won")] public bool LandlordWon;
        [JsonProperty("spring")] public bool Spring;
        [JsonProperty("anti_spring")] public bool AntiSpring;
        [JsonProperty("bomb_count")] public int BombCount;
        [JsonProperty("rocket_count")] public int RocketCount;
        [JsonProperty("final_multiplier")] public int FinalMultiplier;
        [JsonProperty("seats")] public List<ReplaySeatDto> Seats = new List<ReplaySeatDto>();
        [JsonProperty("actions")] public List<ReplayActionDto> Actions = new List<ReplayActionDto>();
    }

    public class ReplaysResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("replays")] public List<ReplayItemDto> Replays = new List<ReplayItemDto>();
    }

    public class TournamentDefDto
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("subtitle")] public string Subtitle;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("required_seats")] public int RequiredSeats;
        [JsonProperty("entry_fee")] public long EntryFee;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("total_stages")] public int TotalStages;
        [JsonProperty("max_multiplier")] public int MaxMultiplier;
        [JsonProperty("base_prize_beans")] public long BasePrizeBeans;
        [JsonProperty("prize_beans")] public long PrizeBeans;
        [JsonProperty("base_tickets")] public long BaseTickets;
        [JsonProperty("champion_tickets")] public long ChampionTickets;
        [JsonProperty("base_master_points")] public int BaseMasterPoints;
        [JsonProperty("is_challenge_mode")] public bool IsChallengeMode;
        [JsonProperty("active_tables")] public int ActiveTables;
    }

    public class TournamentChampionDto
    {
        [JsonProperty("tournament_id")] public string TournamentId;
        [JsonProperty("tournament_name")] public string TournamentName;
        [JsonProperty("winner_id")] public ulong WinnerId;
        [JsonProperty("winner_nickname")] public string WinnerNickname;
        [JsonProperty("prize_beans")] public long PrizeBeans;
        [JsonProperty("tickets_won")] public long TicketsWon;
    }

    public class TournamentRunDto
    {
        [JsonProperty("tournament_id")] public string TournamentId;
        [JsonProperty("tournament_name")] public string TournamentName;
        [JsonProperty("current_stage")] public int CurrentStage;
        [JsonProperty("total_stages")] public int TotalStages;
        [JsonProperty("stage_name")] public string StageName;
        [JsonProperty("stage_mult")] public int StageMult;
        [JsonProperty("next_stage_mult")] public int NextStageMult;
        [JsonProperty("next_base_score")] public long NextBaseScore;
        [JsonProperty("pending_beans")] public long PendingBeans;
        [JsonProperty("pending_tickets")] public long PendingTickets;
        [JsonProperty("pending_master_pts")] public int PendingMasterPts;
        [JsonProperty("guaranteed_beans")] public long GuaranteedBeans;
        [JsonProperty("guaranteed_tickets")] public long GuaranteedTickets;
        [JsonProperty("can_advance")] public bool CanAdvance;
    }

    public class TournamentsResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("tournaments")] public List<TournamentDefDto> Tournaments = new List<TournamentDefDto>();
        [JsonProperty("champions")] public List<TournamentChampionDto> Champions = new List<TournamentChampionDto>();
        [JsonProperty("active_run")] public TournamentRunDto ActiveRun;
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    public class TournamentCashoutResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("reward_tickets")] public long RewardTickets;
        [JsonProperty("master_points")] public int MasterPoints;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
    }

    public class JJCupDefDto
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("subtitle")] public string Subtitle;
        [JsonProperty("entry_fee")] public long EntryFee;
        [JsonProperty("total_players")] public int TotalPlayers;
        [JsonProperty("init_score")] public int InitScore;
        [JsonProperty("init_base_score")] public long InitBaseScore;
        [JsonProperty("init_cut_line")] public int InitCutLine;
        [JsonProperty("cut_line_step")] public int CutLineStep;
        [JsonProperty("finals_hands")] public int FinalsHands;
        [JsonProperty("champion_beans")] public long ChampionBeans;
        [JsonProperty("champion_tickets")] public long ChampionTickets;
        [JsonProperty("champion_master_pts")] public int ChampionMasterPts;
    }

    public class JJCupContestantDto
    {
        [JsonProperty("player_id")] public ulong PlayerId;
        [JsonProperty("nickname")] public string Nickname;
        [JsonProperty("is_human")] public bool IsHuman;
        [JsonProperty("score")] public int Score;
        [JsonProperty("alive")] public bool Alive;
        [JsonProperty("rank")] public int Rank;
    }

    public class JJCupRunDto
    {
        [JsonProperty("cup_id")] public string CupId;
        [JsonProperty("cup_name")] public string CupName;
        [JsonProperty("stage")] public string Stage;
        [JsonProperty("stage_label")] public string StageLabel;
        [JsonProperty("prelim_round")] public int PrelimRound;
        [JsonProperty("finals_hand")] public int FinalsHand;
        [JsonProperty("finals_total")] public int FinalsTotal;
        [JsonProperty("current_base")] public long CurrentBase;
        [JsonProperty("cut_line")] public int CutLine;
        [JsonProperty("player_score")] public int PlayerScore;
        [JsonProperty("player_rank")] public int PlayerRank;
        [JsonProperty("player_alive")] public bool PlayerAlive;
        [JsonProperty("can_continue")] public bool CanContinue;
        [JsonProperty("finished")] public bool Finished;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("reward_tickets")] public long RewardTickets;
        [JsonProperty("reward_master_pts")] public int RewardMasterPts;
        [JsonProperty("standings")] public List<JJCupContestantDto> Standings = new List<JJCupContestantDto>();
    }

    public class JJCupChampionDto
    {
        [JsonProperty("cup_id")] public string CupId;
        [JsonProperty("cup_name")] public string CupName;
        [JsonProperty("winner_nickname")] public string WinnerNickname;
        [JsonProperty("final_score")] public int FinalScore;
        [JsonProperty("reward_beans")] public long RewardBeans;
        [JsonProperty("reward_tickets")] public long RewardTickets;
    }

    public class JJCupStateResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("cups")] public List<JJCupDefDto> Cups = new List<JJCupDefDto>();
        [JsonProperty("champions")] public List<JJCupChampionDto> Champions = new List<JJCupChampionDto>();
        [JsonProperty("active_run")] public JJCupRunDto ActiveRun;
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    public class AuthSessionResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("token")] public string Token;
        [JsonProperty("expires_unix")] public long ExpiresUnix;
    }

    /// <summary>
    /// Cross-5-platform HTTP client via UnityWebRequest (PC/Android/iOS/WebGL/WeChat Mini-Game).
    /// </summary>
    public sealed class DdzHttpClient
    {
        public static string SessionToken { get; set; }
        private readonly string _baseUrl;

        public DdzHttpClient(string baseUrl)
        {
            _baseUrl = (baseUrl ?? string.Empty).TrimEnd('/');
        }

        public IEnumerator AuthenticateSession(ulong playerId, string nickname, string channel, Action<AuthSessionResponse, string> onDone) =>
            PostJson<AuthSessionResponse>("/api/ddz/auth/session", JsonConvert.SerializeObject(new
            {
                player_id = playerId,
                nickname = nickname ?? string.Empty,
                channel = channel ?? string.Empty
            }), (resp, err) =>
            {
                if (resp != null && resp.Ok && !string.IsNullOrEmpty(resp.Token))
                    SessionToken = resp.Token;
                onDone?.Invoke(resp, err);
            });

        public IEnumerator GetTiers(Action<List<TierItem>, string> onDone) =>
            GetJson<TiersResponse>("/api/ddz/tiers", (r, e) => onDone?.Invoke(r?.Tiers, e));

        public IEnumerator GetTiersFull(Action<TiersResponse, string> onDone) =>
            GetJson<TiersResponse>("/api/ddz/tiers", onDone);

        public IEnumerator GetPlatformPolicy(string channel, bool licensed, bool adsEnabled, Action<PlatformPolicyResponse, string> onDone) =>
            GetJson<PlatformPolicyResponse>($"/api/ddz/policy?channel={UnityWebRequest.EscapeURL(channel ?? "")}&licensed={(licensed ? 1 : 0)}&ads_enabled={(adsEnabled ? 1 : 0)}", onDone);

        public IEnumerator GetActiveTables(Action<List<ActiveTableItem>, string> onDone) =>
            GetJson<ActiveTablesResponse>("/api/ddz/tables", (r, e) => onDone?.Invoke(r?.Tables, e));

        public IEnumerator GetProfile(ulong playerId, Action<PlayerProfileDto, string> onDone) =>
            GetJson<ProfileResponse>($"/api/ddz/profile?player_id={playerId}", (r, e) => onDone?.Invoke(r?.Profile, e));

        public IEnumerator GetLeaderboard(Action<List<PlayerProfileDto>, string> onDone) =>
            GetJson<LeaderboardResponse>("/api/ddz/leaderboard", (r, e) => onDone?.Invoke(r?.Entries, e));

        public IEnumerator GetTasks(ulong playerId, Action<List<TaskItemDto>, string> onDone) =>
            GetJson<TasksResponse>($"/api/ddz/tasks?player_id={playerId}", (r, e) => onDone?.Invoke(r?.Tasks, e));

        public IEnumerator GetShop(ulong playerId, Action<List<ShopItemDto>, string> onDone) =>
            GetJson<ShopResponse>($"/api/ddz/shop?player_id={playerId}", (r, e) => onDone?.Invoke(r?.Items, e));

        public IEnumerator GetPuzzles(ulong playerId, Action<PuzzlesResponse, string> onDone) =>
            GetJson<PuzzlesResponse>($"/api/ddz/puzzles?player_id={playerId}", onDone);

        public IEnumerator GetReplays(int limit, Action<List<ReplayItemDto>, string> onDone) =>
            GetJson<ReplaysResponse>($"/api/ddz/replays?limit={limit}", (r, e) => onDone?.Invoke(r?.Replays, e));

        public IEnumerator GetTournaments(Action<TournamentsResponse, string> onDone, ulong playerId = 0) =>
            GetJson<TournamentsResponse>(playerId > 0 ? $"/api/ddz/tournaments?player_id={playerId}" : "/api/ddz/tournaments", onDone);

        public IEnumerator JoinTournament(ulong playerId, string tournamentId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/tournament/join", JsonConvert.SerializeObject(new { player_id = playerId, tournament_id = tournamentId }), onDone);

        public IEnumerator AdvanceTournament(ulong playerId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/tournament/advance", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator CashoutTournament(ulong playerId, Action<TournamentCashoutResponse, string> onDone) =>
            PostJson("/api/ddz/tournament/cashout", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator GetJJCupState(ulong playerId, Action<JJCupStateResponse, string> onDone) =>
            GetJson<JJCupStateResponse>($"/api/ddz/jj-cup/state?player_id={playerId}", onDone);

        public IEnumerator JoinJJCup(ulong playerId, string nickname, string cupId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/jj-cup/join", JsonConvert.SerializeObject(new { player_id = playerId, nickname = nickname ?? string.Empty, cup_id = cupId }), onDone);

        public IEnumerator NextJJCupHand(ulong playerId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/jj-cup/next", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator RedeemShopWithTickets(ulong playerId, string itemId, Action<ShopBuyResponse, string> onDone) =>
            PostJson("/api/ddz/shop/redeem-ticket", JsonConvert.SerializeObject(new { player_id = playerId, item_id = itemId }), onDone);

        public IEnumerator ClaimSignIn(ulong playerId, Action<SignInResponse, string> onDone) =>
            PostJson("/api/ddz/signin", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator ClaimRelief(ulong playerId, Action<ReliefResponse, string> onDone) =>
            PostJson("/api/ddz/relief", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator ClaimTask(ulong playerId, string taskId, Action<TaskClaimResponse, string> onDone) =>
            PostJson("/api/ddz/tasks/claim", JsonConvert.SerializeObject(new { player_id = playerId, task_id = taskId }), onDone);

        public IEnumerator BuyShopItem(ulong playerId, string itemId, Action<ShopBuyResponse, string> onDone) =>
            PostJson("/api/ddz/shop/buy", JsonConvert.SerializeObject(new { player_id = playerId, item_id = itemId }), onDone);

        public IEnumerator EquipCosmetic(ulong playerId, string kind, string targetId, Action<ProfileResponse, string> onDone) =>
            PostJson("/api/ddz/cosmetic/equip", JsonConvert.SerializeObject(new { player_id = playerId, kind = kind, target_id = targetId }), onDone);

        public IEnumerator GetJourneyPass(ulong playerId, Action<JourneyResponse, string> onDone) =>
            GetJson<JourneyResponse>($"/api/ddz/journey?player_id={playerId}", onDone);

        public IEnumerator SelectJourneyPass(ulong playerId, string passId, Action<JourneyResponse, string> onDone) =>
            PostJson("/api/ddz/journey/select", JsonConvert.SerializeObject(new { player_id = playerId, pass_id = passId }), onDone);

        public IEnumerator ClaimJourneyMilestone(ulong playerId, int tier, string track, Action<JourneyClaimResponse, string> onDone, string passId = "") =>
            PostJson("/api/ddz/journey/claim", JsonConvert.SerializeObject(new { player_id = playerId, pass_id = passId ?? string.Empty, tier = tier, track = track }), onDone);

        public IEnumerator StartCosmeticTrial(ulong playerId, string itemId, bool viaAd, bool adCompleted, Action<TrialResponse, string> onDone) =>
            PostJson("/api/ddz/shop/trial", JsonConvert.SerializeObject(new { player_id = playerId, item_id = itemId, via_ad = viaAd, ad_completed = adCompleted }), onDone);

        public IEnumerator GetSeriesBundles(ulong playerId, Action<SeriesBundlesResponse, string> onDone) =>
            GetJson<SeriesBundlesResponse>($"/api/ddz/shop/series?player_id={playerId}", onDone);

        public IEnumerator BuySeriesBundle(ulong playerId, string seriesId, List<string> expectedMissing, int expectedPriceCents, string channel, string receiptToken, Action<SeriesBundleBuyResponse, string> onDone) =>
            PostJson("/api/ddz/shop/series-bundle", JsonConvert.SerializeObject(new
            {
                player_id = playerId,
                series_id = seriesId,
                expected_missing_ids = expectedMissing,
                expected_price_cents = expectedPriceCents,
                channel = channel,
                receipt_token = receiptToken
            }), onDone);

        public IEnumerator CastTableCelebration(ulong playerId, string itemId, Action<TableCelebrateResponse, string> onDone) =>
            PostJson("/api/ddz/table/celebrate", JsonConvert.SerializeObject(new { player_id = playerId, item_id = itemId }), onDone);

        public IEnumerator ClaimTableCelebration(ulong playerId, string celebrationId, Action<TableCelebrateClaimResponse, string> onDone) =>
            PostJson("/api/ddz/table/celebrate/claim", JsonConvert.SerializeObject(new { player_id = playerId, celebration_id = celebrationId }), onDone);

        public IEnumerator SendCosmeticGift(ulong senderId, ulong recipientId, string itemId, string channel, string receiptToken, string message, Action<GiftSendResponse, string> onDone) =>
            PostJson("/api/ddz/gift/send", JsonConvert.SerializeObject(new
            {
                sender_id = senderId,
                recipient_id = recipientId,
                item_id = itemId,
                channel = channel,
                receipt_token = receiptToken,
                message = message ?? string.Empty
            }), onDone);

        public IEnumerator ClaimVoluntaryRewardedBonus(ulong playerId, string placement, bool adCompleted, Action<RewardedBonusResponse, string> onDone, string targetId = "") =>
            PostJson("/api/ddz/rewarded-bonus", JsonConvert.SerializeObject(new { player_id = playerId, placement = placement, target_id = targetId ?? string.Empty, ad_completed = adCompleted }), onDone);

        public IEnumerator UnlockPlatformProduct(ulong playerId, string productId, string channel, string receiptToken, Action<ShopBuyResponse, string> onDone, string chosenOption = "") =>
            PostJson("/api/ddz/monetization/unlock", JsonConvert.SerializeObject(new { player_id = playerId, product_id = productId, channel = channel, receipt_token = receiptToken, chosen_option = chosenOption ?? string.Empty }), onDone);

        public IEnumerator JoinClassicMatch(ulong playerId, uint tierId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/match/join", JsonConvert.SerializeObject(new { player_id = playerId, tier_id = tierId }), onDone);

        public IEnumerator CreateFriendRoom(ulong playerId, long baseScore, Action<MatchTicketResponse, string> onDone, string mode = "friend") =>
            PostTicket("/api/ddz/friend/create", JsonConvert.SerializeObject(new { player_id = playerId, base_score = baseScore, mode = mode }), onDone);

        public IEnumerator JoinFriendRoom(ulong playerId, string roomCode, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/friend/join", JsonConvert.SerializeObject(new { player_id = playerId, room_code = roomCode }), onDone);

        public IEnumerator JoinSpectate(ulong playerId, ulong tableId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/spectate", JsonConvert.SerializeObject(new { player_id = playerId, table_id = tableId }), onDone);

        private IEnumerator GetJson<T>(string path, Action<T, string> onDone) where T : class
        {
            using (var req = UnityWebRequest.Get(_baseUrl + path))
            {
                req.timeout = 8;
                if (!string.IsNullOrEmpty(SessionToken))
                    req.SetRequestHeader("Authorization", "Bearer " + SessionToken);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(null, req.error);
                    yield break;
                }
                try
                {
                    onDone?.Invoke(JsonConvert.DeserializeObject<T>(req.downloadHandler.text), null);
                }
                catch (Exception ex)
                {
                    onDone?.Invoke(null, ex.Message);
                }
            }
        }

        private IEnumerator PostJson<T>(string path, string json, Action<T, string> onDone) where T : class
        {
            byte[] raw = Encoding.UTF8.GetBytes(json);
            using (var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST))
            {
                req.timeout = 8;
                req.uploadHandler = new UploadHandlerRaw(raw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(SessionToken))
                    req.SetRequestHeader("Authorization", "Bearer " + SessionToken);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(null, req.error);
                    yield break;
                }
                try
                {
                    onDone?.Invoke(JsonConvert.DeserializeObject<T>(req.downloadHandler.text), null);
                }
                catch (Exception ex)
                {
                    onDone?.Invoke(null, ex.Message);
                }
            }
        }

        private IEnumerator PostTicket(string path, string json, Action<MatchTicketResponse, string> onDone)
        {
            yield return PostJson<MatchTicketResponse>(path, json, (resp, err) =>
            {
                if (!string.IsNullOrEmpty(err))
                {
                    onDone?.Invoke(null, err);
                    return;
                }
                onDone?.Invoke(resp, resp != null && resp.Ok ? null : (resp?.Err ?? "request failed"));
            });
        }
    }
}
