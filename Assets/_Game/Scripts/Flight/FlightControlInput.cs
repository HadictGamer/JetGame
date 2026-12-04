namespace JetCombat.Flight
{
    /// <summary>
    /// Normalized flight control inputs shared by player input and AI pilots.
    /// </summary>
    public struct FlightControlInput
    {
        public float Pitch;
        public float Roll;
        public float Yaw;
        public float ThrottleDelta;
        public bool Afterburner;
        public bool Airbrake;
        public bool Flaps;
    }
}
