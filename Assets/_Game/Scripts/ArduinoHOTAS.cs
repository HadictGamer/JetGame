using System;
using System.IO.Ports;
using System.Threading;
using JetCombat.Input;
using UnityEngine;

// Reads the Mach Zero Arduino HOTAS over USB serial.
// Packet format: J,<roll>,<pitch>,<yaw>,<throttle>,<button>\n.
// Axis fields are integer thousandths; button is 0 or 1.
public class ArduinoHOTAS : MonoBehaviour
{
    public static ArduinoHOTAS Instance { get; private set; }
    public string portName = "COM3";
    public bool autoDetectPort = true;
    public int baudRate = 115200;
    public float reconnectSeconds = 2f;
    public bool invertRoll, invertPitch, invertYaw;

    public float Roll { get; private set; }
    public float Pitch { get; private set; }
    public float Yaw { get; private set; }
    public float Throttle { get; private set; }
    public bool Button { get; private set; }
    public bool ButtonDown { get; private set; }
    public bool Connected => serialConnected && Time.unscaledTime - lastPacketTime < 1f;
    public bool SerialConnected => serialConnected;
    public string ActivePort => activePort;
    public string LastRawLine => lastRawLine;
    public float LastPacketAge => Time.unscaledTime - lastPacketTime;

    [HideInInspector] public string lcdLine1 = "";
    [HideInInspector] public string lcdLine2 = "";
    [HideInInspector] public char digit = '-';

    private readonly object sync = new object();
    private SerialPort port;
    private Thread readThread;
    private volatile bool running;
    private volatile bool serialConnected;
    private volatile bool serialInputEnabled = true;
    private string activePort = "";
    private string lastRawLine = "";
    private string pendingRawLine = "";
    private int rawRoll, rawPitch, rawYaw, rawThrottle, rawButton;
    private bool packetReady, lastButton;
    private long lastPacketUtcTicks;
    private float lastPacketTime = -10f;
    private float nextSend;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start() => StartReader();

    public void Configure(JoystickFlightInputData data)
    {
        if (data == null) return;
        portName = data.serialPort;
        serialInputEnabled = data.serialEnabled;
        autoDetectPort = data.serialAutoDetectPort;
        baudRate = data.serialBaudRate;
        reconnectSeconds = data.serialReconnectSeconds;
    }

    private void StartReader()
    {
        if (running) return;
        running = true;
        readThread = new Thread(ReadLoop) { IsBackground = true, Name = "ArduinoHOTAS.Serial" };
        readThread.Start();
    }

    private void ReadLoop()
    {
        while (running)
        {
            if (!serialInputEnabled)
            {
                MarkDisconnected();
                Thread.Sleep(250);
                continue;
            }
            if (port == null || !port.IsOpen)
            {
                TryOpenPort();
                if (port == null || !port.IsOpen) Thread.Sleep(Mathf.Max(250, Mathf.RoundToInt(reconnectSeconds * 1000f)));
                continue;
            }
            try
            {
                string line = port.ReadLine().Trim();
                if (!string.IsNullOrEmpty(line))
                {
                    lock (sync) pendingRawLine = line;
                    ParsePacket(line);
                }
            }
            catch (TimeoutException)
            {
                if (DateTime.UtcNow.Ticks - lastPacketUtcTicks > TimeSpan.FromSeconds(2).Ticks)
                    MarkDisconnected();
            }
            catch (Exception) { MarkDisconnected(); }
        }
    }

    private void TryOpenPort()
    {
        string[] candidates;
        try { candidates = autoDetectPort ? SerialPort.GetPortNames() : new[] { portName }; }
        catch { candidates = new[] { portName }; }
        for (int i = 0; running && i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            if (string.IsNullOrEmpty(candidate)) continue;
            try
            {
                SerialPort candidatePort = new SerialPort(candidate, baudRate)
                {
                    ReadTimeout = 250,
                    WriteTimeout = 100,
                    NewLine = "\n",
                    DtrEnable = true
                };
                candidatePort.Open();
                port = candidatePort;
                activePort = candidate;
                serialConnected = true;
                lastPacketUtcTicks = DateTime.UtcNow.Ticks;
                return;
            }
            catch
            {
                try { port?.Close(); } catch { }
                port = null;
            }
        }
        serialConnected = false;
        activePort = "";
    }

    private void ParsePacket(string line)
    {
        if (!line.StartsWith("J,", StringComparison.Ordinal)) return;
        string[] fields = line.Split(',');
        if (fields.Length < 6 || !int.TryParse(fields[1], out int roll) || !int.TryParse(fields[2], out int pitch) ||
            !int.TryParse(fields[3], out int yaw) || !int.TryParse(fields[4], out int throttle) ||
            !int.TryParse(fields[5], out int button)) return;
        lock (sync)
        {
            rawRoll = roll;
            rawPitch = pitch;
            rawYaw = yaw;
            rawThrottle = throttle;
            rawButton = button;
            packetReady = true;
            lastPacketUtcTicks = DateTime.UtcNow.Ticks;
        }
    }

    private void Update()
    {
        bool received = false;
        lock (sync)
        {
            if (!string.IsNullOrEmpty(pendingRawLine)) lastRawLine = pendingRawLine;
            if (packetReady)
            {
                packetReady = false;
                Roll = Mathf.Clamp((invertRoll ? -rawRoll : rawRoll) / 1000f, -1f, 1f);
                Pitch = Mathf.Clamp((invertPitch ? -rawPitch : rawPitch) / 1000f, -1f, 1f);
                Yaw = Mathf.Clamp((invertYaw ? -rawYaw : rawYaw) / 1000f, -1f, 1f);
                Throttle = Mathf.Clamp01(rawThrottle / 1000f);
                Button = rawButton != 0;
                lastPacketTime = Time.unscaledTime;
                received = true;
            }
        }
        ButtonDown = received && Button && !lastButton;
        lastButton = Button;
        if (port != null && port.IsOpen && Time.unscaledTime >= nextSend)
        {
            nextSend = Time.unscaledTime + 0.1f;
            try { port.Write(Fit(lcdLine1) + "|" + Fit(lcdLine2) + "|" + digit + "\n"); }
            catch { MarkDisconnected(); }
        }
    }

    private void MarkDisconnected()
    {
        serialConnected = false;
        try { port?.Close(); } catch { }
        port = null;
        activePort = "";
    }

    private static string Fit(string value)
    {
        string safe = (value ?? "").Replace("|", " ");
        return safe.Length > 16 ? safe.Substring(0, 16) : safe.PadRight(16);
    }

    private void OnApplicationQuit() => Close();
    private void OnDestroy() { if (Instance == this) Close(); }
    private void Close()
    {
        running = false;
        try { readThread?.Join(400); } catch { }
        try { port?.Close(); } catch { }
        port = null;
        serialConnected = false;
    }
}
