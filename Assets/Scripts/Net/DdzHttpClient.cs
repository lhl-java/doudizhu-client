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
    }

    public class TiersResponse { [JsonProperty("tiers")] public List<TierItem> Tiers = new List<TierItem>(); }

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
        [JsonProperty("cleared_puzzles")] public List<string> ClearedPuzzles = new List<string>();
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
        [JsonProperty("price_beans")] public long PriceBeans;
        [JsonProperty("owned")] public bool Owned;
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
        [JsonProperty("prize_beans")] public long PrizeBeans;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("active_tables")] public int ActiveTables;
    }

    public class TournamentChampionDto
    {
        [JsonProperty("tournament_id")] public string TournamentId;
        [JsonProperty("tournament_name")] public string TournamentName;
        [JsonProperty("winner_id")] public ulong WinnerId;
        [JsonProperty("winner_nickname")] public string WinnerNickname;
        [JsonProperty("prize_beans")] public long PrizeBeans;
    }

    public class TournamentsResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("tournaments")] public List<TournamentDefDto> Tournaments = new List<TournamentDefDto>();
        [JsonProperty("champions")] public List<TournamentChampionDto> Champions = new List<TournamentChampionDto>();
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    /// <summary>
    /// Cross-5-platform HTTP client via UnityWebRequest (PC/Android/iOS/WebGL/WeChat Mini-Game).
    /// </summary>
    public sealed class DdzHttpClient
    {
        private readonly string _baseUrl;

        public DdzHttpClient(string baseUrl)
        {
            _baseUrl = (baseUrl ?? string.Empty).TrimEnd('/');
        }

        public IEnumerator GetTiers(Action<List<TierItem>, string> onDone) =>
            GetJson<TiersResponse>("/api/ddz/tiers", (r, e) => onDone?.Invoke(r?.Tiers, e));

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

        public IEnumerator GetTournaments(Action<TournamentsResponse, string> onDone) =>
            GetJson<TournamentsResponse>("/api/ddz/tournaments", onDone);

        public IEnumerator JoinTournament(ulong playerId, string tournamentId, Action<MatchTicketResponse, string> onDone) =>
            PostTicket("/api/ddz/tournament/join", JsonConvert.SerializeObject(new { player_id = playerId, tournament_id = tournamentId }), onDone);

        public IEnumerator ClaimSignIn(ulong playerId, Action<SignInResponse, string> onDone) =>
            PostJson("/api/ddz/signin", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator ClaimRelief(ulong playerId, Action<ReliefResponse, string> onDone) =>
            PostJson("/api/ddz/relief", JsonConvert.SerializeObject(new { player_id = playerId }), onDone);

        public IEnumerator ClaimTask(ulong playerId, string taskId, Action<TaskClaimResponse, string> onDone) =>
            PostJson("/api/ddz/tasks/claim", JsonConvert.SerializeObject(new { player_id = playerId, task_id = taskId }), onDone);

        public IEnumerator BuyShopItem(ulong playerId, string itemId, Action<ShopBuyResponse, string> onDone) =>
            PostJson("/api/ddz/shop/buy", JsonConvert.SerializeObject(new { player_id = playerId, item_id = itemId }), onDone);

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
