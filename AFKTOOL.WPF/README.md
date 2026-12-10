# AFKTOOL.WPF

C# / WPF версия AFKTOOL.

## Запуск из исходников

```
dotnet run --project AFKTOOL.WPF
```

Нужен .NET 10 SDK и Windows 10/11 x64.

## Сборка одного exe

```
dotnet publish AFKTOOL.WPF\AFKTOOL.WPF.csproj -c Release -r win-x64 ^
  --self-contained true -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true
```

Готовый файл:

```
AFKTOOL.WPF\bin\Release\net10.0-windows\win-x64\publish\AFKTOOL.exe
```

Сборка self-contained: на другом компьютере .NET Runtime не нужен.

## Права администратора

Release-сборка запускается **от имени администратора**: Windows покажет запрос
UAC. Debug-сборка (`dotnet run`) использует `app.debug.manifest` и запускается
без UAC для разработки.

## Настройки

Кнопка **«⚙»** справа от «Компактно»:

- **Запускать вместе с Windows** — автозапуск через `HKCU\...\Run`.
  При входе в Windows появится запрос прав администратора.
- **Открывать свёрнутой** — при автозапуске окно будет свёрнуто в трей.
- **Тема** — графит, фиолетовая, светлая или тёмная; применяется сразу.
- **Язык** — русский / английский, переключается сразу.
- **Показывать мини-оверлей** — окно с таймером поверх игры.
- **Горячие клавиши** — старт/стоп, пауза, паник-стоп и оверлей.
- **Экспорт / Импорт** — настройки и пресеты в JSON.

Закрытие главного окна сворачивает программу в трей. Выход — через меню
иконки в трее.

Настройки хранятся в:

```
%APPDATA%\AFKTOOL\settings.json
```
