using System;
using UnityEngine;

namespace Restory
{
    public class GameClock
    {
        public const int OpenMinute = 600;    // 10:00
        public const int NightMinute = 1080;  // 18:00
        public const int CloseMinute = 1200;  // 20:00

        public int Minute = OpenMinute;
        public bool Running;

        private float acc;
        private bool nightFired;
        private bool dayEndFired;

        public event Action<int> MinuteChanged;
        public event Action NightReached;
        public event Action DayEnded;

        public void Reset()
        {
            Minute = OpenMinute;
            acc = 0f;
            nightFired = false;
            dayEndFired = false;
            Running = false;
        }

        public void SetMinute(int minute)
        {
            Minute = Mathf.Clamp(minute, 0, CloseMinute);
            nightFired = Minute >= NightMinute;
            dayEndFired = Minute >= CloseMinute;
        }

        public void Tick(float realSeconds)
        {
            if (!Running) return;
            if (realSeconds <= 0f) return;

            acc += realSeconds * 1.25f;
            if (acc >= 1f)
            {
                int whole = (int)acc;
                acc -= whole;
                int before = Minute;
                Minute = Mathf.Min(CloseMinute, Minute + whole);
                if (Minute != before)
                    MinuteChanged?.Invoke(Minute);
            }

            if (!nightFired && Minute >= NightMinute)
            {
                nightFired = true;
                NightReached?.Invoke();
            }

            if (!dayEndFired && Minute >= CloseMinute)
            {
                dayEndFired = true;
                DayEnded?.Invoke();
            }
        }

        public string TimeText()
        {
            return string.Format("{0:00}:{1:00}", Minute / 60, Minute % 60);
        }

        public static string Weekday(int day)
        {
            string[] names = { "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu", "Minggu" };
            int idx = ((day - 1) + 3) % 7;
            if (idx < 0) idx += 7;
            return names[idx];
        }
    }
}
