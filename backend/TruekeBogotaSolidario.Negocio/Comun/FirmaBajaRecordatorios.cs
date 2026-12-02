using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace TruekeBogotaSolidario.Negocio.Comun;

/// <summary>
/// Firma del enlace de baja de los recordatorios: HMAC-SHA256 del identificador de la cuenta con una llave derivada de Jwt:Key
/// (propia de este uso: no sirve para nada más). No guarda nada en la base de datos y no caduca, porque un enlace de baja nunca
/// debe dejar de funcionar. Darse de baja es idempotente y solo apaga un aviso; no da acceso a la cuenta.
/// </summary>
public sealed class FirmaBajaRecordatorios
{
    private readonly byte[] _llave;

    public FirmaBajaRecordatorios(IOptions<JwtOpciones> jwt)
        => _llave = SHA256.HashData(Encoding.UTF8.GetBytes(jwt.Value.Key + "|baja-recordatorios|v1"));

    public string Firmar(Guid usuarioId)
        => Base64Url(HMACSHA256.HashData(_llave, Encoding.UTF8.GetBytes(usuarioId.ToString("N"))));

    public bool Verificar(Guid usuarioId, string? firma)
    {
        if (string.IsNullOrEmpty(firma) || firma.Length > 64) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Firmar(usuarioId)), Encoding.UTF8.GetBytes(firma));
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
