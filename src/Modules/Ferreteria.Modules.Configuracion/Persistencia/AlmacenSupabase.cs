using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;

namespace Ferreteria.Modules.Configuracion.Persistencia;

internal sealed record ArchivoMarca(byte[] Contenido, string TipoContenido);

internal sealed class AlmacenSupabase(HttpClient cliente, IConfiguration configuracion)
{
    private const int MaximoBytesLogo = 1_048_576;

    public bool EstaConfigurado =>
        !string.IsNullOrWhiteSpace(configuracion["Storage:Url"]) &&
        !string.IsNullOrWhiteSpace(configuracion["Storage:Clave"]) &&
        !string.IsNullOrWhiteSpace(configuracion["Storage:Bucket"]);

    public async Task GuardarLogoAsync(string ruta, byte[] contenido, string tipoContenido, CancellationToken ct)
    {
        var (url, bucket, clave) = ObtenerConfiguracion();
        using var request = new HttpRequestMessage(HttpMethod.Post, CrearUrl(url, bucket, ruta));
        AgregarCredenciales(request, clave);
        request.Headers.Add("x-upsert", "true");
        request.Content = new ByteArrayContent(contenido);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(tipoContenido);

        using var response = await cliente.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<ArchivoMarca?> DescargarLogoAsync(string ruta, CancellationToken ct)
    {
        var (url, bucket, clave) = ObtenerConfiguracion();
        using var request = new HttpRequestMessage(HttpMethod.Get, CrearUrl(url, bucket, ruta, autenticado: true));
        AgregarCredenciales(request, clave);

        using var response = await cliente.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is > MaximoBytesLogo)
        {
            throw new InvalidDataException("El logotipo almacenado supera el tamaño permitido.");
        }

        var contenido = await response.Content.ReadAsByteArrayAsync(ct);
        if (contenido.Length > MaximoBytesLogo)
        {
            throw new InvalidDataException("El logotipo almacenado supera el tamaño permitido.");
        }

        var tipoContenido = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return new ArchivoMarca(contenido, tipoContenido);
    }

    private (string Url, string Bucket, string Clave) ObtenerConfiguracion()
    {
        var url = configuracion["Storage:Url"]?.TrimEnd('/');
        var bucket = configuracion["Storage:Bucket"];
        var clave = configuracion["Storage:Clave"];
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(clave))
        {
            throw new InvalidOperationException("Supabase Storage no está configurado.");
        }

        return (url, bucket, clave);
    }

    private static string CrearUrl(string url, string bucket, string ruta, bool autenticado = false)
    {
        var prefijo = autenticado ? "authenticated/" : string.Empty;
        var rutaCodificada = string.Join('/', ruta.Split('/').Select(Uri.EscapeDataString));
        return $"{url}/storage/v1/object/{prefijo}{Uri.EscapeDataString(bucket)}/{rutaCodificada}";
    }

    private static void AgregarCredenciales(HttpRequestMessage request, string clave)
    {
        request.Headers.Add("apikey", clave);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
    }
}