using System;

[Serializable]
public class ServerInfo
{
    public string id;
    public string nombre;
    public string ip;
    public int puerto;
    public string region;
    public int jugadores_actuales;
    public int jugadores_max;
    public string mapa;
    public string version;
    public bool online;
    public long lastSeen;
    public string platform;
}

[Serializable]
public class ServerListResponse
{
    public bool ok;
    public int total;
    public ServerInfo[] servers;
    public string error;
}

[Serializable]
public class JoinTicketRequest
{
    public string serverId;
}

[Serializable]
public class JoinTicketResponse
{
    public bool ok;
    public string ticket;
    public string ip;
    public int puerto;
    public long expiresAt;
    public string error;
}