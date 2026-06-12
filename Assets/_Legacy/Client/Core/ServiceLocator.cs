using System;
using System.Collections.Generic;
using UnityEngine;

namespace Legacy.Client.Core
{
    public class ServiceLocator : MonoBehaviour
    {
        public static ServiceLocator Instance { get; private set; }

        private readonly Dictionary<Type, object> _services = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);   // <- ESTO ES LO CRÍTICO

            // Aquí NO registres servicios concretos ya que eso lo hace ClientServiceConfigurator
        }

        public void Register<TService>(TService impl) where TService : class
        {
            var type = typeof(TService);
            _services[type] = impl;
        }

        public TService Resolve<TService>() where TService : class
        {
            var type = typeof(TService);
            return _services.TryGetValue(type, out var impl)
                ? impl as TService
                : null;
        }

        public bool TryResolve<TService>(out TService service) where TService : class
        {
            var type = typeof(TService);
            if (_services.TryGetValue(type, out var impl))
            {
                service = impl as TService;
                return true;
            }

            service = null;
            return false;
        }
    }
}