using CoffeConnect.Data;
using CoffeConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Services
{
    // Una solución = un cromosoma
    public class SolucionSiembra
    {
        public Dictionary<string, double> Distribucion { get; set; } = new(); // Variedad -> Manzanas
        public double Fitness { get; set; }
        public double GananciaEstimada { get; set; }
        public double CostoPlagas { get; set; }
        public string Explicacion { get; set; } = "";
    }

    public class OptimizadorGeneticoService
    {
        private readonly AppDbContext _context;
        private readonly Random _random = new();

        public OptimizadorGeneticoService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SolucionSiembra> Optimizar(string userId, int generaciones = 50, int poblacionSize = 40)
        {
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            if (finca == null) throw new Exception("No tienes finca registrada");

            double totalManzanas = (double)finca.TerrenoSembradoCafe;
            if (totalManzanas <= 0) totalManzanas = (double)finca.CantidadTerreno;
            if (totalManzanas <= 0) totalManzanas = 5; // fallback para probar

            // 1. DATOS REALES DE TU APP
            // Precios reales del mercado
            var productos = await _context.Productos.ToListAsync();
            var variedades = new List<string> { "Caturra", "Catuaí", "Geisha", "Bourbon" };

            // Producción base por manzana (fanegas) - se ajusta con tu Finca.ProduccionPorManzana
            var produccionBase = new Dictionary<string, double>
            {
                { "Caturra", (double)finca.ProduccionPorManzana > 0 ? (double)finca.ProduccionPorManzana : 25 },
                { "Catuaí", 22 },
                { "Geisha", 12 }, // Produce menos pero vale más
                { "Bourbon", 18 }
            };

            // Precio por variedad sacado de tus Productos reales, si no hay, precio default
            var precioPorVariedad = new Dictionary<string, double>();
            foreach (var v in variedades)
            {
                var prod = productos.FirstOrDefault(p => p.Nombre.ToLower().Contains(v.ToLower()));
                precioPorVariedad[v] = prod != null ? (double)prod.Precio : GetPrecioDefault(v);
            }

            // Riesgo por plaga de TU finca: si tu finca tiene Roya, Caturra sufre más
            var plagas = (finca.PlagasComunes ?? "").ToLower();

            // 2. CREAR POBLACIÓN INICIAL - 40 soluciones al azar
            var poblacion = new List<SolucionSiembra>();
            for (int i = 0; i < poblacionSize; i++)
            {
                poblacion.Add(CrearAleatoria(variedades, totalManzanas));
            }

            // 3. EVOLUCIONAR
            SolucionSiembra mejor = null!;
            for (int gen = 0; gen < generaciones; gen++)
            {
                // Evaluar fitness de todos
                foreach (var sol in poblacion)
                {
                    sol.Fitness = CalcularFitness(sol, produccionBase, precioPorVariedad, plagas, finca, out var ganancia, out var costo);
                    sol.GananciaEstimada = ganancia;
                    sol.CostoPlagas = costo;
                }

                // Guardar el mejor
                var mejorGen = poblacion.OrderByDescending(s => s.Fitness).First();
                if (mejor == null || mejorGen.Fitness > mejor.Fitness)
                    mejor = Clone(mejorGen);

                // Selección: nos quedamos con los mejores 50%
                var padres = poblacion.OrderByDescending(s => s.Fitness).Take(poblacionSize / 2).ToList();

                // Nueva generación: cruce + mutación
                var nueva = new List<SolucionSiembra>(padres);
                while (nueva.Count < poblacionSize)
                {
                    var padre1 = padres[_random.Next(padres.Count)];
                    var padre2 = padres[_random.Next(padres.Count)];
                    var hijo = Cruzar(padre1, padre2, totalManzanas);
                    Mutar(hijo, totalManzanas);
                    nueva.Add(hijo);
                }
                poblacion = nueva;
            }

            mejor.Explicacion = GenerarExplicacion(mejor, precioPorVariedad, plagas);
            return mejor;
        }

        private SolucionSiembra CrearAleatoria(List<string> variedades, double total)
        {
            var sol = new SolucionSiembra();
            double restante = total;
            for (int i = 0; i < variedades.Count - 1; i++)
            {
                double valor = Math.Round(_random.NextDouble() * restante, 1);
                sol.Distribucion[variedades[i]] = valor;
                restante -= valor;
            }
            sol.Distribucion[variedades.Last()] = Math.Round(restante, 1);
            return sol;
        }

        private SolucionSiembra Cruzar(SolucionSiembra p1, SolucionSiembra p2, double total)
        {
            var hijo = new SolucionSiembra();
            foreach (var key in p1.Distribucion.Keys)
            {
                // 50% del padre 1, 50% del padre 2
                hijo.Distribucion[key] = _random.Next(2) == 0 ? p1.Distribucion[key] : p2.Distribucion[key];
            }
            // Normalizar para que sume = total manzanas
            Normalizar(hijo, total);
            return hijo;
        }

        private void Mutar(SolucionSiembra sol, double total)
        {
            // 20% de probabilidad de mutar
            if (_random.NextDouble() < 0.2)
            {
                var keys = sol.Distribucion.Keys.ToList();
                var k1 = keys[_random.Next(keys.Count)];
                var k2 = keys[_random.Next(keys.Count)];
                if (k1 != k2 && sol.Distribucion[k1] >= 0.5)
                {
                    sol.Distribucion[k1] -= 0.5;
                    sol.Distribucion[k2] += 0.5;
                }
            }
            Normalizar(sol, total);
        }

        private void Normalizar(SolucionSiembra sol, double total)
        {
            // Quita los negativos primero
            foreach (var k in sol.Distribucion.Keys.ToList())
            {
                if (sol.Distribucion[k] < 0.05) sol.Distribucion[k] = 0;
            }

            double suma = sol.Distribucion.Values.Sum();
            if (suma == 0)
            {
                // Si todo quedó en 0, reparte parejo
                foreach (var k in sol.Distribucion.Keys.ToList())
                    sol.Distribucion[k] = Math.Round(total / sol.Distribucion.Count, 1);
                return;
            }
            foreach (var k in sol.Distribucion.Keys.ToList())
                sol.Distribucion[k] = Math.Round(sol.Distribucion[k] / suma * total, 1);
        }
        private double CalcularFitness(SolucionSiembra sol, Dictionary<string, double> produccion, Dictionary<string, double> precio, string plagas, Finca finca, out double ganancia, out double costoPlagas)
        {
            ganancia = 0;
            costoPlagas = 0;

            foreach (var kv in sol.Distribucion)
            {
                var variedad = kv.Key;
                var manzanas = kv.Value;

                double prod = produccion[variedad];
                double precioUnit = precio[variedad];

                // Ingreso
                double ingreso = manzanas * prod * precioUnit;
                ganancia += ingreso;

                // Penalización por plaga: si tu finca tiene Roya y la variedad es susceptible
                double riesgo = 0;
                if (plagas.Contains("roya") && (variedad == "Caturra" || variedad == "Catuaí")) riesgo = 0.25; // 25% pérdida
                if (plagas.Contains("broca") && variedad == "Bourbon") riesgo = 0.20;
                if (plagas.Contains("ojo de gallo") && variedad == "Caturra") riesgo = 0.15;

                // Geisha es más resistente pero más cara de mantener
                double costoMantenimiento = variedad == "Geisha" ? 0.15 : 0.08;

                costoPlagas += ingreso * riesgo + ingreso * costoMantenimiento;
            }

            // Penalizar si pone todo en una sola variedad (falta de diversidad = riesgo)
            double maxPorcentaje = sol.Distribucion.Values.Max() / sol.Distribucion.Values.Sum();
            // Si pone más del 70% en una sola variedad, le quitamos el 30% de la ganancia
            // Así lo obligamos a diversificar, como un productor real
            double penalizacionDiversidad = 0;
            if (maxPorcentaje > 0.7)
            {
                penalizacionDiversidad = ganancia * 0.30;
            }
            return ganancia - costoPlagas - penalizacionDiversidad;
        }

        private double GetPrecioDefault(string variedad) => variedad switch
        {
            "Geisha" => 80000,
            "Bourbon" => 50000,
            "Caturra" => 45000,
            "Catuaí" => 38000,
            _ => 40000
        };

        private SolucionSiembra Clone(SolucionSiembra s) => new()
        {
            Distribucion = new Dictionary<string, double>(s.Distribucion),
            Fitness = s.Fitness,
            GananciaEstimada = s.GananciaEstimada,
            CostoPlagas = s.CostoPlagas
        };

        private string GenerarExplicacion(SolucionSiembra mejor, Dictionary<string, double> precios, string plagas)
        {
            var top = mejor.Distribucion.OrderByDescending(x => x.Value).First();
            if (plagas.Contains("roya"))
                return $"Te conviene más {top.Key} porque tu finca tiene Roya y Caturra/Catuaí pierden hasta 25% de producción.";
            if (plagas.Contains("ojo"))
                return $"Te conviene más {top.Key} aunque Caturra es sensible al Ojo de Gallo, el algoritmo encontró que aun así es la que más te deja por producción.";
            return $"Te conviene más {top.Key} porque tiene el mejor balance entre precio (₡{precios[top.Key]:N0}) y producción por manzana.";
        }
    }
}