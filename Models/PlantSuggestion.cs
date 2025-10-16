using System;

namespace zbeubarium_app.Models
{
    public class PlantSuggestion
    {
        public string Name { get; set; } = string.Empty;
        public int DaysToMaturity { get; set; }
        public bool IsInSeason { get; set; }
        public string DisplayText => $"{Name} • {DaysToMaturity}j" + (IsInSeason ? " • En saison" : "");
    }
}
