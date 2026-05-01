using UnityEngine;

namespace Otval.Events
{
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class EventSystemBootstrapper : MonoBehaviour
    {
        [SerializeField] private bool dontDestroyOnLoad = true;

        private void Awake()
        {
            if (GameEventBus.IsInitialized)
            {
                Destroy(gameObject);
                return;
            }

            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            GameEventBus.Initialize(new R3EventBus());
        }

        private void OnDestroy()
        {
            GameEventBus.Reset();
        }
    }
}
