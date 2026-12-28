# Отвал Башки (Otval Bashki)

Короткий психологический хоррор от первого лица в антураже кофейни в эстетике PS1 (Unity 6000.6.11f1, URP 3D, Windows x64 / WebGL).

## Курсовой проект — «Методы оптимизации игровых проектов» (МОИП)

Все материалы курсового проекта (трек А — собственный проект) собраны в папке [`docs/coursework/`](docs/coursework/):

- **Пояснительная записка (27 стр., ГОСТ 7.32–2017):** [`docs/coursework/optimization_report.pdf`](docs/coursework/optimization_report.pdf) ([`.docx`](docs/coursework/optimization_report.docx))
- **Презентация к защите (10 слайдов):** [`docs/coursework/optimization_defense.pdf`](docs/coursework/optimization_defense.pdf) ([`.pptx`](docs/coursework/optimization_defense.pptx))
- **Данные профилирования (`PerfBenchmark`, 19 JSON-прогонов и A/B-проб):** [`docs/coursework/measurements/`](docs/coursework/measurements/)
- **Сводка методики и результатов:** [`docs/coursework/README.md`](docs/coursework/README.md)
- **Релизные сборки Windows x64 («до» и «после»):** [GitHub Releases (`after-optimization`)](https://github.com/Max19970/Otval-Bashki/releases/tag/after-optimization) — `OtvalBashki_before.zip` и `OtvalBashki_after.zip`
- **Теги состояний в Git:** `before-optimization` (`06c7946`) и `after-optimization` (`6cd7d37`)

## Requirements

- Unity `6000.6.11f1` (URP 3D)

## Getting started

1. Clone the repository.
2. Open the project folder in Unity Hub (`6000.6.11f1`).
3. Let Unity restore packages from `Packages/manifest.json`.
4. Scene flow: `Assets/Localization/Scenes/Settings.unity` → `Assets/Scenes/Menu.unity` → `Assets/Scenes/Loading.unity` → `Assets/Scenes/Main.unity`.

## Repository notes

Generated Unity folders such as `Library`, `Temp`, `Logs`, and user-local IDE settings are ignored. Source assets, `Packages`, `ProjectSettings`, and `docs` are tracked in Git.
