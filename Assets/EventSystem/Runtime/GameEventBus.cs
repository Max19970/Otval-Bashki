using System;
using R3;

namespace Otval.Events
{
    public static class GameEventBus
    {
        private static IEventBus instance;

        public static bool IsInitialized => instance != null;

        public static IEventBus Instance
        {
            get
            {
                if (instance == null)
                {
                    throw new InvalidOperationException("Game event bus is not initialized.");
                }

                return instance;
            }
        }

        public static void Initialize(IEventBus eventBus)
        {
            if (eventBus == null)
            {
                throw new ArgumentNullException(nameof(eventBus));
            }

            if (instance != null)
            {
                throw new InvalidOperationException("Game event bus is already initialized.");
            }

            instance = eventBus;
        }

        public static void Reset()
        {
            if (instance is IDisposable disposable)
            {
                disposable.Dispose();
            }

            instance = null;
        }

        public static void Publish<TEvent>(TEvent gameEvent)
            where TEvent : IGameEvent
        {
            Instance.Publish(gameEvent);
        }

        public static IDisposable Subscribe<TEvent>(Action<TEvent> handler)
            where TEvent : IGameEvent
        {
            return Instance.Subscribe(handler);
        }

        public static Observable<TEvent> Observe<TEvent>()
            where TEvent : IGameEvent
        {
            return Instance.Observe<TEvent>();
        }
    }
}
