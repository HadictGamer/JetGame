using System;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

// Reads the Mach Zero Arduino HOTAS over USB serial and drives its LCD + 7-segment.
// Needs: Project Settings > Player > Api Compatibility Level = .NET Framework
// Close the Arduino IDE Serial Monitor before pressing Play (only one app can own the port).
public class ArduinoHOTAS : MonoBehaviour
{
    public static ArduinoHOTAS Instance { get; private set; }

    [Header("Connection")]
    public string portName = "COM3";   // check Arduino IDE > Tools > Port
    public int baudRate = 115200;

    [Header("Axis options")]
    public bool invertRoll;
    public bool invertPitch;
    public bool invertYaw;

    // ----- Inputs: read these from the jet controller -----
    public float Roll { get; private set; }      // -1..1
    public float Pitch { get; private set; }     // -1..1
    public float Yaw { get; private set; }       // -1..1
    public float Throttle { get; private set; }  // 0..1
    public bool Button { get; private set; }
    public bool ButtonDown { get; private set; } // true only on the press frame
    public bool Connected => port != null && port.IsOpen && Time.unscaledTime - lastPacketTime < 1f;

    // ----- Outputs: set these from the game every frame -----
    [HideInInspector] public string lcdLine1 = "";
    [HideInInspector] public string lcdLine2 = "";
    [HideInInspector] public char digit = '-';   // '0'-'9', '-' or ' '

    SerialPort port;
    Thread readThread;
    volatile bool running;
    readonly object lockObj = new object();
    int rRoll, rPitch, rYaw, rThr, rBtn;
    bool fresh, lastBtn;
    float lastPacketTime = -10f, nextSend;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start() => Open();

    void Open()
    {
        try
        {
            port = new SerialPort(portName, baudRate)
            {
                ReadTimeout = 100,
                WriteTimeout = 50,
                NewLine = "\n",
                DtrEnable = true
            };
            port.Open();
            running = true;
            readThread = new Thread(ReadLoop) { IsBackground = true };
            readThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"HOTAS: could not open {portName} ({e.Message}). Keyboard/mouse still work.");
            port = null;
        }
    }

    void ReadLoop()
    {
        while (running)
        {
            try
            {
                string line = port.ReadLine().Trim();
                if (!line.StartsWith("J,")) continue;
                string[] p = line.Split(',');
                if (p.Length < 6) continue;
                int a = int.Parse(p[1]), b = int.Parse(p[2]), c = int.Parse(p[3]);
                int t = int.Parse(p[4]), btn = int.Parse(p[5]);
                lock (lockObj) { rRoll = a; rPitch = b; rYaw = c; rThr = t; rBtn = btn; fresh = true; }
            }
            catch (TimeoutException) { }
            catch (Exception) { if (!running) break; }
        }
    }

    void Update()
    {
        lock (lockObj)
        {
            if (fresh)
            {
                fresh = false;
                lastPacketTime = Time.unscaledTime;
                Roll = (invertRoll ? -rRoll : rRoll) / 1000f;
                Pitch = (invertPitch ? -rPitch : rPitch) / 1000f;
                Yaw = (invertYaw ? -rYaw : rYaw) / 1000f;
                Throttle = rThr / 1000f;
                Button = rBtn == 1;
            }
        }
        ButtonDown = Button && !lastBtn;
        lastBtn = Button;

        if (port != null && port.IsOpen && Time.unscaledTime >= nextSend)
        {
            nextSend = Time.unscaledTime + 0.1f;   // 10 Hz is plenty for the LCD
            try { port.Write(Fit(lcdLine1) + "|" + Fit(lcdLine2) + "|" + digit + "\n"); }
            catch (Exception) { }
        }
    }

    static string Fit(string s)
    {
        s = (s ?? "").Replace("|", " ");
        return s.Length > 16 ? s.Substring(0, 16) : s.PadRight(16);
    }

    void OnApplicationQuit() => Close();
    void OnDestroy() { if (Instance == this) Close(); }

    void Close()
    {
        running = false;
        try { readThread?.Join(200); } catch { }
        try { if (port != null && port.IsOpen) port.Close(); } catch { }
        port = null;
    }
}
