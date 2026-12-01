using System;
using CircusGame.Networking;

namespace CircusGame.Bootstrap
{
    /// <summary>
    /// Command-line switches for quick testing with two windows on one PC:
    /// <c>-host</c>, <c>-join 192.168.1.20[:7777]</c> and <c>-port 7777</c>. <c>-skipintro</c> starts a new
    /// session without the Stefan Lazar intro (issue #4). <c>-finale</c> starts the host in the finale (issue #9, FN-6).
    /// </summary>
    public readonly struct LaunchOptions
    {
        public readonly bool Host;
        public readonly string JoinAddress;
        public readonly ushort? Port;
        public readonly bool SkipIntro;
        public readonly bool Finale;

        public LaunchOptions(bool host, string joinAddress, ushort? port, bool skipIntro = false, bool finale = false)
        {
            Finale = finale;
            SkipIntro = skipIntro;
            Host = host;
            JoinAddress = joinAddress;
            Port = port;
        }

        public bool Join => !string.IsNullOrEmpty(JoinAddress);

        public static LaunchOptions Parse(string[] args)
        {
            var host = false;
            string join = null;
            ushort? port = null;
            var skipIntro = false;
            var finale = false;

            if (args == null)
            {
                return new LaunchOptions(false, null, null);
            }

            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (string.Equals(arg, "-host", StringComparison.OrdinalIgnoreCase))
                {
                    host = true;
                }
                else if (string.Equals(arg, "-skipintro", StringComparison.OrdinalIgnoreCase))
                {
                    skipIntro = true;
                }
                else if (string.Equals(arg, "-finale", StringComparison.OrdinalIgnoreCase))
                {
                    finale = true;
                }
                else if (string.Equals(arg, "-join", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    join = args[++i];
                }
                else if (string.Equals(arg, "-port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    if (DirectIpEndpoint.TryParsePort(args[++i], out var parsed))
                    {
                        port = parsed;
                    }
                }
            }

            return new LaunchOptions(host, join, port, skipIntro, finale);
        }
    }
}
