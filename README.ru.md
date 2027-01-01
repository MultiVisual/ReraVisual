<div align="center">

<img src="res/logo.png" alt="Логотип Rera Visual" width="140" />

# Rera Visual

**Клиентский визуальный мод для Terraria 1.4.6.2 — подключение в один клик, своё небо, зимние эффекты, редактор персонажа и меню Liquid Glass без изменения файлов игры.**

[![English](https://img.shields.io/badge/lang-English-1E1F26?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-1E1F26?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-FF387C?style=flat-square)](README.ru.md)

<p>
  <a href="https://github.com/MultiVisual/ReraVisual/releases/latest"><img src="https://img.shields.io/github/v/release/MultiVisual/ReraVisual?style=for-the-badge&color=FF387C&label=%D0%A0%D0%95%D0%9B%D0%98%D0%97" alt="Последний релиз" /></a>
  <a href="https://github.com/MultiVisual/ReraVisual/releases"><img src="https://img.shields.io/github/downloads/MultiVisual/ReraVisual/total?style=for-the-badge&color=FFB03A&label=%D0%A1%D0%9A%D0%90%D0%A7%D0%98%D0%92%D0%90%D0%9D%D0%98%D0%99" alt="Скачивания" /></a>
  <img src="https://img.shields.io/badge/%D0%9B%D0%B8%D1%86%D0%B5%D0%BD%D0%B7%D0%B8%D1%8F-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="Лицензия" />
  <img src="https://img.shields.io/badge/%D0%9F%D0%BB%D0%B0%D1%82%D1%84%D0%BE%D1%80%D0%BC%D0%B0-Windows_10%2F11_(x86)-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/%D0%A1%D1%82%D0%B5%D0%BA-C%23_%7C_.NET_4.8_%7C_D3D9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="Стек" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-%D0%A1%D0%BE%D0%BE%D0%B1%D1%89%D0%B5%D1%81%D1%82%D0%B2%D0%BE-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Скачать](#download)** • **[Скриншоты](#showcase)** • **[Возможности](#features)** • **[Быстрый старт](#quick-start)** • **[Сборка](#build)** • **[Архитектура](#architecture)** • **[Сообщество](#community)**

</div>

---

<a id="download"></a>
## ⬇️ Скачать

<div align="center">

<a href="https://github.com/MultiVisual/ReraVisual/releases/latest">
  <img src="https://img.shields.io/badge/%D0%A1%D0%BA%D0%B0%D1%87%D0%B0%D1%82%D1%8C_%D0%BF%D0%BE%D1%81%D0%BB%D0%B5%D0%B4%D0%BD%D0%B8%D0%B9_%D1%80%D0%B5%D0%BB%D0%B8%D0%B7-ReraVisual_v1.1.zip_(v1.1.0)-FF387C?style=for-the-badge&logo=github&logoColor=white" alt="Скачать последний релиз" />
</a>

</div>

<br />

| Файл | Платформа | Размер | Требования |
| :--- | :--- | :--- | :--- |
| **`ReraVisual_v1.1.zip`** | Windows 10 / 11 (x86 процесс игры) | ~0.60 MB | Terraria 1.4.6.2 • .NET Framework 4.8 (уже есть в Windows 10/11) |

> [!WARNING]
> **Честная игра:** Подсветка руд, сокровищ, рамки и трейсеры дают реальное преимущество. Используйте их только в **одиночной игре** или на приватных серверах, где все с этим согласны.

> [!IMPORTANT]
> `ReraVisual.exe` не подписан сертификатом и подключается к запущенному `Terraria.exe`, поэтому SmartScreen или антивирус могут предупредить. Исходники открыты для проверки и самостоятельной сборки.

---

<a id="showcase"></a>
## 🖼️ Демонстрация

<div align="center">
  <img src="docs/menu.png" alt="Меню Rera Visual в игре" width="820" />
  <p><em>Внутриигровое меню Liquid Glass на собственном рендерере Direct3D 9</em></p>
</div>

| Окно лаунчера | Менеджер конфигов |
| :---: | :---: |
| <img src="docs/window.png" width="320" alt="Окно лаунчера" /> | <img src="docs/configs.png" width="460" alt="Менеджер конфигов" /> |

---

<a id="features"></a>
## ✨ Ключевые возможности

- **⚡ Чистое подключение и отключение** — Подключается одной кнопкой и полностью отписывается от событий игры при выключении или закрытии окна. Файлы игры не изменяются.
- **💡 Визуальный комфорт** — Полная яркость, свой зум, отключение фона, плавный курсор и прицел.
- **🎯 Подсветка сущностей и руд** — Рамки, имена, здоровье и трейсеры для NPC, игроков, предметов и снарядов, а также подсветка руд и сокровищ с панелью **«рядом»**.
- **🌌 Своё небо** — Кастомное солнце, луна, звёзды, северное сияние и облака.
- **❄️ Зимний режим** — Снегопад, шапки Санты, гирлянда и снег на панелях.
- **👤 Редактор персонажа** — Смена причёски, одежды и цветов существующего персонажа прямо в игре.
- **🎨 15 тем Liquid Glass и конфиги** — Сохраняйте, переименовывайте и передавайте конфиги друзьям.

> [!TIP]
> Интерфейс меню и лаунчера — на **русском языке**.

---

<a id="quick-start"></a>
## 🚀 Быстрый старт

1. Скачайте **`ReraVisual_v1.1.zip`** со страницы [Releases](https://github.com/MultiVisual/ReraVisual/releases/latest) и распакуйте в любую папку.
2. Запустите **Terraria 1.4.6.2** и дождитесь главного меню.
3. Запустите **`ReraVisual.exe`** и нажмите кнопку подключения.
4. Нажмите **`Insert`** в игре, чтобы открыть меню (клавишу можно сменить).

В окне также есть кнопки **Discord** и **GitHub**. При первом подключении визуалов на ПК в браузере один раз откроются приглашение в Discord и профиль GitHub; дальше ничего само не открывается.

| Клавиша | Действие |
| :--- | :--- |
| **`Insert`** (переназначается) | Открыть / закрыть меню Liquid Glass |
| **Кнопка лаунчера / Закрытие** | Подключить или снять визуалы (возвращает курсор, свет, небо и зум) |

<details>
<summary><b>📁 Где лежат конфиги и лог</b></summary>

| Путь | Назначение |
| :--- | :--- |
| `%AppData%\MultiVisuals\ReraVisual` | Текущие настройки |
| `%AppData%\MultiVisuals\ReraVisual\configs\` | Именованные конфиги для обмена с друзьями |
| `<Папка Terraria>\FoxVisuals.log` | Лог работы |

</details>

---

<a id="build"></a>
## 🛠️ Сборка из исходников

Нужны **.NET SDK**, **XNA 4.0 Redistributable** (ставится вместе с Terraria) и ваш собственный **`Terraria.exe`**.

```powershell
# Извлечь ReLogic.dll из вашего Terraria.exe в refs\
.\tools\get-relogic.ps1 -GameDir "D:\Games\Terraria"

# Собрать ReraVisual.exe -> bin\ReraVisual.exe
dotnet build -p:GameDir="D:\Games\Terraria"
```

> [!TIP]
> Если игра установлена в стандартную папку Steam, параметр `-GameDir` можно опустить.

---

<a id="architecture"></a>
## 🧠 Архитектура

Лаунчер (`src/StartWindow.cs`) копирует exe во временную папку и запускает поток в процессе `Terraria.exe`, который загружает сборку в уже работающий CLR (`src/Injector.cs`). `src/Payload.cs` подписывается на публичные события отрисовки и обновления игры, а при отключении отписывается и возвращает курсор, свет, небо и зум. Сама сборка остаётся в памяти до закрытия игры, так как .NET Framework не умеет выгружать её из основного AppDomain.

Меню рисуется собственным лёгким рендерером **Direct3D 9** (`src/Rera/`).

<details>
<summary><b>📂 Структура кода (<code>src/</code>)</b></summary>

| Файлы | Назначение |
| :--- | :--- |
| `StartWindow.cs`, `Injector.cs` | Окно лаунчера Liquid Glass и загрузка в CLR |
| `Payload.cs`, `Overlay.cs`, `Hud.cs` | Подписка на события игры, оверлей и HUD-панели |
| `Menu.cs`, `Ui.cs`, `Rera/Draw.cs`, `Rera/Glass.cs`, `Rera/Kit.cs` | Рендерер меню Liquid Glass на D3D9 и виджеты |
| `Config.cs`, `Configs.cs`, `Profiles.cs` | Настройки и менеджер именованных конфигов |
| `Esp.cs`, `Character.cs`, `Sky.cs`, `Winter.cs`, `Fx.cs`, `Gfx.cs`, `Gen.cs` | Подсветка, редактор персонажа, небо, зима, графика |

</details>

---

<a id="community"></a>
## 🌐 Полезные ссылки

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![Профиль MultiVisual](https://img.shields.io/badge/MultiVisual-%D0%9F%D1%80%D0%BE%D1%84%D0%B8%D0%BB%D1%8C_GitHub-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Сообщить о баге](https://img.shields.io/badge/Issues-%D0%A1%D0%BE%D0%BE%D0%B1%D1%89%D0%B8%D1%82%D1%8C_%D0%BE_%D0%B1%D0%B0%D0%B3%D0%B5-E60039?style=for-the-badge&logo=github)](https://github.com/MultiVisual/ReraVisual/issues/new)
[![Font Awesome](https://img.shields.io/badge/Icons-Font_Awesome_5_Free-528DD7?style=for-the-badge&logo=fontawesome&logoColor=white)](https://fontawesome.com)

</div>

---

<div align="center">
  <sub>Неофициальный фанатский проект — не связан с Re-Logic и не содержит кода игры. Иконки: Font Awesome 5 Free Solid (SIL OFL 1.1), Simple Icons (CC0).</sub>
</div>
