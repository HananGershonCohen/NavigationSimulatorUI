using System;
using System.Globalization;

namespace NavigationSimulatorUI.Helpers
{
    public static class NmeaHelpers
    {
        public static string CreateGga(DateTime time, double lat, double lon, double alt)
        {
            string timeStr = time.ToString("HHmmss.fff", CultureInfo.InvariantCulture);

            double latAbs = Math.Abs(lat);
            int latDeg = (int)latAbs;
            double latMin = (latAbs - latDeg) * 60.0;
            string latDir = lat >= 0 ? "N" : "S";
            string latStr = $"{latDeg:D2}{latMin:00.0000}";

            double lonAbs = Math.Abs(lon);
            int lonDeg = (int)lonAbs;
            double lonMin = (lonAbs - lonDeg) * 60.0;
            string lonDir = lon >= 0 ? "E" : "W";
            string lonStr = $"{lonDeg:D3}{lonMin:00.0000}";

            string sentence = $"GPGGA,{timeStr},{latStr},{latDir},{lonStr},{lonDir},1,08,1.0,{alt:F1},M,0.0,M,,";
            return AppendChecksum(sentence);
        }

        public static string CreateVtg(double courseTrueRad, double speedMs)
        {
            double courseDeg = courseTrueRad * 180.0 / Math.PI;
            courseDeg = (courseDeg % 360 + 360) % 360; // נרמול ל-0-360

            double speedKph = speedMs * 3.6;
            string sentence = $"GPVTG,{courseDeg:F2},T,,M,,N,{speedKph:F2},K,A";
            return AppendChecksum(sentence);
        }

        private static string AppendChecksum(string sentence)
        {
            int checksum = 0;
            foreach (char c in sentence) checksum ^= Convert.ToByte(c);
            return $"${sentence}*{checksum:X2}";
        }
    }
}