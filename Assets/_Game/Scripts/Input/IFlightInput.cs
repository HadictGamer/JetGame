using JetCombat.Flight;

namespace JetCombat.Input
{
    /// <summary>Provides merged local flight controls to the player input adapter.</summary>
    public interface IFlightInput
    {
        FlightControlInput Combine(in FlightControlInput keyboardAndMouse, float jetThrottleResponseRate);
    }
}
