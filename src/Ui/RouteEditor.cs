using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class RouteEditor : Panel
    {
        readonly RouteMap _map = new RouteMap { Dock = DockStyle.Fill };
        readonly TextBox _links;
        readonly ListBox _stops;
        readonly Label _pin;
        readonly Label _status;
        readonly Label _keys;
        readonly Btn _record;
        readonly Btn _import;
        readonly Btn _assign;
        readonly Btn _chooseKey;
        MacroDef _macro;
        List<MacroAction> _points = new List<MacroAction>();
        RoutePosition _selected;

        public event Action Record;
        public event Action ChooseKey;
        public event Action Save;

        public RouteEditor()
        {
            BackColor = Theme.Surface;
            var controls = new TableLayoutPanel
            {
                Dock = DockStyle.Right, Width = 292, Padding = new Padding(16, 0, 0, 0),
                ColumnCount = 1, RowCount = 11
            };
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int height in new[] { 30, 42, 28, 70, 40, 26, -1, 28, 40, 44, 4 })
                controls.RowStyles.Add(height < 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));

            _keys = LabelAt(controls, 0, "");
            _chooseKey = ButtonAt(controls, 1, "Клавиша отметки…", () => { if (ChooseKey != null) ChooseKey(); });
            LabelAt(controls, 2, "Метки [pos:…] из игры или базы");
            _links = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.Deep, ForeColor = Theme.TextStrong, BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Small, WordWrap = false
            };
            controls.Controls.Add(_links, 0, 3);
            _import = ButtonAt(controls, 4, "Показать метки", Import);
            LabelAt(controls, 5, "Чекпоинты по порядку записи");
            _stops = new ListBox
            {
                Dock = DockStyle.Fill, BackColor = Theme.Deep, ForeColor = Theme.TextStrong,
                BorderStyle = BorderStyle.None, Font = Theme.Small, IntegralHeight = false
            };
            controls.Controls.Add(_stops, 0, 6);
            _pin = LabelAt(controls, 7, "Выбери метку на карте");
            _pin.AutoEllipsis = true;
            _assign = ButtonAt(controls, 8, "Привязать к чекпоинту", Assign);
            _assign.Enabled = false;
            _stops.SelectedIndexChanged += (s, e) => SetAssignEnabled();
            _record = ButtonAt(controls, 9, "Записать круг", () => { if (Record != null) Record(); });
            _record.Kind = Btn.Look.Primary;

            _status = new Label
            {
                Dock = DockStyle.Bottom, Height = 32, Font = Theme.Small, ForeColor = Theme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _map.PinClicked += point =>
            {
                _selected = point;
                _map.SelectedPin = point;
                _pin.Text = point.ToString();
                _map.Invalidate();
                SetAssignEnabled();
            };
            var canvas = new Panel { Dock = DockStyle.Fill };
            canvas.Controls.Add(_map);
            canvas.Controls.Add(_status);
            Controls.Add(canvas);
            Controls.Add(controls);
        }

        static Label LabelAt(TableLayoutPanel panel, int row, string text)
        {
            var label = new Label { Text = text, Dock = DockStyle.Fill, Font = Theme.Small,
                ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
            panel.Controls.Add(label, 0, row);
            return label;
        }

        static Btn ButtonAt(TableLayoutPanel panel, int row, string text, Action click)
        {
            var button = new Btn { Text = text, Dock = DockStyle.Fill, Kind = Btn.Look.Secondary };
            button.Click += (s, e) => click();
            panel.Controls.Add(button, 0, row);
            return button;
        }

        public void SetMacro(MacroDef macro)
        {
            if (_macro != macro)
            {
                _macro = macro;
                _links.Text = macro == null ? "" : macro.RoutePositions;
                _selected = null;
                _map.SelectedPin = null;
                _pin.Text = "Выбери метку на карте";
            }
            Enabled = macro != null;
            _keys.Text = macro == null ? "" : "Отметка " + MarkerName(macro.RouteMarkerVk) + "  ·  финиш Esc";
            RefreshMap();
        }

        public static string MarkerName(int vk)
        {
            return vk == 0x30 ? "0 (верхний ряд)" : KeyNames.Get(vk);
        }

        void Import()
        {
            var positions = RoutePosition.Parse(_links.Text);
            if (positions.Count == 0)
            {
                MessageBox.Show(FindForm(), "Вставь хотя бы одну метку формата [pos:…].", "Маршрут");
                return;
            }
            if (positions.Select(p => p.Map).Distinct().Count() > 1 ||
                _map.Stops.Any(p => p != null && p.Map != positions[0].Map))
            {
                MessageBox.Show(FindForm(), "Для одного круга используй метки одной локации.", "Маршрут");
                return;
            }
            _macro.RoutePositions = string.Join(Environment.NewLine, positions.Select(p => p.Code));
            _links.Text = _macro.RoutePositions;
            _selected = null;
            _map.SelectedPin = null;
            _pin.Text = "Выбери метку на карте";
            RefreshMap();
            if (Save != null) Save();
        }

        void Assign()
        {
            int index = _stops.SelectedIndex;
            if (_selected == null || index < 0 || index >= _points.Count) return;
            _points[index].RoutePosition = _selected.Code;
            RefreshMap();
            if (Save != null) Save();
        }

        void SetAssignEnabled()
        {
            _assign.Enabled = _selected != null && _stops.SelectedIndex >= 0 && _links.Enabled;
        }

        void RefreshMap()
        {
            _points = _macro == null ? new List<MacroAction>() : _macro.Actions.Where(a => a.Kind == ActionKind.GatherPoint).ToList();
            _map.Pins = RoutePosition.Parse(_macro == null ? "" : _macro.RoutePositions);
            _map.Stops = _points.Select(p => RoutePosition.Parse(p.RoutePosition).FirstOrDefault()).ToList();
            int selected = _stops.SelectedIndex;
            _stops.Items.Clear();
            for (int i = 0; i < _points.Count; i++)
                _stops.Items.Add((i + 1) + ". " + (_map.Stops[i] == null ? "Без координат" : _map.Stops[i].ToString()));
            if (selected >= 0 && selected < _points.Count) _stops.SelectedIndex = selected;
            else if (_points.Count > 0) _stops.SelectedIndex = 0;
            SetAssignEnabled();
            _map.Invalidate();
        }

        public void UpdateState(Recorder recorder, MacroRunner runner)
        {
            bool recording = recorder != null && recorder.Route;
            _links.Enabled = _import.Enabled = _chooseKey.Enabled = _stops.Enabled = !recording;
            SetAssignEnabled();
            _record.Text = recording ? "Завершить круг" : "Записать круг";
            int point = runner == null ? -1 : runner.RoutePointIndex;
            string stage = runner == null ? null : runner.RouteStage;
            bool moving = stage == "Перебег";
            if (_map.ActiveStop != point || _map.Moving != moving || moving)
            {
                _map.ActiveStop = point;
                _map.Moving = moving;
                _map.Progress = runner == null ? 0 : runner.RouteLegProgress;
                _map.Invalidate();
            }
            _status.Text = recording
                ? "Запись · " + (recorder.StartMarked ? "старт отмечен" : "старт принят") +
                    " · промежуточных точек " + recorder.Points + " · финиш Esc"
                : point >= 0 ? (moving ? "Участок " + (point + 1) + " → " + ((point + 1) % Math.Max(1, _points.Count) + 1)
                    : "Точка " + (point + 1) + " · " + stage)
                : "Схема по координатам чекпоинтов. Движение точки показано по времени записи.";
        }
    }
}
