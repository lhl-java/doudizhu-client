using System;
using System.Collections;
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

    /// <summary>
    /// HTTP bootstrap client for classic match & friend room ticket acquisition.
    /// Uses UnityWebRequest so all 5 platforms (PC/Android/iOS/WebGL/WeChat Mini-Game) share one path.
    /// </summary>
    public sealed class DdzHttpClient
    {
        private readonly string _baseUrl;

        public DdzHttpClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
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

        private IEnumerator PostJson(string path, string json, Action<MatchTicketResponse, string> onDone)
        {
            byte[] raw = Encoding.UTF8.GetBytes(json);
            using (var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST))
            {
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
