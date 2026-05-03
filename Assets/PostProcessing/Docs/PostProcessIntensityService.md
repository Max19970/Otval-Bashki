# 🎬 Post-Processing Intensity Service — Руководство

## Обзор

Система позволяет **плавно управлять интенсивностью пост-обработки** всей игры одним параметром `Intensity` (0–1), а также добавляет эффект **пульсации сердцебиения** на экране.

---

## Архитектура

```
PostProcessIntensityService (MonoBehaviour)
├── PS1StyleProfile          ← дизер, сканлайны, цвет
├── URP Volume               ← виньетка, зерно, хром. аберрация
└── Heartbeat Pulse          ← поверх всего, пульсация
    └── HeartbeatFOVExtension (CinemachineExtension)
        └── CinemachineCamera ← пульсация FOV
```

---

## Структура файлов

```
Assets/PostProcessing/
└── Runtime/
    ├── PostProcessing.Runtime.asmdef
    ├── PostProcessIntensityService.cs   — Главный сервис
    └── HeartbeatFOVExtension.cs         — Cinemachine расширение для FOV
```

---

## Настройка сцены

### Шаг 1: Создать GameObject

Создай пустой **GameObject** в сцене (или используй существующий менеджер).

### Шаг 2: Добавить PostProcessIntensityService

Добавь компонент **PostProcessIntensityService** и назначь в инспекторе:

| Поле | Что назначить |
|------|--------------|
| **PS1 Profile** | Твой `PS1_CameraMotion_PC` (ScriptableObject) |
| **Global Volume** | Объект сцены с компонентом `Volume` |

### Шаг 3: Убедись что Volume содержит нужные overrides

В профиле Global Volume должны быть добавлены:
- **Vignette** (override intensity)
- **Film Grain** (override intensity)
- **Chromatic Aberration** — добавится автоматически если отсутствует

### Шаг 4: Настроить Heartbeat FOV (опционально)

1. Выбери свою **CinemachineCamera** в сцене
2. **Add Extension** → `Heartbeat FOV Extension`
3. Готово — FOV будет пульсировать в такт сердцебиению

---

## Параметры в инспекторе

### Основные

| Параметр | Описание | По умолчанию |
|----------|----------|:------------:|
| **Intensity** | Общая интенсивность всех эффектов (0–1) | 0 |

### PS1 Profile — диапазоны

Каждый параметр имеет `Min` (при Intensity = 0) и `Max` (при Intensity = 1):

| Параметр | Min (0) | Max (1) | Описание |
|----------|:-------:|:-------:|----------|
| Dither Strength | 0.45 | 1.0 | Сила дизеринга |
| Scanline Strength | 0.12 | 0.5 | Сила сканлайнов |
| Color Steps | 32 | 3 | Кол-во цветовых шагов (чем меньше — грубее) |

### URP Volume — диапазоны

| Параметр | Min (0) | Max (1) | Описание |
|----------|:-------:|:-------:|----------|
| Vignette Intensity | 0.3 | 0.5 | Затемнение по краям |
| Film Grain Intensity | 0.0 | 1.0 | Плёночное зерно |

### Heartbeat Pulse

| Параметр | Описание | По умолчанию |
|----------|----------|:------------:|
| **Heartbeat Intensity** | Сила пульсации (0 = выкл) | 0 |
| **Heartbeat BPM** | Частота ударов в минуту | 72 |
| **Heartbeat Curve** | AnimationCurve — форма пульса (lub-dub) | Двойной пик |
| **Heartbeat Vignette Add** | Доп. виньетка при ударе | 0.35 |
| **Heartbeat Chromatic Aberration** | Хром. аберрация при ударе | 0.4 |
| **Heartbeat FOV Punch** | Сужение FOV в градусах при ударе | 3° |

### HeartbeatFOVExtension (на CinemachineCamera)

| Параметр | Описание | По умолчанию |
|----------|----------|:------------:|
| **FOV Punch Override** | Переопределить punch для конкретной камеры. 0 = берётся из сервиса | 0 |

---

## Использование из кода

### Базовая интенсивность

```csharp
var service = FindFirstObjectByType<PostProcessIntensityService>();

// Установить интенсивность напрямую
service.Intensity = 0.5f;

// Плавно нарастить (в Update / корутине)
service.Intensity = Mathf.MoveTowards(service.Intensity, 1f, speed * Time.deltaTime);
```

### Управление сердцебиением

```csharp
// Включить пульсацию
service.HeartbeatIntensity = 0.6f;

// Учащённое сердцебиение (паника / страх)
service.HeartbeatBPM = 120f;

// Выключить
service.HeartbeatIntensity = 0f;
```

### Подписка на изменения

```csharp
service.OnIntensityChanged += effectiveIntensity =>
{
    // effectiveIntensity = base + heartbeat
    Debug.Log($"Effective: {effectiveIntensity}");
};
```

### Доступ через статический instance

```csharp
// Из любого скрипта (для простых случаев)
var pulse = PostProcessIntensityService.ActiveInstance?.CurrentPulse ?? 0f;
```

---

## Как работает сердцебиение

### Кривая пульса

Дефолтная кривая имитирует настоящее сердцебиение — **два удара с паузой**:

```
Амплитуда
  1.0 ┤ ╱╲
      │╱  ╲   ╱╲
  0.5 ┤    ╲ ╱  ╲
      │     ╳    ╲
  0.0 ┤          ╲______________________________________
      └──────────────────────────────────────────────── Время
       lub    dub              rest (до след. цикла)
```

- **Lub** (первый удар) — амплитуда 1.0, резкий
- **Dub** (второй удар) — амплитуда 0.7, мягче
- **Rest** — пауза до следующего цикла

Кривую можно редактировать прямо в инспекторе Unity!

### Как пульс влияет на эффекты

```
Effective Intensity = clamp01(Intensity + pulse)

Vignette = lerp(min, max, effective) + pulse × vignetteAdd
ChromaticAberration = pulse × chromaticAberration
FOV = baseFOV - pulse × fovPunch
```

Пульс **добавляется** к базовой интенсивности — даже при `Intensity = 1` видно биение за счёт отдельного vignette punch, хром. аберрации и сужения FOV.

---

## Типичные сценарии

### Нарастание напряжения

```csharp
// Постепенно выкрутить эффекты + включить пульс
IEnumerator BuildTension(float duration)
{
    float elapsed = 0f;
    while (elapsed < duration)
    {
        float t = elapsed / duration;
        service.Intensity = Mathf.Lerp(0f, 0.8f, t);
        service.HeartbeatIntensity = Mathf.Lerp(0f, 0.7f, t);
        service.HeartbeatBPM = Mathf.Lerp(60f, 140f, t);
        elapsed += Time.deltaTime;
        yield return null;
    }
}
```

### Мгновенный испуг

```csharp
service.Intensity = 1f;
service.HeartbeatIntensity = 1f;
service.HeartbeatBPM = 160f;

// Через 3 секунды плавно вернуть
StartCoroutine(FadeDown(3f));
```

### Спокойное состояние

```csharp
service.Intensity = 0f;
service.HeartbeatIntensity = 0f;
```

---

## Зависимости

- **RetroPS1** — `PS1StyleProfile`
- **URP** — `Volume`, `Vignette`, `FilmGrain`, `ChromaticAberration`
- **Cinemachine 3** — `CinemachineExtension` (только для FOV)
