using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class GatherMonitor : Panel
    {
        readonly Field _match = new Field();
        readonly NumField _goal = new NumField { Min = 1, Value = 3 };
        readonly Btn _toggle = new Btn { Text = "Начать", Kind = Btn.Look.Primary };
        readonly Label _pathLabel;
        readonly Label _status;
        readonly Label _details;
        readonly Label _experience;
        readonly ListView _resources;
        readonly object _statisticsLock = new object();
        readonly ToolTip _pathTip = new ToolTip();
        readonly Stopwatch _elapsed = new Stopwatch();
        readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 250 };
        ChatLog _reader;
        string _path;
        GatherStatistics _statistics;
        DateTime _started;
        int _target;
        bool _signalled;

        public event Action<string> PathSelected;

        public GatherMonitor()
        {
            Height = 378;
            BackColor = Theme.Surface;
            AddLabel("СТАТИСТИКА СБОРА", 8);
            _pathLabel = AddLabel("Chat.log не выбран", 31);
            _pathLabel.AutoEllipsis = true;

            var browse = new Btn { Text = "Выбрать Chat.log…", Kind = Btn.Look.Secondary };
            browse.SetBounds(0, 54, 248, 40);
            browse.Click += (s, e) => Browse();
            Controls.Add(browse);

            AddLabel("Фрагмент строки успешного сбора", 102);
            _match.SetBounds(0, 125, 248, 42);
            _match.Box.Text = GatherStatistics.DefaultSuccess;
            Controls.Add(_match);
            AddLabel("Сигнал через N записей", 174);
            _goal.SetBounds(0, 196, 88, 42);
            Controls.Add(_goal);
            _toggle.SetBounds(96, 196, 152, 42);
            _toggle.Click += (s, e) =>
            {
                if (_reader == null) Start();
                else Stop();
            };
            Controls.Add(_toggle);

            _status = AddLabel("Результатов: 0", 244);
            _details = AddLabel("Сессия ещё не началась", 266);
            _experience = AddLabel("Опыт сбора: 0", 288);
            _resources = new ListView
            {
                Bounds = new Rectangle(0, 312, 248, 62), View = View.Details,
                FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BackColor = Theme.Surface, ForeColor = Theme.TextMuted, Font = Theme.Small,
                BorderStyle = BorderStyle.None
            };
            _resources.Columns.Add("Ресурс", 152);
            _resources.Columns.Add("Собрано", 76, HorizontalAlignment.Right);
            Controls.Add(_resources);
            _timer.Tick += (s, e) => UpdateCount();
        }

        Label AddLabel(string text, int y)
        {
            var label = new Label
            {
                Text = text,
                Bounds = new Rectangle(0, y, 248, 22),
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(label);
            return label;
        }

        public void SetPath(string path)
        {
            if (!string.Equals(_path, path, StringComparison.OrdinalIgnoreCase) && _reader != null) Stop();
            _path = path;
            _pathLabel.Text = string.IsNullOrWhiteSpace(path) ? "Chat.log не выбран" : path;
            _pathLabel.ForeColor = File.Exists(path) ? Theme.TextMuted : Theme.TextFaint;
            _pathTip.SetToolTip(_pathLabel, path);
        }

        public void SuggestSuccess(string text)
        {
            if (_reader == null && (string.IsNullOrWhiteSpace(_match.Box.Text) || _match.Box.Text == GatherStatistics.DefaultSuccess)
                && !string.IsNullOrEmpty(text))
                _match.Box.Text = text;
        }

        void Browse()
        {
            using (var picker = new OpenFileDialog())
            {
                picker.Title = "Выбрать лог игры";
                picker.Filter = "Chat.log|Chat.log|Файлы логов (*.log)|*.log|Все файлы (*.*)|*.*";
                if (File.Exists(_path))
                {
                    picker.InitialDirectory = Path.GetDirectoryName(Path.GetFullPath(_path));
                    picker.FileName = Path.GetFileName(_path);
                }
                if (picker.ShowDialog(FindForm()) == DialogResult.OK && PathSelected != null)
                    PathSelected(picker.FileName);
            }
        }

        void Start()
        {
            string match = _match.Box.Text.Trim();
            if (!File.Exists(_path) || match.Length == 0)
            {
                _status.Text = "Укажи файл и фрагмент строки.";
                return;
            }
            _target = _goal.Value;
            _statistics = new GatherStatistics(match);
            _started = DateTime.Now;
            _signalled = false;
            _reader = ChatLog.Observe(_path, line =>
            {
                lock (_statisticsLock) _statistics.Add(line);
            });
            _elapsed.Restart();
            _timer.Start();
            _match.Enabled = _goal.Enabled = false;
            _toggle.Text = "Стоп";
            UpdateCount();
        }

        void Stop()
        {
            _timer.Stop();
            _elapsed.Stop();
            _reader.Dispose();
            _reader = null;
            UpdateCount();
            _match.Enabled = _goal.Enabled = true;
            _toggle.Text = "Начать";
        }

        void UpdateCount()
        {
            int count;
            long xp;
            System.Collections.Generic.KeyValuePair<string, int>[] resources;
            lock (_statisticsLock) resources = _statistics.Snapshot(out count, out xp);
            if (!_signalled && count >= _target)
            {
                _signalled = true;
                SystemSounds.Asterisk.Play();
            }

            double hours = _elapsed.Elapsed.TotalHours;
            _status.Text = "Результатов: " + count + " / " + _target;
            if (_signalled) _status.Text += " · цель достигнута";
            _details.Text = "Старт " + _started.ToString("HH:mm") + " · " +
                ((int)hours).ToString("00") + _elapsed.Elapsed.ToString(@"\:mm\:ss") +
                (count > 0 && hours > 0 ? " · " + (count / hours).ToString("F0") + " / ч" : "");
            _experience.Text = "Опыт сбора: " + xp.ToString("N0");
            if (_resources.Items.Count == resources.Length && string.Equals(_resources.Tag as string, _status.Text)) return;
            _resources.Tag = _status.Text;
            Array.Sort(resources, (left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(left.Key, right.Key));
            _resources.BeginUpdate();
            _resources.Items.Clear();
            foreach (var resource in resources)
                _resources.Items.Add(new ListViewItem(new[] { resource.Key, resource.Value.ToString("N0") }));
            _resources.EndUpdate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _pathTip.Dispose();
                if (_reader != null) _reader.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
