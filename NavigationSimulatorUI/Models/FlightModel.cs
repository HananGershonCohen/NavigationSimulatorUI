using System;
using NavigationSimulatorUI.Helpers;

namespace NavigationSimulatorUI.Models
{
    public class FlightModel
    {
        // נקודת העוגן הרשמית של הפרויקט
        public const double AnchorLat = 45.003910;
        public const double AnchorLon = 8.993817;

        // קבועי המרה מדויקים לפי רדיוס כדור הארץ (WGS84) באזור הטיסה
        public const double MetersToLat = 1.0 / 111139.0;
        public static readonly double MetersToLon = 1.0 / (111139.0 * Math.Cos(AnchorLat * Math.PI / 180.0));

        // אמת מוחלטת (Ground Truth) במעלות ובמטרים גלובליים
        public double CurrentLat { get; private set; } = AnchorLat;
        public double CurrentLon { get; private set; } = AnchorLon;
        public double X => (CurrentLon - AnchorLon) / MetersToLon; // מטרים יחסית לעוגן
        public double Y => (CurrentLat - AnchorLat) / MetersToLat; // מטרים יחסית לעוגן
        public double Z { get; private set; } = 663.5;
        public double Heading { get; private set; } = 0; // רדיאנים
        public double Speed { get; private set; } = 30; // m/s

        // משתני עזר לחישוב נתוני ה-IMU הגולמיים
        public double AccelX { get; private set; } = 0;
        public double AccelY { get; private set; } = 0;
        public double GyroZ { get; private set; } = 0;

        // נתוני ה-INS הפנימי של הסימולטור (לצורך ציור הקו האדום הנסחף)
        public double InsX { get; private set; } = 0;
        public double InsY { get; private set; } = 0;
        private double _insDriftVelX = 0;
        private double _insDriftVelY = 0;

        // קלטי מקלדת
        public bool IsUp, IsDown, IsLeft, IsRight, IsPgUp, IsPgDn;

        // עדכון פיזיקה מרכזי ב-60Hz
        public void UpdateFlightPhysics(double dt)
        {
            double oldSpeed = Speed;
            double oldHeading = Heading;

            if (IsUp) Speed += 15 * dt;
            if (IsDown) Speed -= 15 * dt;
            if (Speed < 0) Speed = 0;
            if (Speed > 150) Speed = 100;

            AccelY = (Speed - oldSpeed) / dt;

            if (IsLeft) Heading -= 1.5 * dt;
            if (IsRight) Heading += 1.5 * dt;

            Heading = (Heading % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI);

            GyroZ = (Heading - oldHeading) / dt;

            if (IsPgUp) Z += 20 * dt;
            if (IsPgDn) Z -= 20 * dt;

            double distanceMetersX = Speed * Math.Cos(Heading) * dt;
            double distanceMetersY = Speed * Math.Sin(Heading) * dt;

            CurrentLat += distanceMetersY * MetersToLat;
            CurrentLon += distanceMetersX * MetersToLon;
        }

        // עדכון ה-INS הנסחף (הקו האדום)
        public void UpdateInsSimulation(double dt)
        {
            _insDriftVelX += NoiseGenerator.NextGaussian(0.08, 0.15) * dt;
            _insDriftVelY += NoiseGenerator.NextGaussian(0.08, 0.15) * dt;

            InsX += (Speed * Math.Cos(Heading) + _insDriftVelX) * dt;
            InsY += (Speed * Math.Sin(Heading) + _insDriftVelY) * dt;
        }

        public void ResetInsTo(double worldX, double worldY)
        {
            InsX = worldX;
            InsY = worldY;
            _insDriftVelX = 0;
            _insDriftVelY = 0;
        }

        public (double lat, double lon) GetTrueLatLon() => (CurrentLat, CurrentLon);

        public (double lat, double lon) GetGpsLatLon()
        {
            double noisyX = X + NoiseGenerator.NextGaussian(0, 8);
            double noisyY = Y + NoiseGenerator.NextGaussian(0, 8);
            return (AnchorLat + (noisyY * MetersToLat), AnchorLon + (noisyX * MetersToLon));
        }

        public (double x, double y) GetXYFromLatLon(double lat, double lon)
        {
            return ((lon - AnchorLon) / MetersToLon, (lat - AnchorLat) / MetersToLat);
        }

        // פונקציית הזרקת הרעש הועברה לכאן בצורה טבעית ותקנית
        public double ValueNoise(double baseVal, double std)
        {
            return baseVal + NoiseGenerator.NextGaussian(0, std);
        }
    }
}