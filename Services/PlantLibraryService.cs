using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services
{
    public class PlantLibraryService
    {
        private List<PlantData>? _plants;

        /// <summary>
        /// Charge la bibliothèque de plantes depuis le fichier JSON
        /// </summary>
        public async Task<List<PlantData>> LoadPlantsAsync()
        {
            if (_plants != null)
                return _plants;

            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync("Data/plant.json");
                using var reader = new StreamReader(stream);
                var json = await reader.ReadToEndAsync();
                
                _plants = JsonSerializer.Deserialize<List<PlantData>>(json) ?? new List<PlantData>();
                
                System.Diagnostics.Debug.WriteLine($"[PlantLibrary] {_plants.Count} plantes chargées");
                return _plants;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlantLibrary] Erreur: {ex.Message}");
                _plants = new List<PlantData>();
                return _plants;
            }
        }

        /// <summary>
        /// Recherche des plantes par nom (pour l'autocomplétion)
        /// </summary>
        public async Task<List<PlantData>> SearchPlantsAsync(string query)
        {
            var plants = await LoadPlantsAsync();
            
            if (string.IsNullOrWhiteSpace(query))
                return plants.Take(10).ToList();

            return plants
                .Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           p.Latin.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .ToList();
        }

        /// <summary>
        /// Récupère une plante par son nom exact
        /// </summary>
        public async Task<PlantData?> GetPlantByNameAsync(string name)
        {
            var plants = await LoadPlantsAsync();
            return plants.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Calcule le pourcentage de croissance basé sur la date d'ajout et les jours jusqu'à maturité
        /// </summary>
        public static double CalculateGrowthPercentage(DateTime dateAjout, int daysToMaturity)
        {
            if (daysToMaturity <= 0)
                return 0;

            var daysSincePlanting = (DateTime.Now - dateAjout).TotalDays;
            var percentage = (daysSincePlanting / daysToMaturity) * 100.0;
            
            // Limiter entre 0 et 100
            return Math.Max(0, Math.Min(100, percentage));
        }
    }
}
