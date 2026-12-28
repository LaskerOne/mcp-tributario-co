namespace TributarioCo.Dominio;

/// <summary>
/// Dígito de verificación del NIT según el algoritmo de la DIAN (módulo 11 con
/// pesos primos). Es lo que más se equivoca a mano y lo que más rechaza un
/// formulario: un DV mal calculado tumba una factura electrónica.
/// </summary>
public static class Nit
{
    // Pesos oficiales, del dígito de las unidades hacia la izquierda.
    private static readonly int[] Pesos = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71];

    public static int DigitoVerificacion(string nit)
    {
        var digitos = Limpiar(nit);
        if (digitos.Length == 0 || digitos.Length > Pesos.Length)
        {
            throw new ArgumentException(
                $"El NIT debe tener entre 1 y {Pesos.Length} dígitos, sin el dígito de verificación.", nameof(nit));
        }

        var suma = 0;
        for (var i = 0; i < digitos.Length; i++)
        {
            var digito = digitos[digitos.Length - 1 - i] - '0';
            suma += digito * Pesos[i];
        }

        var residuo = suma % 11;
        return residuo is 0 or 1 ? residuo : 11 - residuo;
    }

    /// <summary>
    /// Valida un NIT escrito con su dígito de verificación al final, con o sin
    /// guion ("800197268-4" o "8001972684").
    /// </summary>
    public static bool EsValido(string nitConDigito)
    {
        var digitos = Limpiar(nitConDigito);
        if (digitos.Length < 2)
        {
            return false;
        }

        var cuerpo = digitos[..^1];
        var dv = digitos[^1] - '0';
        return cuerpo.Length <= Pesos.Length && DigitoVerificacion(cuerpo) == dv;
    }

    // Acepta los formatos con que la gente copia un NIT: puntos, espacios, guion.
    private static string Limpiar(string nit)
    {
        ArgumentNullException.ThrowIfNull(nit);
        var limpio = nit.Where(c => c is not ('.' or ' ' or '-' or ',')).ToArray();
        if (limpio.Any(c => !char.IsAsciiDigit(c)))
        {
            throw new ArgumentException("El NIT solo puede tener dígitos, puntos, espacios o un guion.", nameof(nit));
        }

        return new string(limpio);
    }
}
