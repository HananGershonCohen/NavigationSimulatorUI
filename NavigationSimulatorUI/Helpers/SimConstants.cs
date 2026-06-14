namespace NavigationSimulatorUI.Helpers
{
    public static class SimConstants
    {
        // 1. קצב השליחה של ה-IMU/INS (במילישניות)
        // 200ms = 5Hz (איטי, ללא עומס)
        // 100ms = 10Hz
        // 50ms = 20Hz (חלק מאוד)
        // 33ms = 30Hz (מהיר, קצב משחק)
        public const int IMU_SEND_INTERVAL_MS = 100;

        // 2. תת-דגימה עבור ה-GPS (כמה פעימות IMU לחכות בין שליחת GPS)
        // אם ה-IMU מוגדר על 200ms ונרצה GPS פעם ב-5 שניות: נחכה 25 פעימות (25 * 200ms = 5000ms)
        // אם ה-IMU מוגדר על 50ms ונרצה GPS פעם בשנייה: נחכה 20 פעימות (20 * 50ms = 1000ms)
        public const int GPS_SUB_SAMPLE_COUNT = 25;
    }
}