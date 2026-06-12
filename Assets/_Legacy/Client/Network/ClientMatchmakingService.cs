using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Legacy.Client.Core;
using Legacy.Client.Auth;
using Legacy.Client.Config;

namespace Legacy.Client.Network
{
    public class ClientMatchmakingService
    {
        private readonly ClientAuthService _auth;
        private readonly NetworkSettings _network;

        public ClientMatchmakingService(ClientAuthService auth, NetworkSettings network)
        {
            _auth = auth;
            _network = network;
        }

        public async Task<JoinTicketResponse> RequestJoinTicketAsync(string serverId)
        {
            if (_auth == null || !_auth.IsLoggedIn)
                throw new Exception("El usuario no está autenticado.");

            var body = JsonUtility.ToJson(new JoinTicketRequest { serverId = serverId });

            using var request = new UnityWebRequest(_network.JoinTicketEndpoint, "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {_auth.AccessToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.result != UnityWebRequest.Result.Success)
                throw new Exception($"Join ticket error: {request.responseCode} - {request.error}");

            var response = JsonUtility.FromJson<JoinTicketResponse>(request.downloadHandler.text);
            if (response == null || !response.ok)
                throw new Exception(response?.error ?? "No se pudo generar el join ticket.");

            return response;
        }

        [Serializable]
        private class JoinTicketRequest
        {
            public string serverId;
        }
    }

    [Serializable]
    public class JoinTicketResponse
    {
        public bool ok;
        public string ticket;
        public string serverId;
        public int expiresIn;
        public string error;
    }
}