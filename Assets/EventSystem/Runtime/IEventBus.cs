using System;
using R3;

namespace Otval.Events
{
    public interface IEventBus
    {
        void Publish<TEvent>(TEvent gameEvent)
            where TEvent : IGameEvent;

        IDisposable Subscribe<TEvent>(Action<TEvent> handler)
            where TEvent : IGameEvent;

        Observable<TEvent> Observe<TEvent>()
            where TEvent : IGameEvent;
    }
}
