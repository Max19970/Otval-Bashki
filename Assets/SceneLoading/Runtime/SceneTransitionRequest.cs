using System;
using UnityEngine;

namespace Otval.SceneLoading
{
    public readonly struct SceneTransitionRequest
    {
        public const string DefaultLoadingSceneName = "Loading";
        public const float DefaultMinimumLoadingSeconds = 0.35f;

        private SceneTransitionRequest(
            string targetSceneName,
            string loadingSceneName,
            float minimumLoadingSeconds,
            bool allowSceneActivation)
        {
            TargetSceneName = targetSceneName;
            LoadingSceneName = loadingSceneName;
            MinimumLoadingSeconds = minimumLoadingSeconds;
            AllowSceneActivation = allowSceneActivation;
        }

        public string TargetSceneName { get; }

        public string LoadingSceneName { get; }

        public float MinimumLoadingSeconds { get; }

        public bool AllowSceneActivation { get; }

        public static SceneTransitionRequest Create(
            string targetSceneName,
            string loadingSceneName = DefaultLoadingSceneName,
            float minimumLoadingSeconds = DefaultMinimumLoadingSeconds,
            bool allowSceneActivation = true)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                throw new ArgumentException("Target scene name cannot be blank.", nameof(targetSceneName));
            }

            if (string.IsNullOrWhiteSpace(loadingSceneName))
            {
                throw new ArgumentException("Loading scene name cannot be blank.", nameof(loadingSceneName));
            }

            return new SceneTransitionRequest(
                targetSceneName.Trim(),
                loadingSceneName.Trim(),
                Mathf.Max(0f, minimumLoadingSeconds),
                allowSceneActivation);
        }
    }
}
