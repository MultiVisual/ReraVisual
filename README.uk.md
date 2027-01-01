<div align="center">

<img src="res/logo.png" alt="Логотип Rera Visual" width="140" />

# Rera Visual

**Клієнтський візуальний мод для Terraria 1.4.6.2 — підключення одним кліком, власне небо, зимові ефекти, редактор персонажа та меню Liquid Glass без змін файлів гри.**

[![English](https://img.shields.io/badge/lang-English-1E1F26?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-FF387C?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-1E1F26?style=flat-square)](README.ru.md)

<p>
  <a href="https://github.com/MultiVisual/ReraVisual/releases/latest"><img src="https://img.shields.io/github/v/release/MultiVisual/ReraVisual?style=for-the-badge&color=FF387C&label=%D0%A0%D0%95%D0%9B%D0%86%D0%97" alt="Останній реліз" /></a>
  <a href="https://github.com/MultiVisual/ReraVisual/releases"><img src="https://img.shields.io/github/downloads/MultiVisual/ReraVisual/total?style=for-the-badge&color=FFB03A&label=%D0%97%D0%90%D0%92%D0%90%D0%9D%D0%A2%D0%90%D0%96%D0%95%D0%9D%D0%AC" alt="Завантаження" /></a>
  <img src="https://img.shields.io/badge/%D0%9B%D1%96%D1%86%D0%B5%D0%BD%D0%B7%D1%96%D1%8F-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="Ліцензія" />
  <img src="https://img.shields.io/badge/%D0%9F%D0%BB%D0%B0%D1%82%D1%84%D0%BE%D1%80%D0%BC%D0%B0-Windows_10%2F11_(x86)-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/%D0%A1%D1%82%D0%B5%D0%BA-C%23_%7C_.NET_4.8_%7C_D3D9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="Стек" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-%D0%A1%D0%BF%D1%96%D0%BB%D1%8C%D0%BD%D0%BE%D1%82%D0%B0-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Завантажити](#download)** • **[Скріншоти](#showcase)** • **[Можливості](#features)** • **[Швидкий старт](#quick-start)** • **[Збірка](#build)** • **[Архітектура](#architecture)** • **[Спільнота](#community)**

</div>

---

<a id="download"></a>
## ⬇️ Завантаження

<div align="center">

<a href="https://github.com/MultiVisual/ReraVisual/releases/latest">
  <img src="https://img.shields.io/badge/%D0%97%D0%B0%D0%B2%D0%B0%D0%BD%D1%82%D0%B0%D0%B6%D0%B8%D1%82%D0%B8_%D0%BE%D1%81%D1%82%D0%B0%D0%BD%D0%BD%D1%96%D0%B9_%D1%80%D0%B5%D0%BB%D1%96%D0%B7-ReraVisual_v1.1.zip_(v1.1.0)-FF387C?style=for-the-badge&logo=github&logoColor=white" alt="Завантажити останній реліз" />
</a>

</div>

<br />

| Файл | Платформа | Розмір | Вимоги |
| :--- | :--- | :--- | :--- |
| **`ReraVisual_v1.1.zip`** | Windows 10 / 11 (x86 процес гри) | ~0.60 MB | Terraria 1.4.6.2 • .NET Framework 4.8 (вже є у Windows 10/11) |

> [!WARNING]
> **Чесна гра:** Підсвітка руд, скарбів, рамки та трейсери дають реальну перевагу. Використовуйте їх лише в **одиночній грі** або на приватних серверах, де всі з цим згодні.

> [!IMPORTANT]
> `ReraVisual.exe` не має цифрового підпису й підключається до запущеного `Terraria.exe`, тому SmartScreen або антивірус можуть попереджати. Код відкритий для перегляду та самостійної збірки.

---

<a id="showcase"></a>
## 🖼️ Демонстрація

<div align="center">
  <img src="docs/menu.png" alt="Меню Rera Visual у грі" width="820" />
  <p><em>Внутрішньоігрове меню Liquid Glass на власному рендерері Direct3D 9</em></p>
</div>

| Вікно лаунчера | Менеджер конфігів |
| :---: | :---: |
| <img src="docs/window.png" width="320" alt="Вікно лаунчера" /> | <img src="docs/configs.png" width="460" alt="Менеджер конфігів" /> |

---

<a id="features"></a>
## ✨ Ключові можливості

- **⚡ Чисте підключення та відключення** — Підключається однією кнопкою та повністю відписується від подій гри при вимкненні або закритті вікна. Файли гри не змінюються.
- **💡 Візуальний комфорт** — Повна яскравість, власний зум, вимкнення фону, плавний курсор і приціл.
- **🎯 Підсвітка сутностей і руд** — Рамки, імена, здоров’я та трейсери для NPC, гравців, предметів і снарядів, а також підсвітка руд і скарбів із панеллю **«поруч»**.
- **🌌 Власне небо** — Кастомне сонце, місяць, зорі, північне сяйво та хмари.
- **❄️ Зимовий режим** — Снігопад, шапки Санти, гірлянда та сніг на панелях.
- **👤 Редактор персонажа** — Зміна зачіски, одягу та кольорів існуючого персонажа прямо в грі.
- **🎨 15 тем Liquid Glass і конфіги** — Зберігайте, перейменовуйте та передавайте конфіги друзям.

> [!TIP]
> Інтерфейс меню та лаунчера виконано **російською мовою**.

---

<a id="quick-start"></a>
## 🚀 Швидкий старт

1. Завантажте **`ReraVisual_v1.1.zip`** зі сторінки [Releases](https://github.com/MultiVisual/ReraVisual/releases/latest) і розпакуйте в будь-яку папку.
2. Запустіть **Terraria 1.4.6.2** і дочекайтеся головного меню.
3. Відкрийте **`ReraVisual.exe`** і натисніть кнопку підключення.
4. Натисніть **`Insert`** у грі, щоб відкрити меню (клавішу можна змінити).

У вікні також є кнопки **Discord** і **GitHub**. Під час першого підключення візуалів на ПК у браузері один раз відкриються запрошення в Discord і профіль GitHub; далі нічого саме не відкривається.

| Клавіша | Дія |
| :--- | :--- |
| **`Insert`** (перепризначається) | Відкрити / закрити меню Liquid Glass |
| **Кнопка лаунчера / Закриття** | Підключити або зняти візуали (повертає курсор, світло, небо і зум) |

<details>
<summary><b>📁 Де зберігаються конфіги та лог</b></summary>

| Шлях | Призначення |
| :--- | :--- |
| `%AppData%\MultiVisuals\ReraVisual` | Поточні налаштування |
| `%AppData%\MultiVisuals\ReraVisual\configs\` | Іменовані конфіги для обміну з друзями |
| `<Папка Terraria>\FoxVisuals.log` | Журнал роботи |

</details>

---

<a id="build"></a>
## 🛠️ Збірка з вихідного коду

Потрібні **.NET SDK**, **XNA 4.0 Redistributable** (встановлюється разом із Terraria) та ваш власний **`Terraria.exe`**.

```powershell
# Витягнути ReLogic.dll із вашого Terraria.exe у refs\
.\tools\get-relogic.ps1 -GameDir "D:\Games\Terraria"

# Зібрати ReraVisual.exe -> bin\ReraVisual.exe
dotnet build -p:GameDir="D:\Games\Terraria"
```

> [!TIP]
> Якщо гра встановлена у стандартну папку Steam, параметр `-GameDir` можна не вказувати.

---

<a id="architecture"></a>
## 🧠 Архітектура

Лаунчер (`src/StartWindow.cs`) копіює exe у тимчасову папку та запускає потік у процесі `Terraria.exe`, який завантажує збірку у вже працюючий CLR (`src/Injector.cs`). `src/Payload.cs` підписується на публічні події малювання й оновлення гри, а при відключенні відписується та повертає курсор, освітлення, небо і зум. Сама збірка залишається в пам’яті до закриття гри, оскільки .NET Framework не вміє вивантажувати її з основного AppDomain.

Меню малюється власним легким рендерером **Direct3D 9** (`src/Rera/`).

<details>
<summary><b>📂 Структура коду (<code>src/</code>)</b></summary>

| Файли | Призначення |
| :--- | :--- |
| `StartWindow.cs`, `Injector.cs` | Вікно лаунчера Liquid Glass і завантаження в CLR |
| `Payload.cs`, `Overlay.cs`, `Hud.cs` | Підписка на події гри, оверлей та HUD-панелі |
| `Menu.cs`, `Ui.cs`, `Rera/Draw.cs`, `Rera/Glass.cs`, `Rera/Kit.cs` | Рендерер меню Liquid Glass на D3D9 і віджети |
| `Config.cs`, `Configs.cs`, `Profiles.cs` | Налаштування та менеджер іменованих конфігів |
| `Esp.cs`, `Character.cs`, `Sky.cs`, `Winter.cs`, `Fx.cs`, `Gfx.cs`, `Gen.cs` | Підсвітка, редактор персонажа, небо, зима, графіка |

</details>

---

<a id="community"></a>
## 🌐 Корисні посилання

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![Профіль MultiVisual](https://img.shields.io/badge/MultiVisual-%D0%9F%D1%80%D0%BE%D1%84%D1%96%D0%BB%D1%8C_GitHub-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Повідомити про баг](https://img.shields.io/badge/Issues-%D0%9F%D0%BE%D0%B2%D1%96%D0%B4%D0%BE%D0%BC%D0%B8%D1%82%D0%B8_%D0%BF%D1%80%D0%BE_%D0%B1%D0%B0%D0%B3-E60039?style=for-the-badge&logo=github)](https://github.com/MultiVisual/ReraVisual/issues/new)
[![Font Awesome](https://img.shields.io/badge/Icons-Font_Awesome_5_Free-528DD7?style=for-the-badge&logo=fontawesome&logoColor=white)](https://fontawesome.com)

</div>

---

<div align="center">
  <sub>Неофіційний фанатський проєкт — не пов’язаний із Re-Logic і не містить коду гри. Іконки: Font Awesome 5 Free Solid (SIL OFL 1.1), Simple Icons (CC0).</sub>
</div>
