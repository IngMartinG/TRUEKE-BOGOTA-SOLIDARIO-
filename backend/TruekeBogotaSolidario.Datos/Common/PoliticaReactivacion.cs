namespace TruekeBogotaSolidario.Datos.Common;

/// <summary>
/// Correos para quien dejó de entrar: una secuencia corta y con tope, nunca un aviso semanal eterno. Cuando la persona vuelve
/// a ingresar, la cuenta de correos se reinicia. Después del último no se escribe más hasta que regrese.
/// </summary>
public static class PoliticaReactivacion
{
    /// <summary>Días sin entrar que debe cumplir la persona para recibir cada correo (el índice es cuántos ya recibió).</summary>
    public static readonly IReadOnlyList<int> DiasPorCorreo = [7, 30, 60, 90];

    /// <summary>Cuántos correos recibió ya quien recibió el que ofrece el bono de regreso (el tercero, a los 60 días).</summary>
    public const int CorreosConBono = 3;

    /// <summary>Entre un correo y el siguiente pasan al menos estos días (evita dos seguidos si la cuenta lleva mucho inactiva).</summary>
    public const int DiasMinimosEntreCorreos = 6;

    /// <summary>Como máximo cada tantas horas se actualiza el último ingreso (evita escribir la cuenta en cada refresco).</summary>
    public const int HorasEntreActualizacionesDeActividad = 6;
}
