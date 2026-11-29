using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Doudizhu.Net
{
    [Serializable]
    public class MatchTicketResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("err")] public string Err;
        [JsonProperty("table_id")] public ulong TableId;
        [JsonProperty("room_code")] public string RoomCode;
        [JsonProperty("ticket")] public string Ticket;
        [JsonProperty("tcp_addr")] public string TcpAddr;
        [JsonProperty("ws_url")] public string WsUrl;
    }

    [Serializable]
    public class TierItem
    {
        [JsonProperty("tier_id")] public uint TierId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("min_beans")] public long MinBeans;
        [JsonProperty("mode")] public string Mode;
    }

    [Serializable]
    public class TiersResponse
    {
        [JsonProperty("tiers")] public List<TierItem> Tiers = new List<TierItem>();
    }

    [Serializable]
    public class ActiveTableItem
    {
        [JsonProperty("table_id")] public ulong TableId;
        [JsonProperty("room_code")] public string RoomCode;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("tier_id")] public uint TierId;
        [JsonProperty("base_score")] public long BaseScore;
        [JsonProperty("player_count")] public int PlayerCount;
        [JsonProperty("phase")] public string Phase;
    }

    [Serializable]
    public class ActiveTablesResponse
    {
        [JsonProperty("tables")] public List<ActiveTableItem> Tables = new List<ActiveTableItem>();
    }

    [Serializable]
    public class PlayerProfileDto
    {
        [JsonProperty("player_id")] public ulong PlayerId;
        [JsonProperty("nickname")] public string Nickname;
        [JsonProperty("character_id")] public string CharacterId;
        [JsonProperty("costume_id")] public string CostumeId;
        [JsonProperty("beans")] public long Beans;
        [JsonProperty("games")] public int Games;
        [JsonProperty("wins")] public int Wins;
    }

    [Serializable]
    public class ProfileResponse
    {
        [JsonProperty("ok")] public bool Ok;
        [JsonProperty("profile")] public PlayerProfileDto Profile;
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

        public IEnumerator GetTiers(Action<List<TierItem>, string> onDone)
        {
            yield return GetJson<TiersResponse>("/api/ddz/tiers", (resp, err) =>
            {
                onDone?.Invoke(resp?.Tiers, err);
            });
        }

        public IEnumerator GetActiveTables(Action<List<ActiveTableItem>, string> onDone)
        {
            yield return GetJson<ActiveTablesResponse>("/api/ddz/tables", (resp, err) =>
            {
                onDone?.Invoke(resp?.Tables, err);
            });
        }

        public IEnumerator GetProfile(ulong playerId, Action<PlayerProfileDto, string> onDone)
        {
            yield return GetJson<ProfileResponse>($"/api/ddz/profile?player_id={playerId}", (resp, err) =>
            {
                onDone?.Invoke(resp?.Profile, err);
            });
        }

        public IEnumerator JoinClassicMatch(ulong playerId, uint tierId, Action<MatchTicketResponse, string> onDone)
        {
            string body = JsonConvert.SerializeObject(new { player_id = playerId, tier_id = tierId });
            yield return PostJson("/api/ddz/match/join", body, onDone);
        }

        public IEnumerator CreateFriendRoom(ulong playerId, long baseScore, Action<MatchTicketResponse, string> onDone)
        {
            string body = JsonConvert.SerializeObject(new { player_id = playerId, base_score = baseScore });
            yield return PostJson("/api/ddz/friend/create", body, onDone);
        }

        public IEnumerator JoinFriendRoom(ulong playerId, string roomCode, Action<MatchTicketResponse, string> onDone)
        {
            string body = JsonConvert.SerializeObject(new { player_id = playerId, room_code = roomCode });
            yield return PostJson("/api/ddz/friend/join", body, onDone);
        }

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
                    var obj = JsonConvert.DeserializeObject<T>(req.downloadHandler.text);
                    onDone?.Invoke(obj, null);
                }
                catch (Exception ex)
                {
                    onDone?.Invoke(null, ex.Message);
                }
            }
        }

        private IEnumerator PostJson(string path, string json, Action<MatchTicketResponse, string> onDone)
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
                    var resp = JsonConvert.DeserializeObject<MatchTicketResponse>(req.downloadHandler.text);
                    onDone?.Invoke(resp, resp != null && resp.Ok ? null : (resp?.Err ?? "match failed"));
                }
                catch (Exception ex)
                {
                    onDone?.Invoke(null, ex.Message);
                }
            }
        }
    }
}
