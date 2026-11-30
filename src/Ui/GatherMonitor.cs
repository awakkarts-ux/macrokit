using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class GatherMonitor : Form
    {
        readonly Field _path = new Field();
        readonly Field _match = new Field();
        readonly NumField _goal = new NumField { Min = 1, Value = 3 };
        readonly Btn _button = new Btn { Text = "Начать", Kind = Btn.Look.Primary };
        readonly Label _status;
        readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 250 };
        ChatLog _reader;
        int _count;
        int _target;
        bool _signalled;

        public GatherMonitor(string path)
        {
            Text = "Счётчик сбора";
            ClientSize = new Size(560, 324);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Surface;
            Theme.ApplyWindowChrome(this, Theme.Surface);

            AddField("Путь к Chat.log", _path, 16, 528);
            _path.Box.Text = path ?? "";
            AddField("Фрагмент строки успешного сбора", _match, 102, 528);
            AddField("Сигнал через N записей", _goal, 188, 160);
            _button.Bounds = new Rectangle(420, 212, 124, 52);
            _button.Click += (s, e) => Toggle();
            Controls.Add(_button);
            _status = AddLabel("Одна новая подходящая строка — один результат.", 282);
            _timer.Tick += (s, e) => UpdateCount();
        }

        void AddField(string caption, Field field, int y, int width)
        {
            AddLabel(caption, y);
            field.Bounds = new Rectangle(16, y + 24, width, 52);
            Controls.Add(field);
        }

        Label AddLabel(string text, int y)
        {
            var label = new Label
            {
                Text = text,
                Bounds = new Rectangle(16, y, 528, 24),
                Font = Theme.Small,
                ForeColor = Theme.TextMuted
            };
            Controls.Add(label);
            return label;
        }

        void Toggle()
        {
            if (_reader == null)
            {
                string path = _path.Box.Text.Trim();
                string match = _match.Box.Text.Trim();
                if (!File.Exists(path) || match.Length == 0)
                {
                    _status.Text = "Укажи существующий файл и введи фрагмент строки сбора.";
                    return;
                }

                _target = _goal.Value;
                _count = 0;
                _signalled = false;
                _reader = ChatLog.Observe(path, line =>
                {
                    if (line.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                        Interlocked.Increment(ref _count);
                });
                _timer.Start();
                UpdateCount();
            }
            else
            {
                _timer.Stop();
                _reader.Dispose();
                _reader = null;
                UpdateCount();
                _status.Text += " · остановлено";
            }

            bool running = _reader != null;
            _path.Enabled = _match.Enabled = _goal.Enabled = !running;
            _button.Text = running ? "Стоп" : "Начать";
        }

        void UpdateCount()
        {
            int count = Volatile.Read(ref _count);
            if (!_signalled && count >= _target)
            {
                _signalled = true;
                SystemSounds.Asterisk.Play();
            }
            _status.Text = "Результатов сбора: " + count + " / " + _target;
            if (_signalled) _status.Text += " · цель достигнута";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                if (_reader != null) _reader.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
