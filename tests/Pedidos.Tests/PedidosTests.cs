using System.Net;
using System.Net.Http.Json;
using Pedidos.Api;

namespace Pedidos.Tests;

public sealed class PedidosTests : IAsyncLifetime
{
    private static readonly CrearPedido Plan = new("Ana Torres", "Internet 200 Mbps", 1, 89.90m);

    private readonly ApiDePrueba _api = new();
    private HttpClient _cliente = null!;

    public ValueTask InitializeAsync()
    {
        _cliente = _api.CrearCliente();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, object pedido, string? clave)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/pedidos") { Content = JsonContent.Create(pedido) };
        if (clave is not null) peticion.Headers.Add("Idempotency-Key", clave);
        return cliente.SendAsync(peticion, TestContext.Current.CancellationToken);
    }

    private static async Task<PedidoRespuesta> LeerAsync(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<PedidoRespuesta>(TestContext.Current.CancellationToken))!;

    [Fact]
    public async Task Crea_el_pedido_y_calcula_el_total_en_el_servidor()
    {
        var respuesta = await EnviarAsync(_cliente, Plan with { Cantidad = 3 }, "a1");

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(269.70m, (await LeerAsync(respuesta)).Total);
        var consulta = await _cliente.GetAsync(respuesta.Headers.Location, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
    }

    [Fact]
    public async Task Si_se_reintenta_devuelve_el_mismo_pedido_sin_crear_otro()
    {
        var primero = await EnviarAsync(_cliente, Plan, "a1");
        var reintento = await EnviarAsync(_cliente, Plan, "a1");

        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reintento.StatusCode);
        var (original, repetido) = (await LeerAsync(primero), await LeerAsync(reintento));
        Assert.Equal(original, repetido);
        Assert.Equal(DateTimeKind.Utc, repetido.CreadoUtc.Kind);
        Assert.Equal(1, await _api.ContarPedidosAsync());
    }

    [Fact]
    public async Task Veinte_clics_a_la_vez_crean_un_solo_pedido()
    {
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => EnviarAsync(_cliente, Plan, "doble-clic")));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));
        var ids = await Task.WhenAll(respuestas.Select(LeerAsync));
        Assert.Single(ids.Select(p => p.Id).Distinct());
        Assert.Equal(1, await _api.ContarPedidosAsync());
    }

    [Fact]
    public async Task Dos_compras_reales_iguales_si_crean_dos_pedidos()
    {
        await EnviarAsync(_cliente, Plan, "lunes");
        await EnviarAsync(_cliente, Plan, "martes");

        Assert.Equal(2, await _api.ContarPedidosAsync());
    }

    [Fact]
    public async Task Rechaza_una_clave_ya_usada_con_otro_pedido()
    {
        await EnviarAsync(_cliente, Plan, "a1");
        var otro = await EnviarAsync(_cliente, Plan with { Cantidad = 5 }, "a1");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, otro.StatusCode);
        Assert.Equal(1, await _api.ContarPedidosAsync());
    }

    [Fact]
    public async Task Exige_la_clave_de_idempotencia()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(_cliente, Plan, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(_cliente, Plan, new string('x', 65))).StatusCode);
    }

    [Theory]
    [InlineData("", 1, 10)]
    [InlineData("Ana", 0, 10)]
    [InlineData("Ana", 1, -5)]
    [InlineData("Ana", 1, 10.005)]
    public async Task Rechaza_datos_invalidos(string cliente, int cantidad, double precio)
    {
        var datos = new { cliente, producto = "Internet", cantidad, precioUnitario = precio };

        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(_cliente, datos, "a1")).StatusCode);
        Assert.Equal(0, await _api.ContarPedidosAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("otra-clave")]
    public async Task Sin_la_api_key_correcta_no_se_crea_ni_se_lee_nada(string? apiKey)
    {
        var intruso = _api.CrearCliente(apiKey);

        // También con datos inválidos: primero se revisa quién eres y después qué mandas.
        Assert.Equal(HttpStatusCode.Unauthorized, (await EnviarAsync(intruso, Plan, "a1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await EnviarAsync(intruso, Plan with { Cantidad = 0 }, "a1")).StatusCode);
        var lectura = await intruso.GetAsync($"/api/pedidos/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, lectura.StatusCode);
        Assert.Equal(0, await _api.ContarPedidosAsync());
    }
}
