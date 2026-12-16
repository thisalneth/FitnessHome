using System;

namespace fitness_home.Helpers
{
    internal sealed class DaysOfWeek
    {
        public DateOnly Monday { get; }
        public DateOnly Tuesday { get; }
        public DateOnly Wednesday { get; }
        public DateOnly Thursday { get; }
        public DateOnly Friday { get; }
        public DateOnly Saturday { get; }
        public DateOnly Sunday { get; }

        public DaysOfWeek()
        {
            DateTime today = DateTime.Today;
            int daysSinceMonday = (int)today.DayOfWeek - 1;
            if (daysSinceMonday < 0)
            {
                daysSinceMonday = 6;
            }

            DateOnly monday = DateOnly.FromDateTime(today.AddDays(-daysSinceMonday));
            Monday = monday;
            Tuesday = monday.AddDays(1);
            Wednesday = monday.AddDays(2);
            Thursday = monday.AddDays(3);
            Friday = monday.AddDays(4);
            Saturday = monday.AddDays(5);
            Sunday = monday.AddDays(6);
        }
    }
}
