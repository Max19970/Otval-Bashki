using System;
using System.Collections.Generic;
using R3;

namespace Otval.Events
{
    public sealed class R3EventBus : IEventBus, IDisposable
    {
        private readonly object gate = new object();
        private readonly Dictionary<Type, IEventStream> streams = new Dictionary<Type, IEventStream>();
        private bool disposed;

        public R3EventBus()
        {
        }

        public void Publish<TEvent>(TEvent gameEvent)
            where TEvent : IGameEvent
        {
            ThrowIfDisposed();

            if (gameEvent == null)
            {
                throw new ArgumentNullException(nameof(gameEvent));
            }

            PublishToStreams(gameEvent);
        }

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
            where TEvent : IGameEvent
        {
            ThrowIfDisposed();

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            return GetOrCreateStream<TEvent>().Observable.Subscribe(handler);
        }

        public Observable<TEvent> Observe<TEvent>()
            where TEvent : IGameEvent
        {
            ThrowIfDisposed();
            return GetOrCreateStream<TEvent>().Observable;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;

            lock (gate)
            {
                foreach (var stream in streams.Values)
                {
                    stream.Dispose();
                }

                streams.Clear();
            }
        }

        private EventStream<TEvent> GetOrCreateStream<TEvent>()
            where TEvent : IGameEvent
        {
            var eventType = typeof(TEvent);

            lock (gate)
            {
                if (!streams.TryGetValue(eventType, out var stream))
                {
                    stream = new EventStream<TEvent>();
                    streams.Add(eventType, stream);
                }

                return (EventStream<TEvent>)stream;
            }
        }

        private void PublishToStreams(IGameEvent gameEvent)
        {
            IEventStream[] activeStreams;

            lock (gate)
            {
                activeStreams = new IEventStream[streams.Count];
                streams.Values.CopyTo(activeStreams, 0);
            }

            for (var i = 0; i < activeStreams.Length; i++)
            {
                activeStreams[i].Publish(gameEvent);
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(R3EventBus));
            }
        }

        private interface IEventStream : IDisposable
        {
            void Publish(IGameEvent gameEvent);
        }

        private sealed class EventStream<TEvent> : IEventStream
            where TEvent : IGameEvent
        {
            private readonly Subject<TEvent> subject = new Subject<TEvent>();

            public Observable<TEvent> Observable => subject;

            public void Publish(IGameEvent gameEvent)
            {
                if (gameEvent is TEvent typedEvent)
                {
                    subject.OnNext(typedEvent);
                }
            }

            public void Dispose()
            {
                subject.Dispose();
            }
        }
    }
}
