using UnityEngine;

public class FloatingMenuObject : MonoBehaviour
{
    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 30f; // Скорость вращения в градусах в секунду

    [Header("Floating (Покачивание)")]
    [SerializeField] private float floatAmplitude = 10f; // Размах движения вверх-вниз (для UI обычно нужны значения больше)
    [SerializeField] private float floatFrequency = 2f;  // Скорость покачивания

    [Header("Pulsing (Пульсация)")]
    [SerializeField] private float pulseAmplitude = 0.05f; // Насколько сильно меняется масштаб
    [SerializeField] private float pulseFrequency = 1.5f;  // Скорость пульсации

    private Vector3 _startPosition;
    private Vector3 _startScale;
    private float _timeOffset;

    private void Start()
    {
        // Запоминаем начальные значения, чтобы отталкиваться от них
        _startPosition = transform.localPosition;
        _startScale = transform.localScale;
        
        // Случайное смещение по времени, чтобы кофе и сироп не двигались абсолютно синхронно
        _timeOffset = Random.Range(0f, 100f);
    }

    private void Update()
    {
        // Используем unscaledTime, чтобы анимация работала даже если игра на паузе (Time.timeScale = 0)
        float time = Time.unscaledTime + _timeOffset;

        // 1. Вращение по оси Y
        transform.Rotate(0, rotationSpeed * Time.unscaledDeltaTime, 0);

        // 2. Движение вверх-вниз (с использованием синусоиды)
        float newY = _startPosition.y + Mathf.Sin(time * floatFrequency) * floatAmplitude;
        transform.localPosition = new Vector3(transform.localPosition.x, newY, transform.localPosition.z);

        // 3. Пульсация размера (тоже через синусоиду)
        float scaleOffset = Mathf.Sin(time * pulseFrequency) * pulseAmplitude;
        transform.localScale = _startScale + new Vector3(scaleOffset, scaleOffset, scaleOffset);
    }
}
