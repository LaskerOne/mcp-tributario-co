using TributarioCo.Dominio;

namespace TributarioCo.Pruebas;

public class FestivosPruebas
{
    // Calendario oficial 2026, verificado contra el publicado por el Gobierno.
    [Fact]
    public void Los_festivos_de_2026_coinciden_con_el_calendario_oficial()
    {
        string[] esperados =
        [
            "2026-01-01", "2026-01-12", "2026-03-23", "2026-04-02", "2026-04-03", "2026-05-01",
            "2026-05-18", "2026-06-08", "2026-06-15", "2026-06-29", "2026-07-20", "2026-08-07",
            "2026-08-17", "2026-10-12", "2026-11-02", "2026-11-16", "2026-12-08", "2026-12-25",
        ];

        Assert.Equal(esperados.Select(DateOnly.Parse), Festivos.DelAnio(2026).Select(f => f.Fecha));
    }

    [Theory]
    [InlineData(2024, "2024-03-31")]
    [InlineData(2025, "2025-04-20")]
    [InlineData(2026, "2026-04-05")]
    [InlineData(2027, "2027-03-28")]
    [InlineData(2038, "2038-04-25")] // la Pascua más tardía posible
    public void Calcula_el_domingo_de_pascua(int anio, string esperado) =>
        Assert.Equal(DateOnly.Parse(esperado), Festivos.DomingoDePascua(anio));

    [Fact]
    public void Todo_anio_trae_los_dieciocho_festivos_sin_fechas_repetidas_y_los_trasladables_en_lunes()
    {
        string[] trasladables =
        [
            "Día de los Reyes Magos", "Día de San José", "Ascensión del Señor", "Corpus Christi",
            "Sagrado Corazón de Jesús", "San Pedro y San Pablo", "Asunción de la Virgen", "Día de la Raza",
            "Día de Todos los Santos", "Independencia de Cartagena",
        ];

        for (var anio = 1984; anio <= 2100; anio++)
        {
            var festivos = Festivos.DelAnio(anio);
            var porNombre = festivos
                .SelectMany(f => f.Nombre.Split(Festivos.SeparadorNombres).Select(n => (Nombre: n, f.Fecha)))
                .ToList();

            Assert.Equal(18, porNombre.Count);
            Assert.Equal(festivos.Count, festivos.Select(f => f.Fecha).Distinct().Count());
            Assert.All(porNombre.Where(f => trasladables.Contains(f.Nombre)),
                f => Assert.Equal(DayOfWeek.Monday, f.Fecha.DayOfWeek));
        }
    }

    // En 2025 el Sagrado Corazón y San Pedro y San Pablo cayeron el mismo lunes
    // 30 de junio: ese año hubo 17 días festivos, no 18.
    [Fact]
    public void Cuando_dos_festivos_caen_el_mismo_lunes_queda_uno_con_ambos_nombres()
    {
        var festivos = Festivos.DelAnio(2025);

        Assert.Equal(17, festivos.Count);
        var compartido = Assert.Single(festivos, f => f.Fecha == new DateOnly(2025, 6, 30));
        Assert.Equal("Sagrado Corazón de Jesús / San Pedro y San Pablo", compartido.Nombre);
    }

    [Theory]
    [InlineData("2026-12-24", true)]  // jueves
    [InlineData("2026-12-25", false)] // Navidad
    [InlineData("2026-12-26", false)] // sábado
    [InlineData("2026-11-16", false)] // lunes festivo
    public void Distingue_dias_habiles(string fecha, bool esperado) =>
        Assert.Equal(esperado, Festivos.EsDiaHabil(DateOnly.Parse(fecha)));

    [Theory]
    [InlineData("2026-12-24", 1, "2026-12-28")]   // salta Navidad y el fin de semana
    [InlineData("2026-12-24", 3, "2026-12-30")]
    [InlineData("2026-12-31", 1, "2027-01-04")]   // cambia de año y salta el 1 de enero
    [InlineData("2026-12-28", -1, "2026-12-24")]
    [InlineData("2026-12-26", 0, "2026-12-26")]
    public void Suma_dias_habiles_sin_contar_el_de_partida(string desde, int dias, string esperado) =>
        Assert.Equal(DateOnly.Parse(esperado), Festivos.SumarDiasHabiles(DateOnly.Parse(desde), dias));

    [Fact]
    public void Ir_y_volver_desde_un_dia_habil_regresa_al_mismo_dia()
    {
        var inicio = new DateOnly(2026, 1, 2);
        for (var dia = inicio; dia.Year == 2026; dia = dia.AddDays(1))
        {
            if (!Festivos.EsDiaHabil(dia))
            {
                continue;
            }

            foreach (var n in new[] { 1, 5, 15, 30 })
            {
                Assert.Equal(dia, Festivos.SumarDiasHabiles(Festivos.SumarDiasHabiles(dia, n), -n));
            }
        }
    }
}
