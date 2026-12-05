# AFKTOOL — заметка для будущего себя

Дата: 05.12.2026  
Версия: **3.0**  
Проект: `C:\Users\mzknt\Desktop\afktool_project`  
Стек: **C# / WPF / .NET 10**, Windows 10/11 x64.

---

## Текущее состояние на момент заметки

- `dist\AFKTOOL.exe` собран **05.12.2026 20:54**, Release, self-contained.
- В `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` может быть запись
  `AFKTOOL` = `"C:\...\dist\AFKTOOL.exe" --autostart`. Если автозапуск не нужен —
  выключи его в настройках или удали значение.
- Настройки в `%APPDATA%\AFKTOOL\settings.json`; новые поля при отсутствии
  берут значения по умолчанию.
- Git-репозитория в папке нет.
- Python-файлов и Python-сборки в папке нет.

---

## TL;DR

- Python-версия полностью удалена. В папке только C# WPF.
- Готовая сборка: `dist\AFKTOOL.exe` (Release, self-contained, ~65 МБ).
- Release требует **права администратора** (UAC).
- Сборка: `build_wpf.bat` или `dotnet publish`.
- Настройки: `%APPDATA%\AFKTOOL\settings.json`.
- Закрытие окна **сворачивает в трей**, выход — через меню трея.
- Горячие клавиши: `F2` старт/стоп, `F3` пауза, `F4` оверлей, `Ctrl+Alt+Shift+Q` паник-стоп.
- В настройках: автозапуск, «открывать свёрнутой», язык RU/EN, оверлей, горячие клавиши, экспорт/импорт.

---

## Структура

```
afktool_project/
├── AFKTOOL.WPF/
│   ├── App.xaml / App.xaml.cs        # глобальный перехват ошибок -> %APPDATA%\AFKTOOL\crash.log
│   ├── MainWindow.xaml / .cs         # UI, движок, трей, оверлей, горячие клавиши
│   ├── OverlayWindow.xaml / .cs      # мини-оверлей поверх игры
│   ├── Controls/
│   │   ├── SwitchRow.xaml/.cs        # строка с переключателем
│   │   ├── NumberBox.xaml/.cs        # поле с −/+
│   │   ├── SegmentedControl.xaml/.cs # сегментированный выбор
│   │   └── KeyCaptureBox.xaml/.cs    # ввод клавиш нажатием
│   ├── Dialogs/
│   │   ├── SettingsDialog.xaml/.cs   # настройки, автозапуск, язык, оверлей, хоткеи, экспорт/импорт
│   │   ├── PresetDialog.xaml/.cs     # создание пресета
│   │   ├── HotkeyDialog.xaml/.cs     # запись сочетания
│   │   └── ConfirmDialog.xaml/.cs    # тёмное подтверждение
│   ├── Models/
│   │   ├── Settings.cs               # модель настроек
│   │   └── Presets.cs                # встроенные/пользовательские пресеты
│   ├── Services/
│   │   ├── NativeMethods.cs          # WinAPI: SendInput, окна, hotkeys, tray, DWM, стили
│   │   ├── SettingsStore.cs          # JSON load/save/export/import, миграции
│   │   ├── AutostartService.cs       # HKCU\...\Run, аргумент --autostart
│   │   ├── TrayIconService.cs        # Shell_NotifyIcon
│   │   ├── HotkeySpec.cs             # парсинг/форматирование hotkey
│   │   ├── ScanCodes.cs              # скан-коды и подписи
│   │   ├── LocalizationService.cs    # runtime-перевод RU<->EN
│   │   └── AdminService.cs           # проверка админа и перезапуск
│   ├── Themes/Theme.xaml             # палитра, стили, тёмное контекстное меню
│   ├── app.manifest                  # Release: requireAdministrator
│   ├── app.debug.manifest            # Debug: asInvoker
│   └── afktool.ico
├── dist/AFKTOOL.exe                  # готовая сборка
├── build_wpf.bat                     # публикация self-contained exe
├── preview_wpf.png                   # скриншот
└── README.md
```

---

## Сборка

Debug (без UAC, для разработки):

```
dotnet build AFKTOOL.WPF\AFKTOOL.WPF.csproj -c Debug
```

Release (с UAC, self-contained):

```
dotnet publish AFKTOOL.WPF\AFKTOOL.WPF.csproj -c Release -r win-x64 ^
  --self-contained true -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true ^
  -p:DebugType=None -p:DebugSymbols=false
```

Или просто `build_wpf.bat`.

Готовый файл после publish:

```
AFKTOOL.WPF\bin\Release\net10.0-windows\win-x64\publish\AFKTOOL.exe
```

Скрипт `build_wpf.bat` копирует его в `dist\AFKTOOL.exe`.

**Важно:** `app.manifest` (Release) = `requireAdministrator`, `app.debug.manifest`
(Debug) = `asInvoker`. Это задано условием в `.csproj`.

---

## Что уже работает

- Тёмный интерфейс, вкладки, сегменты, фиксированное окно.
- Компактный режим.
- Ввод клавиш нажатием.
- Пресеты:
  - встроенные;
  - создание своих;
  - удаление любых;
  - возврат удалённых встроенных кнопкой ↺;
  - прокрутка списка.
- Движок: клавиатура/мышь, интервалы, удержание, обратные клавиши,
  «вместе/независимо», задержка мыши.
- Привязка к окну игры, возврат прошлого окна.
- Пауза/продолжение.
- Тест одного цикла.
- «Не давать компьютеру уснуть».
- Автосохранение настроек.
- Язык RU/EN (runtime-словарь).
- Автозапуск с Windows через `HKCU\...\Run` + аргумент `--autostart`.
- «Открывать свёрнутой»: при автозапуске окно скрывается в трей.
- Трей-иконка и меню: показать, старт/стоп, пауза, настройки, выход.
- Закрытие окна = скрыть в трей; выход только через трей.
- Мини-оверлей: topmost, click-through, справа сверху.
- Несколько горячих клавиш (F2/F3/F4/panic).
- Автостоп при потере фокуса/закрытии игры (переключатель на вкладке «Ещё»).
- Экспорт/импорт настроек и пресетов в JSON.
- Глобальный перехват исключений с логом `%APPDATA%\AFKTOOL\crash.log`.

---

## Важные технические детали

### Трей

- Создаётся в `Window_SourceInitialized`: `TrayIconService`.
- Callback: `NativeMethods.WM_TRAYICON` (`0x8001`).
- Меню — WPF `ContextMenu` со стилями `DarkContextMenu` / `DarkMenuItem`.
- `Window_Closing`: если `_exiting == false` — `e.Cancel = true; HideToTray()`.
- Для настоящего выхода использовать `ExitApplication()` (ставит `_exiting = true`).
- **Не вызывай `Close()` для выхода** — окно просто скроется в трей.

### Оверлей

- `OverlayWindow` — отдельное topmost-окно, не owner главного.
- В `SourceInitialized` добавляются `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`.
- Позиция: правый верхний угол primary screen.
- Обновляется через `UpdateOverlayFromUi()`.
- Включение: `_settings.OverlayEnabled`, `ApplyOverlayVisibility()`, `ToggleOverlay()`.

### Горячие клавиши

- `RegisterHotkeys()` регистрирует все 4; `UnregisterHotkeys()` снимает все.
- **Не используй старые `RegisterHotkey` / `UnregisterHotkey` — их больше нет.**
- Перед модальными диалогами и вводом клавиш — `UnregisterHotkeys()`,
  после — `RegisterHotkeys()`.
- `WndProc` обрабатывает `WM_HOTKEY` по ID:
  - `HotkeyToggleId` — старт/стоп;
  - `HotkeyPauseId` — пауза/продолжить;
  - `HotkeyPanicId` — паник-стоп;
  - `HotkeyOverlayId` — оверлей.
- Если хоткей занят, показывается сообщение; остальные всё равно регистрируются.

### Автозапуск

- `AutostartService` пишет в `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`:
  `"путь\AFKTOOL.exe" --autostart`.
- `MainWindow` проверяет `--autostart` и `_settings.StartMinimized`.
- При автозапуске с включённой настройкой — `HideToTray()`.
- При ручном запуске окно открывается нормально.
- При входе в Windows будет UAC, потому что Release требует админа.
- Если нужен **тихий** автозапуск без UAC — переделать на Task Scheduler
  (`schtasks /Create /SC ONLOGON /RL HIGHEST` или COM Task Scheduler).

### Настройки

- `%APPDATA%\AFKTOOL\settings.json`.
- Поля в snake_case через `JsonNamingPolicy.SnakeCaseLower`.
- `SettingsStore.Normalize` мигрирует старые подписи и чистит пресеты.
- Экспорт/импорт — те же JSON-методы.
- `custom_presets`: `[{ "name": "...", "values": { ... } }]`.
- `deleted_presets`: имена удалённых встроенных.
- Новые поля: `language`, `autostart`, `start_minimized`, `overlay_enabled`,
  `auto_stop`, `pause_hotkey`, `panic_hotkey`, `overlay_hotkey`.

### Локализация

- `LocalizationService` — словарь русский -> английский + обратный.
- `Apply(root)` обходит дерево:
  - `TextBlock.Text` (кроме data-bound);
  - `ContentControl.Content` (строки);
  - `TabItem.Header`;
  - `SwitchRow.Label/Hint`;
  - `NumberBox.Suffix`;
  - `ToolTip`.
- Для динамических сообщений `SetStatus`/`ShowInfo` вызывают `Tr`.
- Для строк с подстановкой — `TrFormat`.
- **Если добавляешь новую надпись — добавь её в словарь `English`.**
- Если текст в XAML, `Apply` переведёт его автоматически.
- Если текст в bound TextBlock — переводи источник (DP или `DisplayName`).

### Тема

- `DarkScrollBar` должен быть объявлен **до** `DarkComboBox` в `Theme.xaml`.
  Иначе при открытии ComboBox был `XamlParseException` (уже исправлено).
- Не возвращай forward-ссылки `StaticResource` на стили, объявленные ниже.

---

## Что проверено

- Запуск Debug и Release-сборки.
- Автозапуск: запись `--autostart`, удаление записи.
- Старт свёрнутой в трей с `--autostart`; ручной запуск — обычный.
- Трей-меню (через `WM_TRAYICON`), скрытие в трей по X.
- Оверлей: появляется справа сверху, click-through.
- `F2`, `F3`, `F4`, `Ctrl+Alt+Shift+Q` — работают.
- Экспорт/импорт через `SettingsStore` — проверено отдельным тестом.
- Переключение языка RU/EN.
- Пресеты: создание, удаление, восстановление, прокрутка.
- ComboBox окон и тёмный список.
- Пауза/продолжение, тест, старт/стоп.

---

## Что стоит проверить вручную

1. **Ввод клавиш нажатием** и **запись хоткея** — в среде разработки не было
   нормального foreground-фокуса, тестировал только логику/UI. Проверь на
   обычном рабочем столе.
2. **Автостоп** с реальной игрой: свернуть игру/переключиться в браузер —
   должен остановиться.
3. **Экспорт/импорт через кнопки в настройках** (нативные Save/Open dialogs).
4. **Трей-иконка на разных ПК** — может уехать в overflow-меню Windows.
5. **Оверлей на нескольких мониторах** — сейчас позиционируется по primary screen.
6. **UAC при автозапуске** — ожидаемо; если нужно без него, Task Scheduler.

---

## Известные ограничения / долги

- Нет single-instance защиты. Две копии могут конфликтовать за хоткеи.
- Нет code signing: SmartScreen/антивирус могут ругаться.
- Нет автообновления.
- Оверлей фиксирован справа сверху; нельзя перетащить.
- Оверлей только на primary monitor.
- Автозапуск через Run даёт UAC при входе.
- Английская локализация базовая: часть динамических/редких сообщений может
  остаться на русском.
- Автостоп работает только при включённой привязке к окну.
- Нет process-based автоопределения игры (только поиск по заголовку окна).
- `MainWindow.xaml.cs` большой; при дальнейшем росте стоит вынести движок
  в отдельный `Engine`-класс.

---

## Идеи на будущее

- Task Scheduler для тихого автозапуска.
- Single-instance Mutex.
- Автопрофили по процессу игры.
- Idle-детект (`GetLastInputInfo`): работать только когда пользователь отошёл.
- Позиция/перетаскивание оверлея, выбор монитора.
- Balloon-уведомления трея.
- Редактор последовательностей действий.
- Рандомизация интервалов/движения.
- Статистика и история циклов.
- Автообновление.
- Code signing.
- Полная локализация всех сообщений.

---

## Если что-то сломалось

1. Смотри `%APPDATA%\AFKTOOL\crash.log`.
2. Проверь порядок ресурсов в `Theme.xaml`.
3. Проверь, что модальные окна не оставили хоткеи снятыми:
   `RegisterHotkeys()` должен вызываться в `finally`.
4. Проверь, что `ExitApplication()` используется для выхода, а не `Close()`.
5. Пересобери Debug и запусти с `--autostart` для проверки трея/свёрнутого старта.

Удачи, будущий я. Не ломай трей и не добавляй Python обратно. 🙂
