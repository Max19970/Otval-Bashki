using UnityEngine;

public class MenuBackground : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 30f;
    private void Update() => transform.Rotate(0, 0, spinSpeed * Time.unscaledDeltaTime);
}
