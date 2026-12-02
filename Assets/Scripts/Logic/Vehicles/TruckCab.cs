using System;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// What the passenger plays with on the drive (AR-4): the cab radio (off or one of <see cref="RadioChannels"/>
    /// stations) and the side windows. Only the cab's passenger seat may change them; the host decides and sends the
    /// state as one byte (<see cref="Packed"/>). Engine-free.
    /// </summary>
    public sealed class TruckCab
    {
        /// <summary>The cab's passenger seat (CH-3: driver in seat 0, the passenger next to them).</summary>
        public const int PassengerSeat = 1;

        /// <summary>Radio stations besides "off" (channel 0).</summary>
        public const byte RadioChannels = 3;

        const byte k_WindowsBit = 0x80;

        /// <summary>0 is off; 1 to <see cref="RadioChannels"/> are stations.</summary>
        public byte Channel { get; private set; }

        /// <summary>False when the side windows are rolled down (how the truck starts).</summary>
        public bool WindowsUp { get; private set; }

        public byte Packed => (byte)(Channel | (WindowsUp ? k_WindowsBit : 0));

        /// <summary>True when whoever sits in <paramref name="seat"/> may work the radio and windows.</summary>
        public static bool CanControl(int seat) => seat == PassengerSeat;

        /// <summary>Turns the dial: off, each station in turn, then off again.</summary>
        public void NextChannel() => Channel = (byte)((Channel + 1) % (RadioChannels + 1));

        public void ToggleWindows() => WindowsUp = !WindowsUp;

        /// <summary>Copies the host's state; unknown channels read as the last station.</summary>
        public void Unpack(byte packed)
        {
            Channel = (byte)Math.Min(packed & ~k_WindowsBit & 0xFF, RadioChannels);
            WindowsUp = (packed & k_WindowsBit) != 0;
        }

        public void Reset()
        {
            Channel = 0;
            WindowsUp = false;
        }
    }
}
