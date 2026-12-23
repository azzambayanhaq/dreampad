using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
namespace DreamPad {
    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICreateDevEnum { [PreserveSig] int CreateClassEnumerator(ref Guid category, out IEnumMoniker enumerator, int flags); }
    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyBag { [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.Struct)] out object value, IntPtr errorLog); [PreserveSig] int Write([MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.Struct)] ref object value); }
    [ComImport, Guid("56A868A9-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IGraphBuilder {
        [PreserveSig] int AddFilter(IBaseFilter filter, [MarshalAs(UnmanagedType.LPWStr)] string name);
        [PreserveSig] int RemoveFilter(IBaseFilter filter);
        [PreserveSig] int EnumFilters(out IntPtr e);
        [PreserveSig] int FindFilterByName([MarshalAs(UnmanagedType.LPWStr)] string name, out IBaseFilter filter);
        [PreserveSig] int ConnectDirect(IPin output, IPin input, IntPtr type);
        [PreserveSig] int Reconnect(IPin pin);
        [PreserveSig] int Disconnect(IPin pin);
        [PreserveSig] int SetDefaultSyncSource();
        [PreserveSig] int Connect(IPin output, IPin input);
        [PreserveSig] int Render(IPin pin);
        [PreserveSig] int RenderFile([MarshalAs(UnmanagedType.LPWStr)] string file, [MarshalAs(UnmanagedType.LPWStr)] string playlist);
    }
    [ComImport, Guid("56A86895-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBaseFilter {
        [PreserveSig] int GetClassID(out Guid id);
        [PreserveSig] int Stop();
        [PreserveSig] int Pause();
        [PreserveSig] int Run(long start);
        [PreserveSig] int GetState(int timeout, out int state);
        [PreserveSig] int SetSyncSource(IntPtr clock);
        [PreserveSig] int GetSyncSource(out IntPtr clock);
        [PreserveSig] int EnumPins(out IEnumPins pins);
    }
    [ComImport, Guid("56A86892-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumPins { [PreserveSig] int Next(int count, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex=0)] IPin[] pins, IntPtr fetched); }
    [ComImport, Guid("56A86891-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPin {
        [PreserveSig] int Connect(IPin pin, IntPtr type);
        [PreserveSig] int ReceiveConnection(IPin pin, IntPtr type);
        [PreserveSig] int Disconnect();
        [PreserveSig] int ConnectedTo(out IPin pin);
        [PreserveSig] int ConnectionMediaType(IntPtr type);
        [PreserveSig] int QueryPinInfo(IntPtr info);
        [PreserveSig] int QueryDirection(out int direction);
    }
    [ComImport, Guid("56A868B1-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IMediaControl { [PreserveSig] int Run(); [PreserveSig] int Pause(); [PreserveSig] int Stop(); }
    [ComImport, Guid("56A868B3-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IBasicAudio { [PreserveSig] int put_Volume(int volume); [PreserveSig] int get_Volume(out int volume); }
    public class AudioDevice {
        internal IMoniker Moniker; public string Name;
        public AudioDevice(string name, IMoniker moniker) { Name = name; Moniker = moniker; }
        public string DisplayName { get { const string prefix = "DirectSound: "; return Name != null && Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? Name.Substring(prefix.Length) : Name; } }
        public override string ToString() { return DisplayName; }
        internal IBaseFilter CreateFilter() { object obj; Guid iid = typeof(IBaseFilter).GUID; Moniker.BindToObject(null, null, ref iid, out obj); return (IBaseFilter)obj; }
        public static List<AudioDevice> Enumerate(bool input) {
            var list = new List<AudioDevice>(); if (!input) list.Add(new AudioDevice("Default Windows", null));
            object dev = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("62BE5D10-60EB-11D0-BD3B-00A0C911CE86")));
            IEnumMoniker e = null; Guid category = new Guid(input ? "33D9A762-90C8-11D0-BD43-00A0C911CE86" : "E0F158E1-CB04-11D0-BD4E-00A0C911CE86");
            try {
                if (((ICreateDevEnum)dev).CreateClassEnumerator(ref category, out e, 0) == 0 && e != null) {
                    var items = new IMoniker[1];
                    while (e.Next(1, items, IntPtr.Zero) == 0) {
                        object bag = null;
                        try { Guid iid = typeof(IPropertyBag).GUID; items[0].BindToStorage(null, null, ref iid, out bag); object value; if (((IPropertyBag)bag).Read("FriendlyName", out value, IntPtr.Zero) == 0) list.Add(new AudioDevice(Convert.ToString(value), items[0])); else Marshal.ReleaseComObject(items[0]); }
                        catch { if (items[0] != null) Marshal.ReleaseComObject(items[0]); }
                        finally { if (bag != null) Marshal.ReleaseComObject(bag); }
                    }
                }
            } finally { if (e != null) Marshal.ReleaseComObject(e); Marshal.ReleaseComObject(dev); }
            if (!input) {
                var directSound = new List<AudioDevice>();
                foreach (AudioDevice d in list) if (d.Moniker != null && d.Name != null && d.Name.StartsWith("DirectSound: ", StringComparison.OrdinalIgnoreCase)) directSound.Add(d);
                if (directSound.Count > 0) {
                    var filtered = new List<AudioDevice>();
                    filtered.Add(new AudioDevice("Default Windows", null));
                    filtered.AddRange(directSound);
                    return filtered;
                }
            }
            return list;
        }
    }
    public sealed class AudioGraph : IDisposable {
        private object graph;
        private IGraphBuilder builder;
        private static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
        private AudioGraph(AudioDevice output) {
            graph = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("E436EBB3-524F-11CE-9F53-0020AF0BA770"))); builder = (IGraphBuilder)graph;
            try { if (output != null && output.Moniker != null) { IBaseFilter filter = output.CreateFilter(); try { Check(builder.AddFilter(filter, "Output")); } finally { Marshal.ReleaseComObject(filter); } } } catch { Dispose(); throw; }
            }
            public static AudioGraph Play(string path, AudioDevice output, int volume) {
                var result = new AudioGraph(output);
                try { Check(result.builder.RenderFile(path, null)); result.SetVolume(volume); Check(((IMediaControl)result.graph).Run()); return result; } catch { result.Dispose(); throw; }
                }
                public static AudioGraph Monitor(AudioDevice input, AudioDevice output, int volume) {
                    if (input == null || input.Moniker == null) throw new ArgumentException("Pilih perangkat input.");
                    var result = new AudioGraph(output);
                    try {
                        IBaseFilter filter = input.CreateFilter();
                        try {
                            Check(result.builder.AddFilter(filter, "Input")); IEnumPins pins; Check(filter.EnumPins(out pins));
                            try { var array = new IPin[1]; bool connected = false; while (pins.Next(1, array, IntPtr.Zero) == 0) { try { int direction; Check(array[0].QueryDirection(out direction)); if (direction == 1 && result.builder.Render(array[0]) >= 0) { connected = true; break; } } finally { Marshal.ReleaseComObject(array[0]); } } if (!connected) throw new InvalidOperationException("Input tidak dapat dihubungkan ke output."); } finally { Marshal.ReleaseComObject(pins); }
                            } finally { Marshal.ReleaseComObject(filter); }
                            result.SetVolume(volume); Check(((IMediaControl)result.graph).Run()); return result;
                            } catch { result.Dispose(); throw; }
                            }
                            private void EnsureOutput() { IBaseFilter filter; if (builder.FindFilterByName("Output", out filter) != 0) return; bool connected = false; try { IEnumPins pins; Check(filter.EnumPins(out pins)); try { var p = new IPin[1]; while (pins.Next(1, p, IntPtr.Zero) == 0) { try { int direction; Check(p[0].QueryDirection(out direction)); if (direction == 0) { IPin other; if (p[0].ConnectedTo(out other) == 0) { connected = true; Marshal.ReleaseComObject(other); break; } } } finally { Marshal.ReleaseComObject(p[0]); } } } finally { Marshal.ReleaseComObject(pins); } } finally { Marshal.ReleaseComObject(filter); } if (!connected) throw new InvalidOperationException("Output yang dipilih tidak terhubung."); }
                            public void SetVolume(int value) { if (graph != null) { EnsureOutput(); int level = value <= 0 ? -10000 : (int)(2000.0 * Math.Log10(Math.Min(100, value) / 100.0)); Check(((IBasicAudio)graph).put_Volume(level)); } }
                            public void Dispose() { if (graph != null) { try { ((IMediaControl)graph).Stop(); } finally { Marshal.ReleaseComObject(graph); graph = null; builder = null; } } }
                            }
                            }
