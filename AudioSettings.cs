using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DreamPad {
    public sealed class AudioFailureEventArgs : EventArgs { public Exception ErrorException; public AudioFailureEventArgs(Exception e) { ErrorException = e; } }

    public static class Routing {
        public static AudioDevice Output, VirtualOutput, Input;
        public static AudioGraph MicGraph;
        public static bool OutputMissing, VirtualOutputMissing, InputMissing;
        public static string MicError;
        public static bool MicActive { get { return MicGraph != null; } }

        private static AudioDevice FindOutput(List<AudioDevice> outputs, string name) {
            if (String.IsNullOrEmpty(name)) return null;
            string directSound = "DirectSound: " + name;
            foreach (AudioDevice d in outputs) {
                if (d.Moniker == null) continue;
                if (d.Name == name || d.Name == directSound) return d;
                if (d.Name.StartsWith("DirectSound: ", StringComparison.OrdinalIgnoreCase) && d.DisplayName == name) return d;
            }
            return null;
        }

        public static void Initialize(Settings data) {
            StopMicrophone();
            Output = null; VirtualOutput = null; Input = null;
            OutputMissing = false; VirtualOutputMissing = false; InputMissing = false;
            MicError = null;

            try {
                var outputs = AudioDevice.Enumerate(false);
                if (!String.IsNullOrEmpty(data.OutputDevice)) {
                    OutputMissing = true;
                    AudioDevice found = FindOutput(outputs, data.OutputDevice);
                    if (found != null) { Output = found; data.OutputDevice = found.Name; OutputMissing = false; }
                }
                if (String.IsNullOrEmpty(data.VirtualOutputDevice)) {
                    foreach (AudioDevice d in outputs) {
                        if (d.Moniker != null && d.Name.IndexOf("CABLE Input", StringComparison.OrdinalIgnoreCase) >= 0) {
                            VirtualOutput = d;
                            data.VirtualOutputDevice = d.Name;
                            break;
                        }
                    }
                } else {
                    VirtualOutputMissing = true;
                    AudioDevice found = FindOutput(outputs, data.VirtualOutputDevice);
                    if (found != null) { VirtualOutput = found; data.VirtualOutputDevice = found.Name; VirtualOutputMissing = false; }
                }
            } catch { }

            try {
                if (!String.IsNullOrEmpty(data.InputDevice)) {
                    InputMissing = true;
                    foreach (AudioDevice d in AudioDevice.Enumerate(true)) {
                        if (d.Moniker != null && d.Name == data.InputDevice) { Input = d; InputMissing = false; break; }
                    }
                }
            } catch { }

            if (Input != null && VirtualOutput != null) StartMicrophone();
        }

        public static void StartMicrophone() {
            StopMicrophone();
            MicError = null;
            if (Input == null || VirtualOutput == null) { MicError = "Pilih input mikrofon dan output virtual."; return; }
            try {
                MicGraph = AudioGraph.Monitor(Input, VirtualOutput, 100);
            } catch (Exception e) {
                MicError = e.Message;
                StopMicrophone();
            }
        }

        public static void StopMicrophone() {
            if (MicGraph != null) {
                try { MicGraph.Dispose(); } catch { }
                MicGraph = null;
            }
        }

        public static void Shutdown() { StopMicrophone(); }

        public static string Summary() {
            if (MicActive) return "Mic aktif ke virtual mic.";
            if (!String.IsNullOrEmpty(MicError)) return "Mic tidak aktif: " + MicError;
            if (OutputMissing) return "Output lokal tidak ditemukan; pilih ulang.";
            if (VirtualOutputMissing) return "Output virtual tidak ditemukan; pilih ulang.";
            if (InputMissing) return "Input mikrofon tidak ditemukan; pilih ulang.";
            if (Input == null) return "Pilih input mikrofon agar mic ikut terkirim.";
            if (VirtualOutput == null) return "Pilih output virtual (VB-CABLE) untuk Discord/game.";
            return "Mic belum aktif.";
        }
    }

    public sealed class RoutedMediaPlayer {
        private AudioGraph localGraph, virtualGraph;
        private string path;
        private double volume = 0.8;
        public event EventHandler<AudioFailureEventArgs> MediaFailed;
        public double Volume {
            get { return volume; }
            set {
                volume = Math.Max(0, Math.Min(1, value));
                int level = (int)(volume * 100);
                if (localGraph != null) try { localGraph.SetVolume(level); } catch (Exception e) { RaiseFailed(e); }
                if (virtualGraph != null) try { virtualGraph.SetVolume(level); } catch (Exception e) { RaiseFailed(e); }
            }
        }
        private void RaiseFailed(Exception e) { var h = MediaFailed; if (h != null) h(this, new AudioFailureEventArgs(e)); }
        public void Open(Uri uri) { path = uri.LocalPath; }
        public void Play() {
            Close();
            if (Routing.OutputMissing) throw new InvalidOperationException("Output lokal tidak ditemukan; pilih ulang di pengaturan audio.");
            if (Routing.VirtualOutputMissing) throw new InvalidOperationException("Output virtual tidak ditemukan; pilih ulang di pengaturan audio.");
            int level = (int)(volume * 100);
            try {
                localGraph = AudioGraph.Play(path, Routing.Output, level);
                if (Routing.VirtualOutput != null) virtualGraph = AudioGraph.Play(path, Routing.VirtualOutput, level);
            } catch {
                Close();
                throw;
            }
        }
        public void Close() {
            if (virtualGraph != null) { try { virtualGraph.Dispose(); } catch { } virtualGraph = null; }
            if (localGraph != null) { try { localGraph.Dispose(); } catch { } localGraph = null; }
        }
    }

    public sealed class AudioSettingsDialog : Form {
        private readonly Settings data; private readonly Action save;
        private ComboBox output = new ComboBox(), virtualOutput = new ComboBox(), input = new ComboBox();
        private NeuButton mic = new NeuButton(); private Label message = new Label();
        private string enumerationError;

        public AudioSettingsDialog(Settings data, Action save) {
            this.data = data; this.save = save;
            Text = "Pengaturan audio DreamPad"; ClientSize = new Size(600, 456); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F); BackColor = Theme.Background; ForeColor = Theme.Text;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            StyleCombo(output); StyleCombo(virtualOutput); StyleCombo(input);
            var outLabel = new Label { Text = "Output lokal (kamu dengar)", Left = 24, Top = 30, AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Background };
            var outBox = new NeuPanel { Sunken = true, Radius = 14, Inset = 2, Bounds = new Rectangle(218, 14, 358, 42) };
            output.SetBounds(10, 6, 338, 28); outBox.Controls.Add(output);
            var virtualLabel = new Label { Text = "Output virtual (VB-CABLE)", Left = 24, Top = 80, AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Background };
            var virtualBox = new NeuPanel { Sunken = true, Radius = 14, Inset = 2, Bounds = new Rectangle(218, 64, 358, 42) };
            virtualOutput.SetBounds(10, 6, 338, 28); virtualBox.Controls.Add(virtualOutput);
            var inLabel = new Label { Text = "Input mikrofon", Left = 24, Top = 130, AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Background };
            var inBox = new NeuPanel { Sunken = true, Radius = 14, Inset = 2, Bounds = new Rectangle(218, 114, 358, 42) };
            input.SetBounds(10, 6, 338, 28); inBox.Controls.Add(input);

            mic.SetBounds(24, 172, 175, 40); mic.ForeColor = Theme.Text; mic.FillColor = Theme.Background;
            message.SetBounds(216, 164, 364, 60); message.ForeColor = Theme.Text; message.BackColor = Theme.Background;

            var notePanel = new NeuPanel { Bounds = new Rectangle(20, 236, 560, 130), Radius = 20, Inset = 6 };
            var note = new Label {
                Left = 14, Top = 10, Width = 532, Height = 112, Font = new Font("Segoe UI", 9F), ForeColor = Theme.MutedText, BackColor = Theme.Background,
                Text = "Soundboard dikirim ke output lokal (kamu dengar) dan output virtual. Mic fisik diteruskan otomatis ke output virtual, jadi Discord/Valorant menerima mic + soundboard. Di Discord/Valorant pilih input CABLE Output (VB-Audio Virtual Cable). Jangan pilih output virtual sebagai output lokal. Mic otomatis aktif saat DreamPad berjalan; tombol di samping hanya menghentikan/memulai ulang mic sementara."
            };
            notePanel.Controls.Add(note);
            var close = new NeuButton { Text = "Tutup", Bounds = new Rectangle(465, 398, 115, 40), FillColor = Theme.AccentLight, ForeColor = Theme.Text, DialogResult = DialogResult.OK };
            Controls.AddRange(new Control[] { outLabel, outBox, virtualLabel, virtualBox, inLabel, inBox, mic, message, notePanel, close });
            AcceptButton = close; CancelButton = close;

            try { foreach (AudioDevice d in AudioDevice.Enumerate(false)) output.Items.Add(d); }
            catch (Exception e) { enumerationError = e.Message; }
            if (output.Items.Count == 0) output.Items.Add(new AudioDevice("Default Windows", null));

            virtualOutput.Items.Add(new AudioDevice("Tidak ada / hanya output lokal", null));
            try {
                foreach (AudioDevice d in AudioDevice.Enumerate(false)) if (d.Moniker != null) virtualOutput.Items.Add(d);
            } catch (Exception e) { if (enumerationError == null) enumerationError = e.Message; }

            input.Items.Add(new AudioDevice("Tidak ada / matikan mic", null));
            try {
                foreach (AudioDevice d in AudioDevice.Enumerate(true)) if (d.Moniker != null) input.Items.Add(d);
            } catch (Exception e) { if (enumerationError == null) enumerationError = e.Message; }

            bool outputMissing = Routing.OutputMissing;
            bool virtualMissing = Routing.VirtualOutputMissing;
            bool inputMissing = Routing.InputMissing;
            int outputIndex = 0, virtualIndex = 0, inputIndex = 0;
            if (!String.IsNullOrEmpty(data.OutputDevice)) {
                for (int n = 1; n < output.Items.Count; n++) if (((AudioDevice)output.Items[n]).Name == data.OutputDevice) { outputIndex = n; break; }
            }
            if (!String.IsNullOrEmpty(data.VirtualOutputDevice)) {
                for (int n = 1; n < virtualOutput.Items.Count; n++) if (((AudioDevice)virtualOutput.Items[n]).Name == data.VirtualOutputDevice) { virtualIndex = n; break; }
                if (virtualIndex == 0) virtualMissing = true;
            }
            if (!String.IsNullOrEmpty(data.InputDevice)) {
                for (int n = 1; n < input.Items.Count; n++) if (((AudioDevice)input.Items[n]).Name == data.InputDevice) { inputIndex = n; break; }
                if (inputIndex == 0) inputMissing = true;
            }
            output.SelectedIndex = outputIndex; virtualOutput.SelectedIndex = virtualIndex; input.SelectedIndex = inputIndex;

            if (outputMissing || virtualMissing || inputMissing) {
                if (outputMissing) data.OutputDevice = "";
                if (virtualMissing) data.VirtualOutputDevice = "";
                if (inputMissing) data.InputDevice = "";
                Routing.Initialize(data);
                save();
            }

            output.SelectedIndexChanged += delegate { DeviceChanged(); };
            virtualOutput.SelectedIndexChanged += delegate { DeviceChanged(); };
            input.SelectedIndexChanged += delegate { DeviceChanged(); };
            mic.Click += delegate {
                if (Routing.MicActive) {
                    Routing.StopMicrophone();
                    UpdateState("Mic dihentikan sementara.");
                    return;
                }
                if (Routing.Input == null || Routing.VirtualOutput == null) {
                    Routing.MicError = "Pilih input mikrofon dan output virtual terlebih dahulu.";
                    UpdateState("");
                    return;
                }
                Routing.StartMicrophone();
                UpdateState(Routing.MicActive ? "Mic aktif." : "");
            };

            string initial = "";
            if (enumerationError != null) initial = "Gagal membaca daftar perangkat: " + enumerationError;
            else if (outputMissing) initial = "Output lokal tersimpan tidak ditemukan; memakai Default Windows.";
            else if (virtualMissing) initial = "Output virtual tersimpan tidak ditemukan; pilih ulang.";
            else if (inputMissing) initial = "Input tersimpan tidak ditemukan; pilih ulang input.";
            UpdateState(initial);
        }

        private static void StyleCombo(ComboBox combo) {
            combo.FlatStyle = FlatStyle.Flat; combo.BackColor = Theme.SunkenSurface; combo.ForeColor = Theme.Text;
            combo.DropDownStyle = ComboBoxStyle.DropDownList; combo.DrawMode = DrawMode.OwnerDrawFixed; combo.ItemHeight = 22; combo.Font = new Font("Segoe UI", 9.5F);
            combo.DrawItem += DrawComboItem;
        }

        private static void DrawComboItem(object sender, DrawItemEventArgs e) {
            if (e.Index < 0) return;
            var combo = (ComboBox)sender;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Theme.AccentLight : Theme.SunkenSurface)) e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), e.Font, e.Bounds, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void UpdateState(string prefix) {
            mic.Text = Routing.MicActive ? "Hentikan mic" : "Mulai mic";
            mic.FillColor = Routing.MicActive ? Theme.Accent : Theme.Background;
            string summary = Routing.Summary();
            message.Text = String.IsNullOrEmpty(prefix) ? summary : prefix + " " + summary;
        }

        private void DeviceChanged() {
            Routing.StopMicrophone();
            var selectedOutput = output.SelectedItem as AudioDevice;
            var selectedVirtual = virtualOutput.SelectedItem as AudioDevice;
            var selectedInput = input.SelectedItem as AudioDevice;
            data.OutputDevice = selectedOutput != null && selectedOutput.Moniker != null ? selectedOutput.Name : "";
            data.VirtualOutputDevice = selectedVirtual != null && selectedVirtual.Moniker != null ? selectedVirtual.Name : "";
            data.InputDevice = selectedInput != null && selectedInput.Moniker != null ? selectedInput.Name : "";
            Routing.Initialize(data);
            save();
            UpdateState("Perangkat audio disimpan.");
        }
    }
}
