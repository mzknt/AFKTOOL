using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AFKTOOL.WPF.Controls;

namespace AFKTOOL.WPF.Services;

public static class LocalizationService
{
    public static string CurrentLanguage { get; private set; } = "ru";

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        // Шапка и общее
        ["анти-AFK помощник · v3.0"] = "anti-AFK helper · v3.0",
        ["СОСТОЯНИЕ"] = "STATUS",
        ["Изменить горячую клавишу"] = "Change hotkey",
        ["Свернуть"] = "Minimize",
        ["Компактно"] = "Compact",
        ["Развернуть"] = "Expand",
        ["Нет прав администратора — игра может игнорировать нажатия"] =
            "No administrator rights — the game may ignore input",
        ["⚠ Нет прав администратора — игра может игнорировать нажатия"] =
            "⚠ No administrator rights — the game may ignore input",
        ["Перезапустить от админа"] = "Restart as admin",
        ["Готов к запуску"] = "Ready to start",
        ["Остановлено"] = "Stopped",
        ["Работает"] = "Running",
        ["Пауза"] = "Pause",
        ["Продолжить"] = "Resume",
        ["Зажато…"] = "Holding…",
        ["{0} · отпускаю через {1:F1} с"] = "{0} · releasing in {1:F1} s",
        ["Переключаюсь в игру…"] = "Switching to game…",
        ["таймер не запущен"] = "timer not started",
        ["таймеры остановлены"] = "timers paused",
        ["поиск окна"] = "searching for window",
        ["нет активных таймеров"] = "no active timers",
        ["Клавиатура"] = "Keyboard",
        ["Мышь"] = "Mouse",
        ["Окно"] = "Window",
        ["Ещё"] = "More",
        ["Тест"] = "Test",
        ["ГОРЯЧАЯ КЛАВИША"] = "HOTKEY",
        ["нажми, чтобы изменить"] = "click to change",
        ["ПРЕСЕТЫ"] = "PRESETS",
        ["▶  Запустить"] = "▶  Start",
        ["■  Остановить"] = "■  Stop",

        // Клавиатура
        ["Использовать клавиатуру"] = "Use keyboard",
        ["Зажимает выбранные клавиши по расписанию"] = "Holds selected keys on schedule",
        ["КЛАВИШИ"] = "KEYS",
        ["Нажми, чтобы задать клавиши"] = "Click to set keys",
        ["изменить"] = "change",
        ["Нажми клавиши…"] = "Press keys…",
        ["Esc — отмена"] = "Esc — cancel",
        ["Эта клавиша не поддерживается"] = "This key is not supported",
        ["Интервал"] = "Interval",
        ["Удерживать"] = "Hold time",
        ["мин"] = "min",
        ["сек"] = "sec",
        ["Возвращаться обратными клавишами"] = "Return with opposite keys",
        ["W ↔ S, A ↔ D — вернёт персонажа примерно назад"] =
            "W ↔ S, A ↔ D — moves the character roughly back",
        ["Можно зажать несколько клавиш: нажми их одновременно или добавь по одной. Доступны буквы, цифры, space, shift, ctrl, alt, tab, enter, esc."] =
            "You can hold several keys: press them together or add one by one. Letters, digits, space, shift, ctrl, alt, tab, enter, esc are supported.",

        // Мышь
        ["Использовать мышь"] = "Use mouse",
        ["Двигает курсор и/или нажимает кнопку"] = "Moves the cursor and/or clicks a button",
        ["ДВИЖЕНИЕ"] = "MOVEMENT",
        ["Нет"] = "None",
        ["Влево-вправо"] = "Left-right",
        ["Вверх-вниз"] = "Up-down",
        ["Круг"] = "Circle",
        ["Размах"] = "Amplitude",
        ["КНОПКА"] = "BUTTON",
        ["Левая"] = "Left",
        ["Правая"] = "Right",
        ["Средняя"] = "Middle",
        ["Режим"] = "Mode",
        ["Зажать"] = "Hold",
        ["Клик"] = "Click",
        ["мышь"] = "mouse",
        ["«Влево-вправо» и «Вверх-вниз» — плавное движение, «Круг» — вращение камеры. Движение возвращается в исходную точку."] =
            "\"Left-right\" and \"Up-down\" move smoothly, \"Circle\" rotates the camera. The cursor returns to its starting point.",

        // Окно
        ["Привязывать к окну игры"] = "Bind to game window",
        ["Программа сама развернёт игру и вернёт прошлое окно"] =
            "The app will restore the game and return the previous window",
        ["ОКНО ИГРЫ"] = "GAME WINDOW",
        ["Взять активное окно"] = "Use active window",
        ["Возвращать прошлое окно"] = "Restore previous window",
        ["После действий вернуть то, что было открыто до игры"] =
            "After the actions, return to the window that was open before the game",
        ["Если привязка выключена, после старта есть 3 секунды, чтобы переключиться в игру."] =
            "If window binding is off, you have 3 seconds after start to switch to the game.",

        // Ещё
        ["СИНХРОНИЗАЦИЯ"] = "SYNC",
        ["Независимо"] = "Independent",
        ["Вместе"] = "Together",
        ["Задержка мыши"] = "Mouse delay",
        ["«Независимо» — у каждого свой интервал. «Вместе» — мышь стартует вслед за клавиатурой через задержку."] =
            "\"Independent\" gives each action its own interval. \"Together\" starts the mouse after the keyboard with a delay.",
        ["ПОВЕДЕНИЕ"] = "BEHAVIOR",
        ["Не давать компьютеру уснуть"] = "Prevent sleep",
        ["Пока программа работает, Windows не уйдёт в сон"] =
            "Windows will not sleep while the app is running",
        ["Поверх всех окон"] = "Always on top",
        ["Окно программы всегда будет на виду"] = "The app window will always stay visible",
        ["Выполнить сразу при запуске"] = "Run immediately",
        ["Не ждать первый интервал, а начать через 3 секунды"] =
            "Do not wait for the first interval; start after 3 seconds",
        ["Сбросить настройки"] = "Reset settings",
        ["Автостоп при потере фокуса"] = "Auto-stop on focus loss",
        ["Остановить, если игра закрыта или перестала быть активной"] =
            "Stop if the game closes or is no longer active",
        ["Автостоп: игра закрыта или потеряла фокус"] =
            "Auto-stop: the game closed or lost focus",
        ["Показать"] = "Show",
        ["Старт"] = "Start",
        ["Стоп"] = "Stop",
        ["Выход"] = "Exit",
        ["Оверлей включён"] = "Overlay enabled",
        ["Оверлей выключен"] = "Overlay disabled",
        ["Настройки импортированы"] = "Settings imported",
        ["Паник-стоп: все клавиши отпущены"] = "Panic stop: all keys released",
        ["Не удалось зарегистрировать: {0}"] = "Could not register: {0}",

        // Настройки
        ["Настройки"] = "Settings",
        ["Вернуть встроенные пресеты"] = "Restore built-in presets",
        ["Создать пресет"] = "Create preset",
        ["ЗАПУСК"] = "STARTUP",
        ["ГОРЯЧИЕ КЛАВИШИ"] = "HOTKEYS",
        ["Старт / стоп"] = "Start / stop",
        ["Паник-стоп"] = "Panic stop",
        ["Оверлей"] = "Overlay",
        ["ДАННЫЕ"] = "DATA",
        ["Экспорт"] = "Export",
        ["Импорт"] = "Import",
        ["Настройки сохранены"] = "Settings saved",
        ["Не удалось сохранить настройки"] = "Could not save settings",
        ["Не удалось прочитать файл настроек"] = "Could not read the settings file",
        ["Заменить текущие настройки?"] = "Replace the current settings?",
        ["Показывать мини-оверлей"] = "Show mini overlay",
        ["Маленькое окно с таймером поверх игры"] =
            "A small timer window on top of the game",
        ["Запускать вместе с Windows"] = "Start with Windows",
        ["При входе в Windows появится запрос прав администратора"] =
            "Windows will ask for administrator rights at sign-in",
        ["Открывать свёрнутой"] = "Open minimized",
        ["При автозапуске с Windows окно будет свёрнуто в панель задач"] =
            "When started with Windows, the window will be minimized to the taskbar",
        ["ИНТЕРФЕЙС"] = "INTERFACE",
        ["Тема"] = "Theme",
        ["Графит"] = "Graphite",
        ["Фиолетовая"] = "Violet",
        ["Светлая"] = "Light",
        ["Тёмная"] = "Dark",
        ["Язык"] = "Language",
        ["СКОРО"] = "COMING SOON",
        ["Здесь появятся другие настройки."] = "More settings will appear here.",
        ["Закрыть"] = "Close",
        ["Не удалось изменить автозапуск"] = "Could not change autostart",
        ["Автозапуск доступен только для собранного AFKTOOL.exe"] =
            "Autostart is available only for the built AFKTOOL.exe",

        // Диалоги
        ["Удалить пресет"] = "Delete preset",
        ["Да"] = "Yes",
        ["Нет "] = "No ",
        ["Понятно"] = "OK",
        ["Новый пресет"] = "New preset",
        ["Название пресета"] = "Preset name",
        ["Мой пресет"] = "My preset",
        ["Сохранить"] = "Save",
        ["Отмена"] = "Cancel",
        ["Введи название"] = "Enter a name",
        ["Слишком длинное название (до 20 символов)"] = "Name is too long (up to 20 characters)",
        ["Это имя зарезервировано встроенным пресетом"] =
            "This name is reserved by a built-in preset",
        ["Горячая клавиша"] = "Hotkey",
        ["не задана"] = "not set",
        ["Нажми новое сочетание"] = "Press a new combination",
        ["Например: F2 или Ctrl + Shift + K"] = "For example: F2 or Ctrl + Shift + K",

        // Встроенные пресеты
        ["Спокойно"] = "Calm",
        ["Активно"] = "Active",
        ["Только мышь"] = "Mouse only",
        ["W + камера"] = "W + camera",
        ["раз в 10 минут"] = "every 10 min",
        ["раз в минуту"] = "every minute",
        ["без клавиш"] = "no keys",
        ["свой набор"] = "custom",

        // Сообщения
        ["Переключись в игру — первый цикл через 3 секунды"] =
            "Switch to the game — first cycle in 3 seconds",
        ["Работает — первый цикл по расписанию"] =
            "Running — first cycle on schedule",
        ["Тест: через 3 секунды…"] = "Test: in 3 seconds…",
        ["Тест завершён — всё работает ✓"] = "Test complete — everything works ✓",
        ["Тест не удался: проверь окно игры"] = "Test failed: check the game window",
        ["Пауза — таймеры остановлены"] = "Paused — timers stopped",
        ["Продолжаю"] = "Resuming",
        ["Все встроенные пресеты на месте"] = "All built-in presets are present",
        ["Встроенные пресеты возвращены"] = "Built-in presets restored",
        ["Настройки сброшены"] = "Settings reset",
        ["Переключись на игру — запомню окно через 3 секунды"] =
            "Switch to the game — I will remember the window in 3 seconds",
        ["Не удалось определить окно. Попробуй ещё раз."] =
            "Could not detect the window. Try again.",
        ["Не удалось перезапустить от администратора"] =
            "Could not restart as administrator",
        ["Сначала останови программу"] = "Stop the app first",
        ["Удалить встроенный пресет?"] = "Delete built-in preset?",
        ["Вернуть пресеты"] = "Restore presets",
        ["Вернуть все удалённые встроенные пресеты?"] =
            "Restore all deleted built-in presets?",
        ["Сброс"] = "Reset",
        ["Вернуть все настройки по умолчанию?\nПресеты не изменятся."] =
            "Reset all settings to defaults?\nPresets will not be changed.",
        ["Пресет"] = "Preset",
        ["Пресет уже есть. Заменить?"] = "Preset already exists. Replace?",
        ["Ошибка"] = "Error",
        ["Горячая клавиша: {0}"] = "Hotkey: {0}",
        ["Неверная горячая клавиша"] = "Invalid hotkey",
        ["Не удалось зарегистрировать горячую клавишу — возможно, она занята"] =
            "Could not register the hotkey — it may be in use",
        ["Пресет «{0}» удалён"] = "Preset \"{0}\" deleted",
        ["Пресет «{0}» сохранён"] = "Preset \"{0}\" saved",
        ["Пресет «{0}» применён"] = "Preset \"{0}\" applied",
        ["Удалить встроенный пресет «{0}»?\nЕго можно вернуть кнопкой ↺."] =
            "Delete built-in preset \"{0}\"?\nYou can restore it with ↺.",
        ["Удалить пресет «{0}»?"] = "Delete preset \"{0}\"?",
        ["Пресет «{0}» уже есть. Заменить?"] = "Preset \"{0}\" already exists. Replace?",
        ["Окно: {0}"] = "Window: {0}",
        ["Окно «{0}» не найдено. Повтор через 30 сек."] =
            "Window \"{0}\" not found. Retrying in 30 sec.",
        ["Не удалось вывести игру на передний план. Повтор через 30 сек."] =
            "Could not bring the game to the foreground. Retrying in 30 sec.",
        ["Не указаны клавиши"] = "No keys specified",
        ["Неизвестная клавиша"] = "Unknown key",
        ["Включи клавиатуру и/или мышь"] = "Enable keyboard and/or mouse",
        ["На вкладке «Мышь» выбери движение или кнопку"] =
            "On the Mouse tab, select movement or a button",
        ["Укажи окно игры или выключи привязку"] =
            "Select the game window or disable binding",
    };

    private static readonly Dictionary<string, string> Russian;

    static LocalizationService()
    {
        Russian = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (ru, en) in English)
        {
            Russian.TryAdd(en, ru);
        }
    }

    public static void SetLanguage(string language)
    {
        CurrentLanguage = language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
    }

    public static string Tr(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }
        if (CurrentLanguage == "en" && English.TryGetValue(text, out var en))
        {
            return en;
        }
        if (CurrentLanguage == "ru" && Russian.TryGetValue(text, out var ru))
        {
            return ru;
        }
        return text;
    }

    public static string TrFormat(string text, params object[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, Tr(text), args);
        }
        catch
        {
            return Tr(text);
        }
    }

    public static void Apply(DependencyObject root)
    {
        var visited = new HashSet<DependencyObject>();
        ApplyCore(root, visited);
    }

    private static void ApplyCore(DependencyObject node, HashSet<DependencyObject> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        switch (node)
        {
            case SwitchRow row:
                row.Label = Tr(row.Label);
                row.Hint = Tr(row.Hint);
                break;
            case NumberBox box:
                box.Suffix = Tr(box.Suffix);
                break;
            case TextBlock textBlock:
                if (!BindingOperations.IsDataBound(textBlock, TextBlock.TextProperty))
                {
                    var translated = Tr(textBlock.Text);
                    if (translated != textBlock.Text)
                    {
                        textBlock.Text = translated;
                    }
                }
                break;
            case TabItem tabItem:
                if (tabItem.Header is string header)
                {
                    tabItem.Header = Tr(header);
                }
                break;
            case ContentControl contentControl when contentControl.Content is string content:
                var translatedContent = Tr(content);
                if (!ReferenceEquals(translatedContent, content))
                {
                    contentControl.Content = translatedContent;
                }
                break;
        }

        if (node is FrameworkElement element && element.ToolTip is string tooltip)
        {
            element.ToolTip = Tr(tooltip);
        }

        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
        {
            ApplyCore(child, visited);
        }

        if (node is Visual or System.Windows.Media.Media3D.Visual3D)
        {
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                ApplyCore(VisualTreeHelper.GetChild(node, i), visited);
            }
        }
    }
}
