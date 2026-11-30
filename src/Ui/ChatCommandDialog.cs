using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class ChatCommandDialog : EditorDialog
    {
        public ChatCommandDialog(MacroAction action, AppConfig config)
            : base("Команда в чат", 560, 530)
        {
            var command = AddInput("Команда с /", action.Command, 20);
            var success = AddInput("Фрагмент строки об успешном сборе", action.Pattern, 100);
            var failure = AddInput("Фрагмент строки о неудаче", action.FailureText, 180);
            var path = AddInput("Путь к Chat.log", config.ChatLogPath, 260);

            AddLabel("Тайм-аут, секунды", 24, 340);
            var timeout = new NumField
            {
                Min = 1, Max = 300, Value = action.WaitsForCommandResult ? (action.Ms + 999) / 1000 : 60,
                Bounds = new Rectangle(24, 340 + LabelGap, 140, Theme.ControlHeight)
            };
            Controls.Add(timeout);
            AddHint("Оставь оба фрагмента пустыми, чтобы просто отправить команду.", 180, 340 + LabelGap, 356, Theme.ControlHeight);

            AddButtons(() =>
            {
                string text = command.Box.Text.Trim();
                if (!MacroAction.IsChatCommand(text))
                {
                    MessageBox.Show(this, "Введи одну команду с /, до 240 символов.", "MacroKit");
                    return;
                }
                string onSuccess = success.Box.Text.Trim();
                string onFailure = failure.Box.Text.Trim();
                string logPath = path.Box.Text.Trim();
                if ((onSuccess.Length > 0 || onFailure.Length > 0) && !File.Exists(logPath))
                {
                    MessageBox.Show(this, "Укажи существующий файл Chat.log.", "MacroKit");
                    return;
                }
                action.Command = text;
                action.Pattern = onSuccess;
                action.FailureText = onFailure;
                action.Ms = timeout.Value * 1000;
                if (logPath.Length > 0) config.ChatLogPath = logPath;
                DialogResult = DialogResult.OK;
                Close();
            });
        }

        Field AddInput(string label, string value, int top)
        {
            AddLabel(label, 24, top);
            var field = new Field { Bounds = new Rectangle(24, top + LabelGap, 512, Theme.ControlHeight) };
            field.Box.Text = value ?? "";
            Controls.Add(field);
            return field;
        }
    }
}
