using System;
using System.Drawing;
using System.Windows.Forms;
namespace DreamPad {
    public sealed class AudioFailureEventArgs : EventArgs { public Exception ErrorException; public AudioFailureEventArgs(Exception e) { ErrorException = e; } }
    public static class Routing {
        public static AudioDevice Output, Input; public static AudioGraph Monitor; public static bool OutputMissing;
        public static void StopMonitor() { if (Monitor != null) { Monitor.Dispose(); Monitor = null; } }
        public static void Initialize(Settings data) { Output = null; Input = null; OutputMissing = !String.IsNullOrEmpty(data.OutputDevice); try { if (OutputMissing) foreach (AudioDevice d in AudioDevice.Enumerate(false)) if (d.Moniker != null && d.Name == data.OutputDevice) { Output = d; OutputMissing = false; break; } } catch { } try { if (!String.IsNullOrEmpty(data.InputDevice)) foreach (AudioDevice d in AudioDevice.Enumerate(true)) if (d.Name == data.InputDevice) { Input = d; break; } } catch { } }
    }
    public sealed class RoutedMediaPlayer {
        private AudioGraph graph; private string path; private double volume = 0.8;
        public event EventHandler<AudioFailureEventArgs> MediaFailed;
        public double Volume { get { return volume; } set { volume = Math.Max(0, Math.Min(1, value)); if (graph != null) try { graph.SetVolume((int)(volume * 100)); } catch (Exception e) { if (MediaFailed != null) MediaFailed(this, new AudioFailureEventArgs(e)); } } }
        public void Open(Uri uri) { path = uri.LocalPath; }
        public void Play() { Close(); if (Routing.OutputMissing) throw new InvalidOperationException("Output tidak ditemukan; pilih ulang di pengaturan audio."); graph = AudioGraph.Play(path, Routing.Output, (int)(volume * 100)); }
        public void Close() { if (graph != null) { graph.Dispose(); graph = null; } }
    }
    public sealed class AudioSettingsDialog : Form {
        private readonly Settings data; private readonly Action save;
        private ComboBox output = new ComboBox(), input = new ComboBox(); private Button monitor = new Button(); private Label message = new Label(); private string enumerationError;
        public AudioSettingsDialog(Settings data, Action save) {
            this.data = data; this.save = save;
            Text = "Pengaturan audio DreamPad"; ClientSize = new Size(550, 285); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
            var outLabel = new Label { Text = "Output suara", Left = 18, Top = 20, AutoSize = true }; output.SetBounds(155, 16, 375, 28); output.DropDownStyle = ComboBoxStyle.DropDownList;
            var inLabel = new Label { Text = "Input mikrofon", Left = 18, Top = 62, AutoSize = true }; input.SetBounds(155, 58, 375, 28); input.DropDownStyle = ComboBoxStyle.DropDownList;
            monitor.SetBounds(18, 102, 180, 34); message.SetBounds(210, 101, 320, 38);
            var note = new Label { Left = 18, Top = 150, Width = 515, Height = 82, Text = "Output berlaku untuk suara berikutnya. Monitor meneruskan input ke output terpilih pada 80%; gunakan headphone atau kabel virtual untuk menghindari feedback. Pilihan perangkat disimpan, tetapi monitor selalu mati saat mulai. Untuk aplikasi lain menerima suara sebagai mikrofon diperlukan kabel virtual." };
            var close = new Button { Text = "Tutup", Left = 430, Top = 245, Width = 100, Height = 28, DialogResult = DialogResult.OK }; Controls.AddRange(new Control[] { outLabel, output, inLabel, input, monitor, message, note, close }); AcceptButton = close;

            try {
                foreach (AudioDevice d in AudioDevice.Enumerate(false)) output.Items.Add(d);
            } catch (Exception e) { enumerationError = e.Message; }
            if (output.Items.Count == 0) output.Items.Add(new AudioDevice("Default Windows", null));
            input.Items.Add(new AudioDevice("Tidak ada / matikan monitor", null));
            try {
                foreach (AudioDevice d in AudioDevice.Enumerate(true)) input.Items.Add(d);
            } catch (Exception e) { if (enumerationError == null) enumerationError = e.Message; }

            bool outputMissing = Routing.OutputMissing;
            bool inputMissing = false;
            int outputIndex = 0, inputIndex = 0;
            if (!String.IsNullOrEmpty(data.OutputDevice)) {
                for (int n = 1; n < output.Items.Count; n++) if (((AudioDevice)output.Items[n]).Name == data.OutputDevice) { outputIndex = n; break; }
            }
            if (!String.IsNullOrEmpty(data.InputDevice)) {
                for (int n = 1; n < input.Items.Count; n++) if (((AudioDevice)input.Items[n]).Name == data.InputDevice) { inputIndex = n; break; }
                if (inputIndex == 0) inputMissing = true;
            }
            output.SelectedIndex = outputIndex; input.SelectedIndex = inputIndex;
            if (outputMissing || inputMissing) {
                if (outputMissing) data.OutputDevice = "";
                if (inputMissing) data.InputDevice = "";
                Routing.Initialize(data);
                save();
            }

            output.SelectedIndexChanged += delegate { DeviceChanged(); };
            input.SelectedIndexChanged += delegate { DeviceChanged(); };
            monitor.Text = Routing.Monitor == null ? "Mulai monitor" : "Hentikan monitor";
            monitor.Click += delegate {
                if (Routing.Monitor != null) {
                    Routing.StopMonitor(); monitor.Text = "Mulai monitor"; message.Text = "Monitor dihentikan."; return;
                }
                var selectedInput = input.SelectedItem as AudioDevice;
                if (selectedInput == null || selectedInput.Moniker == null) { message.Text = "Pilih perangkat input terlebih dahulu."; return; }
                if (Routing.Input == null) { message.Text = "Perangkat input tidak ditemukan; pilih ulang."; return; }
                if (Routing.OutputMissing) { message.Text = "Output yang dipilih tidak ditemukan; pilih ulang output."; return; }
                try {
                    Routing.StopMonitor();
                    Routing.Monitor = AudioGraph.Monitor(Routing.Input, Routing.Output, 80);
                    monitor.Text = "Hentikan monitor"; message.Text = "Monitor aktif pada 80%.";
                } catch (Exception e) {
                    Routing.StopMonitor(); monitor.Text = "Mulai monitor"; message.Text = "Gagal memulai monitor: " + e.Message;
                }
            };

            if (enumerationError != null) message.Text = "Gagal membaca daftar perangkat: " + enumerationError;
            else if (outputMissing) message.Text = "Output tersimpan tidak ditemukan; memakai Default Windows.";
            else if (inputMissing) message.Text = "Input tersimpan tidak ditemukan; pilih ulang input.";
            else if (Routing.Monitor != null) message.Text = "Monitor sedang aktif pada 80%.";
            else message.Text = "Monitor mati. Pilih input lalu mulai monitor.";
        }
        private void DeviceChanged() {
            bool wasMonitoring = Routing.Monitor != null;
            if (wasMonitoring) Routing.StopMonitor();
            var selectedOutput = output.SelectedItem as AudioDevice;
            var selectedInput = input.SelectedItem as AudioDevice;
            data.OutputDevice = selectedOutput != null && selectedOutput.Moniker != null ? selectedOutput.Name : "";
            data.InputDevice = selectedInput != null && selectedInput.Moniker != null ? selectedInput.Name : "";
            Routing.Initialize(data);
            save();
            monitor.Text = "Mulai monitor";
            message.Text = wasMonitoring ? "Monitor dihentikan; mulai lagi untuk perangkat baru." : "Perangkat audio disimpan.";
        }
    }
}
