using Terraria;
using Terraria.GameInput;

namespace FoxVisuals
{
    /// <summary>The config manager card on the settings page.</summary>
    static class Configs
    {
        static string name = "", renaming, sureDelete;
        public static bool Typing;

        public static void Stop()
        {
            Typing = false;
            renaming = sureDelete = null;
        }

        /// <summary>Text comes from the game's own input, so any keyboard layout works.</summary>
        static void Type()
        {
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            name = Main.GetInputText(name);
            if (name.Length > 28) name = name.Substring(0, 28);
            if (Main.inputTextEnter) { Main.inputTextEnter = false; Commit(); }
            else if (Main.inputTextEscape) { Main.inputTextEscape = false; Stop(); name = ""; }
        }

        static void Commit()
        {
            if (renaming != null) Profiles.Rename(renaming, name);
            else Profiles.Save(name);
            name = "";
            Stop();
        }

        public static void Build(ref float y)
        {
            float k = Draw.S;
            Ui.Header(ref y, "Конфиги");
            if (Typing) Type();

            // name field and the save button
            float x = Ui.X + 20 * k, w = Ui.W - 40 * k, h = 34 * k, bw = 150 * k, fw = w - bw - 8 * k;
            bool over = Ui.Over(x, y, fw, h);
            if (Ui.Pressed) Typing = over;
            Draw.Round(x, y, fw, h, h / 2, Theme.White.A(over || Typing ? 46 : 28));
            Draw.Rim(x, y, fw, h, h / 2, Typing ? 1f : 0.45f);
            bool caret = Typing && System.Environment.TickCount / 500 % 2 == 0;
            string shown = name.Length > 0 || Typing ? name + (caret ? "|" : "") : "Название конфига";
            Draw.TextMid(15, x + 14 * k, y + h / 2, name.Length > 0 || Typing ? Theme.White.Solid : Theme.Muted.A(150), Menu.Fit(15, shown, fw - 28 * k));
            if (Ui.Pill(x + fw + 8 * k, y, bw, h, renaming != null ? "Переименовать" : "Сохранить", true, "cfg save")) Commit();
            y += h + 10 * k;

            if (Profiles.List.Count == 0) Ui.Label(ref y, "Пока ничего не сохранено.");
            foreach (string item in Profiles.List.ToArray()) Row(ref y, item);

            float half = (w - 8 * k) / 2;
            if (Ui.Pill(x, y + 2 * k, half, h, "Открыть папку", false, "cfg folder")) Profiles.OpenFolder();
            if (Ui.Pill(x + half + 8 * k, y + 2 * k, half, h, "Обновить список", false, "cfg scan")) { Profiles.Note = null; Profiles.Scan(); }
            y += h + 12 * k;
            if (Profiles.Note != null) Ui.Label(ref y, Profiles.Note);
        }

        static void Row(ref float y, string item)
        {
            float k = Draw.S, x = Ui.X + 20 * k, w = Ui.W - 40 * k, h = 34 * k, gap = 6 * k;
            float load = 92 * k, write = 92 * k, edit = 70 * k, del = 92 * k;
            float room = w - load - write - edit - del - gap * 4;
            bool mine = Profiles.Current == item;
            float right = x + room + gap;
            Draw.TextMid(mine ? Draw.Bold + 15 : 15, x, y + h / 2, mine ? Theme.Accent(0.2f).Solid : Theme.Text.Solid, Menu.Fit(mine ? Draw.Bold + 15 : 15, item, room));
            if (Ui.Pill(right, y, load, h, "Загрузить", mine, "cfg load " + item)) { Profiles.Load(item); Stop(); }
            right += load + gap;
            if (Ui.Pill(right, y, write, h, "Записать", false, "cfg write " + item)) { Profiles.Save(item); Stop(); }
            right += write + gap;
            if (Ui.Pill(right, y, edit, h, "Имя", false, "cfg name " + item)) { renaming = item; name = item; Typing = true; sureDelete = null; }
            right += edit + gap;
            bool sure = sureDelete == item; // deleting takes two clicks
            if (Ui.Pill(right, y, del, h, sure ? "Точно?" : "Удалить", sure, "cfg del " + item))
            {
                if (sure) { Profiles.Delete(item); Stop(); }
                else sureDelete = item;
            }
            y += h + 8 * k;
        }
    }
}
