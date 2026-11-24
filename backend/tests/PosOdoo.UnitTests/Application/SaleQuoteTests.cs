using Microsoft.Extensions.Options;
using PosOdoo.Application.Discounts;
using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.UseCases.PendingSales;
using PosOdoo.Domain.Discounts;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class SaleQuoteTests
{
    static SaleQuoteService Service() => new(new FakePosErpGateway(),
        new DiscountPolicyCatalog([new NoDiscountPolicy(), new MinimumAmountDiscountPolicy(), new VolumeDiscountPolicy()],
            Options.Create(new DiscountOptions { EnabledCodes = ["TOTAL10", "VOLUMEN5"] })));

    [Fact]
    public async Task Sin_descuento_los_totales_son_los_normales()
    {
        var q = await Service().Quote(new([new(3, 1), new(4, 1)]));
        Assert.Equal(28.75m, q.Total);
        Assert.Equal(0m, q.DiscountAmount);
        Assert.Null(q.UniformPercent);
    }

    [Fact]
    public async Task Total10_aplica_el_diez_por_ciento_desde_cincuenta_dolares()
    {
        var q = await Service().Quote(new([new(3, 5)], "TOTAL10")); // 5 x $10 = $50
        Assert.Equal(5m, q.DiscountAmount);
        Assert.Equal(10m, q.UniformPercent);
        Assert.Equal(45m, q.Subtotal);
        Assert.Equal(51.75m, q.Total);
    }

    [Fact]
    public async Task Si_no_alcanza_el_minimo_explica_por_que_y_no_descuenta()
    {
        var q = await Service().Quote(new([new(3, 1)], "TOTAL10"));
        Assert.Equal(0m, q.DiscountAmount);
        Assert.Contains("compra mínima", q.DiscountMessage);
        Assert.Equal(11.5m, q.Total);
    }

    [Fact]
    public async Task Volumen5_descuenta_solo_las_lineas_con_cinco_o_mas_unidades()
    {
        var q = await Service().Quote(new([new(3, 5), new(4, 1)], "VOLUMEN5"));
        Assert.Equal(2.5m, q.DiscountAmount);
        Assert.Null(q.UniformPercent); // varía por línea
        Assert.Equal("5|0", string.Join("|", q.Lines.Select(l => l.DiscountPercent.ToString("0"))));
    }

    [Fact]
    public async Task Rechaza_cotizaciones_invalidas()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service().Quote(new([])));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Quote(new([new(3, 0)])));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Quote(new([new(3, 1)], "INVENTADO")));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Quote(new([new(999, 1)])));
    }
}
