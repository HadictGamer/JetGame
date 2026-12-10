namespace JetCombat.Flight
{
    public enum FlapSetting
    {
        Up = 0,
        Combat = 1,
        Takeoff = 2,
        Landing = 3
    }

    /// <summary>
    /// Normalized flight control inputs shared by player input and AI pilots.
    /// </summary>
    public struct FlightControlInput
    {
        public float Pitch;
        public float Roll;
        public float Yaw;
        public float ThrottleDelta;
        public bool HasAbsoluteThrottle;
        public float AbsoluteThrottle;
        public float TrimDelta;
        public bool Afterburner;
        public bool Airbrake;
        public FlapSetting Flaps;
    }
}
