using PosOdoo.Domain.Discounts;
using PosOdoo.Domain.Sales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>
/// P10: cambio controlado. Se agrega una política de descuento nueva SIN modificar
/// el caso de uso, el gateway, el validador ni las otras políticas.
/// </summary>
public class ExtensibilityTests
{
    /// <summary>Política nueva, creada solo para esta prueba: 20 % en cuadernos.</summary>
    class BackToSchoolPolicy : IDiscountPolicy
    {
        public string Code => "ESCOLAR20";
        public string Description => "20 % en cuadernos";
        public DiscountEvaluation Evaluate(SaleAggregate sale)
        {
            var lines = sale.Lines.Where(l => l.ProductName.Contains("Cuaderno"))
                .ToDictionary(l => l.ProductId, _ => 20m);
            return lines.Count == 0 ? DiscountEvaluation.Rejected("La venta no tiene cuadernos.") : DiscountEvaluation.Allowed(lines);
        }
    }

    [Fact]
    public async Task P10_Una_politica_nueva_se_incorpora_sin_tocar_el_caso_de_uso()
    {
        var fx = new RegisterSaleFixture();
        fx.Policies.Add(new BackToSchoolPolicy());
        fx.EnabledCodes.Add("ESCOLAR20");

        await fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash("ESCOLAR20"), TestData.NewKey());

        // Cuaderno 10 - 20 % = 8 ; Bolígrafo 15 ; subtotal 23 ; IVA 3.45 ; total 26.45
        Assert.Equal(26.45m, fx.Output.Result!.Total);
        Assert.Equal("ESCOLAR20", fx.Output.Result.DiscountCode);
    }

    [Fact]
    public async Task P10_Una_politica_deshabilitada_por_configuracion_no_se_puede_usar()
    {
        var fx = new RegisterSaleFixture();
        fx.Policies.Add(new BackToSchoolPolicy());   // registrada pero NO habilitada

        await Assert.ThrowsAsync<PosOdoo.Application.Exceptions.ValidationException>(() =>
            fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash("ESCOLAR20"), TestData.NewKey()));
    }
}
