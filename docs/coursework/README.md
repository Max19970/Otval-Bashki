# Курсовой проект: «Методы оптимизации игровых проектов»

Оптимизация производительности и ресурсов проекта «Отвал Башки» (Unity 6000.6.11f1, URP 3D, Windows x64).  
**Трек А** — собственный игровой проект.

## Материалы

- [`optimization_report.pdf`](optimization_report.pdf) / [`optimization_report.docx`](optimization_report.docx) — пояснительная записка (28 стр., оформление по ГОСТ 7.32–2017, титульный лист, задание, таблицы, графики, листинги кода и данные Unity Profiler)
- [`optimization_defense.pdf`](optimization_defense.pdf) / [`optimization_defense.pptx`](optimization_defense.pptx) — презентация к защите (10 слайдов)
- **Видео-защита курсового проекта (~5 мин):** [смотреть на Google Диске](https://drive.google.com/file/d/1YOZnJhYzQygsGsIjo_B1KNOfUcZlqHlg/view?usp=sharing)
- [`measurements/`](measurements/) — JSON-отчёты стенда `Assets/Perf/PerfBenchmark.cs` (базовые и контрольные прогоны «до» и «после», A/B-пробы подсистем) и нативные бинарные дампы Unity Profiler `.raw` ([`measurements/profiler/`](measurements/profiler/))
- **Релизные сборки Windows x64:** раздел [Releases (`after-optimization`)](https://github.com/Max19970/Otval-Bashki/releases/tag/after-optimization) — `OtvalBashki_before.zip` (59,5 МБ) и `OtvalBashki_after.zip` (50,1 МБ)

## Состояния проекта в Git

| Тег | Коммит | Описание |
|---|---|---|
| `before-optimization` | `06c7946` | базовое состояние «до» (с встроенным стендом `PerfBenchmark`) |
| `after-optimization` | `6cd7d37` | состояние «после» (оптимизации CPU/скриптов, памяти и `ManagedStrippingLevel.Medium`) |

## Методика замеров

Стенд `PerfBenchmark` запускается ключом `-perfbench <файл.json>`: загружает сцену `Main`, выдерживает 5 с прогрева и 20 с собирает показатели на едином сценарии (FPS, время кадра среднее/p50/p95/p99, 1% low FPS, draw calls, setPass, треугольники, аллокации, память, время загрузки) в JSON-отчёт.  
Условия: AMD Ryzen 5 3600, NVIDIA RTX 3060 Ti, 32 ГБ ОЗУ, Windows 11, релизная сборка Windows x64, 1920×1080, пресет PC, vSync off.  
Изолированные A/B-пробы выполнялись ключом `-perfoff <ТипКомпонента>`. Для каждого состояния проведено по 3 прогона.

## Результаты (сцена `Main`, 1920×1080, 20 с)

| Метрика | До (3× ср.) | После (3× ср.) | Δ (3× ср.) | До → После (фин. прогоны) |
|---|---:|---:|---:|---:|
| Средний FPS | 394,5 | 561,6 | **+42,4%** | 400,2 → 563,6 (+40,8%) |
| 1% низких FPS (1% low) | 75,7 | 187,4 | **+147,8%** | 76,0 → 186,3 (+145,1%) |
| Среднее время кадра, мс | 2,54 | 1,78 | **−29,8%** | 2,50 → 1,77 (−29,0%) |
| Медиана времени кадра (p50), мс | 2,33 | 1,56 | **−33,0%** | 2,31 → 1,56 (−32,5%) |
| 99-й процентиль (p99), мс | 11,89 | 4,82 | **−59,4%** | 11,81 → 4,84 (−59,0%) |
| Выделенная память (`Total Allocated`), МБ | 361,1 | 334,8 | **−7,3%** | 363,1 → 337,4 (−7,1%) |
| Управляемая куча (`Mono Used`), МБ | 4,33 | 4,06 | **−6,1%** | 4,37 → 4,05 (−7,4%) |
| Размер релизной Windows-сборки, МБ | 142,5 | 115,6 | **−18,9%** | 142,5 → 115,6 (−26,9 МБ) |

## Реализованные оптимизации (3 направления)

1. **CPU и скрипты (`8295821`):**
   - `TextAnimator.cs`: кэширование базовых вершин (`RebuildBaseVertices` только при смене текста), точечное обновление `UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices)` вместо `UpdateGeometry()`, ограничение частоты обновления эффекта до 30 Гц.
   - `PS1StyleController.cs`: убран дублирующий вызов `Apply()` из `Update()` в режиме Play Mode (профиль уже применяется в `OnBeginCameraRendering`).
   - `PostProcessIntensityService.cs`: кэширование `lastAppliedT` / `lastAppliedPulse` и пропуск избыточных вызовов `Override()` URP Volume.
   - `InteractionTargetResolver.cs`: замена `Physics.OverlapSphere` на `Physics.OverlapSphereNonAlloc` со статическим буфером на 64 коллайдера (0 аллокаций).
2. **Память (`8295821`, `6cd7d37`):** отказ от ежекадровой пересборки мешей TMP и аллокаций коллайдеров + сокращение загружаемых сборок Mono (`−7,3%` Total Allocated, `−6,1%` Mono Used).
3. **Сборка и билд (`6cd7d37`):** включён `ManagedStrippingLevel.Medium` для Standalone Windows x64 в `BuildCoursework.cs` и `ProjectSettings.asset` при активном `stripEngineCode` (`−18,9%` размера сборки).
