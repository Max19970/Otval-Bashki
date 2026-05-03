using System;

namespace Otval.Cutscenes
{
    public interface IPlayerControlLock
    {
        bool IsLocked { get; }
        IDisposable Acquire();
    }
}
