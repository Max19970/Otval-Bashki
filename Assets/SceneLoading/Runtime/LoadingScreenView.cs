using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Otval.SceneLoading
{
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private string statusFormat = "Loading {0}%";

        public void SetProgress(float progress)
        {
            float normalizedProgress = Mathf.Clamp01(progress);

            if (progressSlider != null)
            {
                progressSlider.value = normalizedProgress;
            }

            if (statusLabel != null)
            {
                statusLabel.text = string.Format(statusFormat, Mathf.RoundToInt(normalizedProgress * 100f));
            }
        }

        public void SetStatus(string status)
        {
            if (statusLabel != null)
            {
                statusLabel.text = status;
            }
        }
    }
}
