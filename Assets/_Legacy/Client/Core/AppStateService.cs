using System;
using Legacy.Shared.Core;   // Para AppState y ConnectionState

namespace Legacy.Client.Core
{
    /// <summary>
    /// Servicio que maneja estados de aplicación y conexión.
    /// </summary>
    public class AppStateService
    {
        public AppState CurrentAppState { get; private set; } = AppState.Boot;
        public ConnectionState CurrentConnectionState { get; private set; } = ConnectionState.Disconnected;

        public event Action<AppState> OnAppStateChanged;
        public event Action<ConnectionState> OnConnectionStateChanged;

        public void SetAppState(AppState newState)
        {
            if (newState == CurrentAppState)
                return;

            var old = CurrentAppState;
            CurrentAppState = newState;
            UnityEngine.Debug.Log($"[AppState] {old} -> {newState}");
            OnAppStateChanged?.Invoke(newState);
        }

        public void SetConnectionState(ConnectionState newState)
        {
            if (newState == CurrentConnectionState)
                return;

            var old = CurrentConnectionState;
            CurrentConnectionState = newState;
            UnityEngine.Debug.Log($"[ConnectionState] {old} -> {newState}");
            OnConnectionStateChanged?.Invoke(newState);
        }
    }
}