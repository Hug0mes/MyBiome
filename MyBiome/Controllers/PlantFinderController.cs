using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;

namespace MyBiome.Controllers
{
    /// <summary>
    /// Guia de escolha: faz quatro perguntas sobre a casa do cliente e sugere
    /// as plantas que melhor encaixam, com a razao de cada sugestao.
    /// </summary>
    [AllowAnonymous]
    public class PlantFinderController : Controller
    {
        private readonly DataContext _context;

        // Pontos por criterio: 3 quando encaixa, 1 quando fica perto.
        private const int ExactMatch = 3;
        private const int CloseMatch = 1;

        public PlantFinderController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View(new PlantFinderViewModel());
        }

        public async Task<IActionResult> Results(LightNeed? light, int? watering, bool? pets, CareLevel? experience)
        {
            var model = new PlantFinderViewModel
            {
                Light = light,
                Watering = watering,
                Pets = pets,
                Experience = experience
            };

            var disponiveis = await _context.Products
                .Include(p => p.SubCategory)
                .Where(p => p.Status == "Active" && p.Stock > 0)
                .ToListAsync();

            // Ter animais nao e uma preferencia: uma planta toxica para gatos
            // fica de fora, nao aparece com pontuacao mais baixa.
            if (pets == true)
            {
                var seguras = disponiveis.Where(p => p.PetSafe).ToList();
                model.PetFilterEmptiedResults = disponiveis.Any() && !seguras.Any();
                disponiveis = seguras;
            }

            model.Matches = disponiveis
                .Select(p => Avaliar(p, light, watering, experience))
                .OrderByDescending(m => m.Percent)
                .ThenBy(m => m.Product.Price)
                .Take(6)
                .ToList();

            return View(model);
        }

        private static PlantMatch Avaliar(Products planta, LightNeed? light, int? watering, CareLevel? experience)
        {
            var match = new PlantMatch { Product = planta };

            if (light.HasValue)
            {
                match.MaxScore += ExactMatch;
                int distancia = Math.Abs((int)planta.Light - (int)light.Value);

                if (distancia == 0)
                {
                    match.Score += ExactMatch;
                    match.Reasons.Add($"The light you have is exactly what this plant wants: {PlantCareText.Describe(planta.Light).ToLowerInvariant()}");
                }
                else if (distancia == 1)
                {
                    match.Score += CloseMatch;
                    match.Reasons.Add($"Prefers {PlantCareText.Describe(planta.Light).ToLowerInvariant()}, but will adapt");
                }
                else
                {
                    match.Reasons.Add($"Needs {PlantCareText.Describe(planta.Light).ToLowerInvariant()}, quite different from what you said");
                }
            }

            if (watering.HasValue)
            {
                match.MaxScore += ExactMatch;

                // Ha risco nos dois sentidos: regar a menos seca a planta, mas
                // regar a mais apodrece as raizes de um cato ou de uma suculenta.
                int folga = planta.WateringIntervalDays - watering.Value;

                if (folga >= 0 && folga <= 14)
                {
                    match.Score += ExactMatch;
                    match.Reasons.Add($"Goes {planta.WateringIntervalDays} days without water, which fits your rhythm");
                }
                else if (folga < 0 && folga >= -3)
                {
                    match.Score += CloseMatch;
                    match.Reasons.Add($"Wants water every {planta.WateringIntervalDays} days, a little more often than you said");
                }
                else if (folga > 14)
                {
                    match.Score += CloseMatch;
                    match.Reasons.Add($"Only needs water every {planta.WateringIntervalDays} days: careful not to overwater");
                }
                else
                {
                    match.Reasons.Add($"Wants water every {planta.WateringIntervalDays} days, probably more often than suits you");
                }
            }

            if (experience.HasValue)
            {
                match.MaxScore += ExactMatch;

                if ((int)planta.Care <= (int)experience.Value)
                {
                    match.Score += ExactMatch;
                    match.Reasons.Add(PlantCareText.Describe(planta.Care));
                }
                else if ((int)planta.Care - (int)experience.Value == 1)
                {
                    match.Score += CloseMatch;
                    match.Reasons.Add($"{PlantCareText.Describe(planta.Care)}: a step above what you asked for");
                }
                else
                {
                    match.Reasons.Add($"{PlantCareText.Describe(planta.Care)}: this may be too soon");
                }
            }

            if (planta.PetSafe)
            {
                match.Reasons.Add("Safe for cats and dogs");
            }

            return match;
        }
    }
}
