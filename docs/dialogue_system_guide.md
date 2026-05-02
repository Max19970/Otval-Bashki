# 🎭 Dialogue System — Руководство

## Архитектура

```mermaid
graph TD
    subgraph Data ["📦 Data Layer (ScriptableObjects)"]
        DD[DialogueData SO]
        DL[DialogueLine]
        AP[ActorProfile SO]
        TE[TextEffect enum]
    end

    subgraph Core ["⚙️ Core Logic"]
        DM[DialogueManager]
        TA[TextAnimator]
    end

    subgraph UI ["🖥️ UI Layer"]
        DUI[DialogueUI]
        CI[Continue Indicator]
    end

    subgraph Input ["🎮 Input"]
        DIH[DialogueInputHandler]
    end

    subgraph Events ["📡 Events"]
        DSE[DialogueStartedEvent]
        DLCE[DialogueLineChangedEvent]
        DEE[DialogueEndedEvent]
    end

    subgraph Integration ["🔗 Integration"]
        SDA[StartDialogueAction]
        DT[DialogueTrigger]
    end

    DD --> DL
    DL --> TE
    DD --> DM
    AP --> DUI
    DM --> DUI
    DM --> TA
    DIH --> DM
    DM --> DSE
    DM --> DLCE
    DM --> DEE
    SDA --> DM
    DT --> DM
```

## Структура файлов

```
Assets/DialogueSystem/
└── Runtime/
    ├── DialogueSystem.Runtime.asmdef
    ├── Data/
    │   ├── DialogueLine.cs          — Одна реплика
    │   ├── DialogueData.cs          — SO: контейнер диалога
    │   ├── ActorProfile.cs          — SO: портрет + цвет имени
    │   └── TextEffect.cs            — Enum эффектов текста
    ├── Core/
    │   ├── DialogueManager.cs       — Главный менеджер
    │   └── TextAnimator.cs          — Анимация вершин TMP
    ├── UI/
    │   └── DialogueUI.cs            — Привязка к UI элементам
    ├── Input/
    │   └── DialogueInputHandler.cs  — Чтение InputSystem
    ├── Events/
    │   └── DialogueEvents.cs        — EventBus события
    ├── Integration/
    │   └── StartDialogueAction.cs   — InteractionAction мост
    └── Triggers/
        └── DialogueTrigger.cs       — Простой триггер диалога
```

## Как создать данные диалога

### 1. Создать ActorProfile (необязательно)
`Assets → Create → Otval/Dialogue/Actor Profile`

| Поле | Описание |
|------|----------|
| Actor Name | Имя, совпадающее с `speakerName` в реплике |
| Portrait | Спрайт портрета |
| Name Color | Цвет имени в UI |

### 2. Создать DialogueData
`Assets → Create → Otval/Dialogue/Dialogue Data`

Каждый элемент массива `Lines` — это одна реплика:

| Поле | Описание |
|------|----------|
| Speaker Name | Имя говорящего |
| Text | Текст реплики (многострочный) |
| Type Speed | Скорость печати (символов/сек). 0 = используется default |
| Effect | Текстовый эффект (None, Wobble, Shake, etc.) |
| On Line Finished | UnityEvent — срабатывает после показа строки |

## Настройка сцены

### Минимальный сетап

1. **Создай пустой GameObject** → назови `DialogueSystem`
2. Добавь компоненты:
   - `DialogueManager` — ядро системы
   - `DialogueInputHandler` — привяжи InputActionAsset и укажи action map/action names
   - `DialogueUI` — привяжи CanvasGroup панели, TMP тексты, портрет

3. **Настрой Canvas:**
   - Panel с `CanvasGroup` (для fade)
   - `TextMeshProUGUI` для имени говорящего
   - `TextMeshProUGUI` для текста диалога + компонент `TextAnimator`
   - `Image` для портрета
   - GameObject-индикатор "нажми чтобы продолжить"

### Иерархия Canvas (пример)

```
Canvas
└── DialoguePanel (CanvasGroup)
    ├── PortraitImage (Image)
    ├── SpeakerName (TextMeshProUGUI)
    ├── DialogueText (TextMeshProUGUI + TextAnimator)
    └── ContinueIndicator (GameObject с анимацией)
```

## Способы запуска диалога

### Вариант A: Через систему Interaction
Добавь `StartDialogueAction` как sibling/child компонент к `Interactable`:
- Назначь `DialogueData`
- Опционально включи `oneShot`

### Вариант B: Через DialogueTrigger
Повесь `DialogueTrigger` на любой GameObject:
- Назначь `DialogueData`
- Можно вызвать `Play()` из UnityEvent, анимации, другого скрипта
- `playOnStart = true` запустит диалог при старте сцены

### Вариант C: Из кода
```csharp
dialogueManager.StartDialogue(myDialogueData);
```

## Интеграция с другими системами

### Блокировка движения игрока
Подпишись на EventBus:
```csharp
GameEventBus.Subscribe<DialogueStartedEvent>(e => DisableMovement());
GameEventBus.Subscribe<DialogueEndedEvent>(e => EnableMovement());
```

### Проверка состояния
```csharp
if (dialogueManager.IsDialogueActive)
{
    // не давать стрелять, двигаться, etc.
}
```

### Запуск событий на конкретной реплике
В инспекторе `DialogueData` → конкретная строка → `On Line Finished`:
- Спавн объекта
- Активация квеста
- Проигрыш звука
- Что угодно через UnityEvent

## Текстовые эффекты

| Эффект | Описание |
|--------|----------|
| `None` | Без анимации |
| `Wobble` | Синусоидальное покачивание по вертикали |
| `Shake` | Шум Perlin — лёгкая дрожь |
| `PerLetterShake` | Случайная дрожь побуквенно (интенсивная) |
| `WaveX` | Горизонтальная волна |
| `Bounce` | Прыгающие буквы |

> [!TIP]
> Эффект задаётся **на каждую реплику отдельно** — можно сделать, чтобы злодей говорил с `Shake`, а обычный NPC с `None`.

## Организация данных — рекомендации

```
Assets/DialogueSystem/
├── Data/               ← SO-ассеты
│   ├── Actors/
│   │   ├── Actor_Player.asset
│   │   ├── Actor_Merchant.asset
│   │   └── Actor_Villain.asset
│   └── Dialogues/
│       ├── Chapter1/
│       │   ├── Dlg_Intro.asset
│       │   └── Dlg_MeetMerchant.asset
│       └── Chapter2/
│           └── Dlg_BossTaunt.asset
└── Runtime/            ← Код (уже создан)
```

> [!IMPORTANT]
> Создай папку `Data` внутри `DialogueSystem` и организуй SO-ассеты по главам/зонам. Это масштабируется лучше, чем хранение в одной папке.
