using UnityEngine;

namespace Otval.Events
{
    public static class EventSystemInitializer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (GameEventBus.IsInitialized)
            {
                return;
            }

            var gameObject = new GameObject(nameof(EventSystemBootstrapper));
            gameObject.AddComponent<EventSystemBootstrapper>();
        }
    }
}
