using System;

namespace zbeubarium_app.Models
{
    public class PlantItem
    {
        public string Name { get; set; } = string.Empty;
        public int DaysToMaturity { get; set; }
        public DateTime DateAdded { get; set; }
        public int DaysElapsed => (int)(DateTime.Now - DateAdded).TotalDays;
        public int DaysRemaining => Math.Max(0, DaysToMaturity - DaysElapsed);
        public double ProgressPercentage => DaysToMaturity > 0 ? Math.Min(100, (DaysElapsed / (double)DaysToMaturity) * 100) : 0;
        public bool IsReady => DaysElapsed >= DaysToMaturity;
    }
}
