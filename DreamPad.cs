using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Runtime.InteropServices;
using System.Reflection;
[assembly: AssemblyTitle("DreamPad")]
[assembly: AssemblyDescription("Soundboard eksperimental Windows dengan shortcut global, routing output lokal + virtual mic, dan penerusan mikrofon")]
[assembly: AssemblyProduct("DreamPad")]
[assembly: AssemblyCompany("DreamPad Project")]
[assembly: AssemblyCopyright("Copyright (c) 2026 DreamPad Project")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: AssemblyInformationalVersion("1.2.0")]
namespace DreamPad {
    public class SoundSlot { public string FilePath = ""; public int Key = 0; public int Modifiers = 0; }
    public class Settings { public int Volume = 80; public string OutputDevice = ""; public string VirtualOutputDevice = ""; public string InputDevice = ""; public int StopKey = 0; public int StopModifiers = 0; public SoundSlot[] Slots = new SoundSlot[20]; }
    static class Program {
        [STAThread] static void Main() { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new MainWindow()); }
    }
    public class MainWindow : Form {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);
        const int WM_HOTKEY = 0x0312;
        readonly string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DreamPad", "settings.xml");
        Settings data;
        readonly RoutedMediaPlayer[] players = new RoutedMediaPlayer[20];
        readonly Button[] playButtons = new Button[20];
        readonly Button[] keyButtons = new Button[20];
        readonly bool[] registered = new bool[20];
        readonly NeuCheckBox global = new NeuCheckBox();
        readonly NeuTrackBar volume = new NeuTrackBar();
        readonly NeuStatusLabel status = new NeuStatusLabel();
        Button audioButton;
        bool capturing; bool stopRegistered; Button stopKeyButton;
        public MainWindow() {
            data = LoadSettings(); Routing.Initialize(data);
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Text = "DreamPad - soundboard eksperimental"; ClientSize = new Size(900, 720); MinimumSize = new Size(850, 600); StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F); BackColor = Theme.Background; ForeColor = Theme.Text;
            var header = new NeuPanel { Dock = DockStyle.Top, Height = 230, Radius = 26, Inset = 8 };
            var title = new Label { Text = "DREAMPAD", Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Theme.Text, BackColor = Theme.Background, AutoSize = true, Location = new Point(20, 12) };
            var subtitle = new Label { Text = "20 slot suara  |  Klik untuk putar  |  Atur tombol untuk tiap slot", ForeColor = Theme.MutedText, BackColor = Theme.Background, AutoSize = true, Location = new Point(22, 52) };
            global.Text = "Shortcut global"; global.SetBounds(20, 80, 150, 28); global.CheckedChanged += delegate { RefreshHotkeys(); };
            var stop = MakeButton("Stop semua", 175, 74, 120, 38, true); stop.FillColor = Theme.Accent; stop.Click += delegate { StopAll(); };
            var volLabel = new Label { Text = "Volume", AutoSize = true, ForeColor = Theme.MutedText, BackColor = Theme.Background, Location = new Point(315, 84) };
            volume.SetBounds(384, 72, 160, 42); volume.Minimum = 0; volume.Maximum = 100; volume.TickFrequency = 20; volume.Value = data.Volume;
            volume.ValueChanged += delegate { data.Volume = volume.Value; foreach (var p in players) if (p != null) p.Volume = volume.Value / 100.0; SaveSettings(); };
            status.SetBounds(560, 72, 320, 50); status.Text = "Shortcut bekerja saat jendela aktif.";
            header.Controls.AddRange(new Control[] { title, subtitle, global, stop, volLabel, volume, status });
            stopKeyButton = MakeButton(data.StopKey == 0 ? "Atur shortcut stop" : "Stop: " + KeyName(data.StopKey, data.StopModifiers), 20, 125, 260, 38); stopKeyButton.Click += delegate { ChooseStopKey(); }; header.Controls.Add(stopKeyButton);
            audioButton = MakeButton("Pengaturan audio", 20, 175, 220, 38, true);
            audioButton.Click += delegate {
                using (var dialog = new AudioSettingsDialog(data, SaveSettings)) dialog.ShowDialog(this);
                RefreshAudioStatus(true);
            };
            header.Controls.Add(audioButton);
            FormClosed += delegate { Routing.Shutdown(); UnregisterAll(); StopAll(); };
            Shown += delegate { RefreshAudioStatus(true); };

            var rows = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(10, 8, 10, 10), BackColor = Theme.Background };
            for (int i = 0; i < 20; i++) rows.Controls.Add(CreateRow(i));
            Controls.Add(rows); Controls.Add(header);
        }
        void RefreshAudioStatus(bool showSummary) {
            audioButton.Text = Routing.MicActive ? "Audio: mic aktif" : "Pengaturan audio";
            if (showSummary) status.Text = Routing.Summary();
        }
        NeuButton MakeButton(string caption, int x, int y, int w, int h, bool accent = false) {
            var b = new NeuButton { Text = caption, ForeColor = Theme.Text, FillColor = accent ? Theme.AccentLight : Theme.Background };
            b.SetBounds(x, y, w, h); return b;
        }
        Control CreateRow(int index) {
            var row = new NeuPanel { Width = 838, Height = 54, Margin = new Padding(0, 0, 0, 9), Radius = 19, Inset = 6 };
            var number = new Label { Text = (index + 1).ToString("00"), AutoSize = true, ForeColor = Theme.MutedText, BackColor = Theme.Background, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(14, 18) };
            var play = MakeButton("Slot kosong", 55, 7, 345, 40, true); play.TextAlign = ContentAlignment.MiddleLeft; play.Click += delegate { Play(index); }; playButtons[index] = play;
            var choose = MakeButton("Pilih sound", 410, 7, 110, 40); choose.Click += delegate { ChooseSound(index); };
            var key = MakeButton("Atur tombol", 530, 7, 175, 40); key.Click += delegate { ChooseKey(index); }; keyButtons[index] = key;
            var clear = MakeButton("Hapus", 715, 7, 105, 40); clear.Click += delegate { ClearSlot(index); };
            row.Controls.AddRange(new Control[] { number, play, choose, key, clear }); UpdateRow(index); return row;
        }
        void UpdateRow(int i) {
            var slot = data.Slots[i];
            bool hasSound = !String.IsNullOrEmpty(slot.FilePath);
            playButtons[i].Text = hasSound ? "  Putar: " + Path.GetFileName(slot.FilePath) : "  Slot kosong - pilih sound";
            if (playButtons[i] is NeuButton) ((NeuButton)playButtons[i]).FillColor = hasSound ? Theme.AccentLight : Theme.Background;
            keyButtons[i].Text = slot.Key == 0 ? "Atur tombol" : KeyName(slot.Key, slot.Modifiers);
            if (keyButtons[i] is NeuButton) ((NeuButton)keyButtons[i]).FillColor = slot.Key == 0 ? Theme.Background : Theme.AccentLight;
        }
        Settings LoadSettings() {
            Settings loaded = null;
            try { if (File.Exists(settingsPath)) using (var f = File.OpenRead(settingsPath)) loaded = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(f); }
            catch (Exception e) { MessageBox.Show("Pengaturan tidak dapat dibaca: " + e.Message, "DreamPad"); }
            if (loaded == null) loaded = new Settings();
            if (loaded.OutputDevice == null) loaded.OutputDevice = "";
            if (loaded.VirtualOutputDevice == null) loaded.VirtualOutputDevice = "";
            if (loaded.InputDevice == null) loaded.InputDevice = "";
            if (loaded.OutputDevice.IndexOf("Voicemeeter", StringComparison.OrdinalIgnoreCase) >= 0) loaded.OutputDevice = "";
            if (loaded.VirtualOutputDevice.IndexOf("Voicemeeter", StringComparison.OrdinalIgnoreCase) >= 0) loaded.VirtualOutputDevice = "";
            if (loaded.InputDevice.IndexOf("Voicemeeter", StringComparison.OrdinalIgnoreCase) >= 0) loaded.InputDevice = "";
            if (loaded.StopKey < 0 || loaded.StopKey > 255 || loaded.StopModifiers < 0 || loaded.StopModifiers > 7) { loaded.StopKey = 0; loaded.StopModifiers = 0; }
            var slots = new SoundSlot[20]; for (int i = 0; i < slots.Length; i++) {
                slots[i] = loaded.Slots != null && i < loaded.Slots.Length && loaded.Slots[i] != null ? loaded.Slots[i] : new SoundSlot();
                if (slots[i].FilePath == null) slots[i].FilePath = "";
                if (slots[i].Key < 0 || slots[i].Key > 255 || slots[i].Modifiers < 0 || slots[i].Modifiers > 7) { slots[i].Key = 0; slots[i].Modifiers = 0; }
            }
            loaded.Slots = slots; loaded.Volume = Math.Max(0, Math.Min(100, loaded.Volume)); return loaded;
        }
        void SaveSettings() {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)); string temp = settingsPath + ".tmp";
                using (var f = File.Create(temp)) new XmlSerializer(typeof(Settings)).Serialize(f, data);
                if (File.Exists(settingsPath)) File.Replace(temp, settingsPath, null); else File.Move(temp, settingsPath);
            } catch (Exception e) { status.Text = "Gagal menyimpan: " + e.Message; }
        }
        void ChooseSound(int i) {
            using (var dialog = new OpenFileDialog { Title = "Pilih suara untuk slot " + (i + 1), Filter = "Audio (*.mp3;*.wav;*.wma)|*.mp3;*.wav;*.wma|Semua file|*.*", CheckFileExists = true }) {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (players[i] != null) { players[i].Close(); players[i] = null; }
                data.Slots[i].FilePath = dialog.FileName; UpdateRow(i); SaveSettings(); RefreshHotkeys();
            }
        }
        void ClearSlot(int i) {
            if (players[i] != null) { players[i].Close(); players[i] = null; }
            data.Slots[i] = new SoundSlot(); UpdateRow(i); SaveSettings(); RefreshHotkeys();
        }
        void Play(int i) {
            string path = data.Slots[i].FilePath;
            if (String.IsNullOrEmpty(path)) { ChooseSound(i); return; }
            if (!File.Exists(path)) { MessageBox.Show("File tidak ditemukan. Pilih ulang sound untuk slot " + (i + 1) + ".", "DreamPad"); return; }
            try {
                if (players[i] != null) players[i].Close();
                var p = new RoutedMediaPlayer(); players[i] = p; p.Volume = data.Volume / 100.0;
                p.MediaFailed += (sender, e) => { status.Text = "Gagal memutar slot " + (i + 1) + ": " + e.ErrorException.Message; };
                p.Open(new Uri(path, UriKind.Absolute)); p.Play();
                status.Text = "Memutar slot " + (i + 1) + (Routing.VirtualOutput == null ? " (output virtual belum diatur)" : "");
            } catch (Exception e) { status.Text = "Gagal memutar: " + e.Message; }
        }
        void StopAll() { for (int i = 0; i < players.Length; i++) if (players[i] != null) { players[i].Close(); players[i] = null; } status.Text = "Semua suara dihentikan."; }
        static string KeyName(int key, int mods) {
            return ((mods & 2) != 0 ? "Ctrl + " : "") + ((mods & 1) != 0 ? "Alt + " : "") + ((mods & 4) != 0 ? "Shift + " : "") + ((Keys)key).ToString();
        }
        static int ModBits(Keys keys) { return ((keys & Keys.Control) != 0 ? 2 : 0) | ((keys & Keys.Alt) != 0 ? 1 : 0) | ((keys & Keys.Shift) != 0 ? 4 : 0); }
        void ChooseKey(int i) {
            capturing = true; UnregisterAll();
            try {
                using (var dialog = new KeyCapture()) {
                    if (dialog.ShowDialog(this) == DialogResult.OK) {
                        if (dialog.KeyCode != 0 && dialog.KeyCode == data.StopKey && dialog.Modifiers == data.StopModifiers) { MessageBox.Show("Shortcut sudah dipakai untuk stop.", "DreamPad"); return; }
                        for (int j = 0; j < 20; j++) if (j != i && dialog.KeyCode != 0 && data.Slots[j].Key == dialog.KeyCode && data.Slots[j].Modifiers == dialog.Modifiers) {
                            MessageBox.Show("Shortcut sudah dipakai slot " + (j + 1) + ".", "DreamPad"); return;
                        }
                        data.Slots[i].Key = dialog.KeyCode; data.Slots[i].Modifiers = dialog.Modifiers; UpdateRow(i); SaveSettings();
                    }
                }
            } finally { capturing = false; RefreshHotkeys(); }
        }
        void ChooseStopKey() { capturing = true; UnregisterAll(); try { using (var d = new KeyCapture()) { if (d.ShowDialog(this) != DialogResult.OK) return; for (int j = 0; j < 20; j++) if (d.KeyCode != 0 && data.Slots[j].Key == d.KeyCode && data.Slots[j].Modifiers == d.Modifiers) { MessageBox.Show("Shortcut sudah dipakai slot " + (j + 1) + ".", "DreamPad"); return; } data.StopKey = d.KeyCode; data.StopModifiers = d.Modifiers; stopKeyButton.Text = data.StopKey == 0 ? "Atur shortcut stop" : "Stop: " + KeyName(data.StopKey, data.StopModifiers); SaveSettings(); } } finally { capturing = false; RefreshHotkeys(); } }
        void UnregisterAll() { if (!IsHandleCreated) return; if (stopRegistered) { UnregisterHotKey(Handle, 120); stopRegistered = false; } for (int i = 0; i < 20; i++) if (registered[i]) { UnregisterHotKey(Handle, 100 + i); registered[i] = false; } }
        void RefreshHotkeys() {
            UnregisterAll(); if (!global.Checked || capturing) { status.Text = "Shortcut bekerja saat jendela aktif."; return; }
            string failed = "";
            if (data.StopKey != 0) { stopRegistered = RegisterHotKey(Handle, 120, (uint)(data.StopModifiers | 0x4000), (uint)data.StopKey); if (!stopRegistered) failed += "stop "; }
            for (int i = 0; i < 20; i++) {
                var slot = data.Slots[i]; if (slot.Key == 0 || String.IsNullOrEmpty(slot.FilePath)) continue;
                registered[i] = RegisterHotKey(Handle, 100 + i, (uint)(slot.Modifiers | 0x4000), (uint)slot.Key);
                if (!registered[i]) failed += (i + 1) + " ";
            }
            status.Text = failed.Length == 0 ? "Shortcut global aktif." : "Shortcut global gagal: slot " + failed;
        }
        protected override void WndProc(ref Message m) {
            if (m.Msg == WM_HOTKEY && !capturing && m.WParam.ToInt32() == 120) { StopAll(); return; }
            if (m.Msg == WM_HOTKEY && !capturing) { int i = m.WParam.ToInt32() - 100; if (i >= 0 && i < 20) { Play(i); return; } }
            base.WndProc(ref m);
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keys) {
            if (!capturing && data != null && data.StopKey != 0 && data.StopKey == (int)(keys & Keys.KeyCode) && data.StopModifiers == ModBits(keys)) { StopAll(); return true; }
            if (!capturing && data != null) for (int i = 0; i < 20; i++) if (data.Slots[i].Key != 0 && data.Slots[i].Key == (int)(keys & Keys.KeyCode) && data.Slots[i].Modifiers == ModBits(keys)) { Play(i); return true; }
            return base.ProcessCmdKey(ref msg, keys);
        }
    }
    public class KeyCapture : Form {
        public int KeyCode; public int Modifiers;
        public KeyCapture() {
            Text = "Atur shortcut"; ClientSize = new Size(465, 170); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; KeyPreview = true;
            Font = new Font("Segoe UI", 10F); BackColor = Theme.Background; ForeColor = Theme.Text;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var card = new NeuPanel { Bounds = new Rectangle(10, 8, 445, 90), Radius = 20, Inset = 6 };
            var prompt = new Label { Text = "Tekan tombol atau kombinasi Ctrl / Alt / Shift + tombol.\nTutup jendela untuk batal. Tombol Windows dan shortcut sistem mungkin tidak tersedia.", AutoSize = false, Location = new Point(16, 12), Size = new Size(413, 58), ForeColor = Theme.Text, BackColor = Theme.Background };
            card.Controls.Add(prompt);
            var clear = new NeuButton { Text = "Hapus shortcut", FillColor = Theme.AccentLight, ForeColor = Theme.Text, Bounds = new Rectangle(20, 112, 170, 40) };
            clear.Click += delegate { KeyCode = 0; Modifiers = 0; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(card); Controls.Add(clear);
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keys) {
            Keys code = keys & Keys.KeyCode;
            if (code == Keys.ShiftKey || code == Keys.ControlKey || code == Keys.Menu || code == Keys.LShiftKey || code == Keys.RShiftKey || code == Keys.LControlKey || code == Keys.RControlKey || code == Keys.LMenu || code == Keys.RMenu || code == Keys.LWin || code == Keys.RWin) return true;
            KeyCode = (int)code; Modifiers = ((keys & Keys.Control) != 0 ? 2 : 0) | ((keys & Keys.Alt) != 0 ? 1 : 0) | ((keys & Keys.Shift) != 0 ? 4 : 0);
            DialogResult = DialogResult.OK; Close(); return true;
        }
    }
}
