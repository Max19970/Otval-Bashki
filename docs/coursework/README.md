# Курсовой проект: «Методы оптимизации игровых проектов»

Оптимизация производительности проекта «Отвал Башки» (Unity 6000.6.11f1, URP, Windows x64).
Трек А — собственный проект.

## Материалы

- `optimization_report.pdf` / `.docx` — пояснительная записка (19 стр.)
- `optimization_defense.pdf` — презентация к защите (9 слайдов)
- `measurements/` — JSON-отчёты стенда `Assets/Perf/PerfBenchmark.cs` («до» и «после»)
- Сборки: раздел Releases — `OtvalBashki_before.zip`, `OtvalBashki_after.zip`

## Состояния проекта

| Тег | Что это |
|---|---|
| `before-optimization` | состояние «до» (плюс стенд PerfBenchmark) |
| `after-optimization` | состояние «после» (оптимизации + managed stripping) |

## Методика

Стенд `PerfBenchmark` запускается ключом `-perfbench <файл.json>`: загружает сцену `Main`,
5 с прогрева, 20 с замера, пишет JSON (FPS, время кадра p50/p95/p99, 1% low, draw calls,
setPass, GC-аллокации, память, время загрузки). Условия: Ryzen 5 3600, RTX 3060 Ti, 32 ГБ,
Windows 11, 1920×1080, quality PC, vSync off. A/B-пробы: `-perfoff <ТипКомпонента>`.

## Результаты (финальные прогоны, сцена Main)

| Метрика | До | После | Δ |
|---|---|---|---|
| Средний FPS | 400,2 | 563,6 | +40,8 % |
| 1 % low FPS | 76,0 | 186,3 | +145 % |
| Среднее время кадра | 2,50 мс | 1,77 мс | −29 % |
| p99 времени кадра | 11,81 мс | 4,84 мс | −59 % |
| Выделено памяти | 363,1 МБ | 337,4 МБ | −7,1 % |
| Размер Windows-сборки | 142,5 МБ | 115,6 МБ | −18,9 % |

## Что изменено

1. **CPU и скрипты.** `TextAnimator` (TMP): кэш базовых вершин (ForceMeshUpdate — один раз на изменение
   текста), `UpdateVertexData(Vertices)` вместо `UpdateGeometry()`, обновление 30 Гц.
   `PS1StyleController`: убран дублирующий `Apply()` из `Update()` (остался `OnBeginCameraRendering`).
   `PostProcessIntensityService`: пропуск `Override()` при неизменных значениях.
   `InteractionTargetResolver`: `Physics.OverlapSphere` → `OverlapSphereNonAlloc` (общий буфер, 0 аллокаций).
2. **Сборка и билд.** Managed code stripping (Medium) → размер сборки −18,9 %.
3. **Память.** −7,1 % общей выделенной памяти, Mono used 4,37 → 4,05 МБ.
