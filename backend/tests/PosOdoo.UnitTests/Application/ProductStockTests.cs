using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Gateways;
using PosOdoo.Application.UseCases.GetProductStock;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Consulta liviana de stock que el POS repite cada pocos segundos para reflejar cambios hechos en Odoo.</summary>
public class ProductStockTests
{
    class StockOutput : IGetProductStockOutputPort
    {
        public IReadOnlyList<ProductStockDto> Stock { get; private set; } = [];
        public Task Handle(IEnumerable<ProductStock> stock)
        {
            Stock = stock.Select(s => new ProductStockDto(s.Id, s.TracksStock, s.TracksStock ? s.QuantityAvailable : null)).ToList();
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Devuelve_el_stock_actual_de_Odoo_solo_de_los_productos_pedidos()
    {
        var gateway = new FakePosErpGateway();
        gateway.Products[0] = TestData.Cuaderno with { TracksStock = true, QuantityAvailable = 0m };
        var output = new StockOutput();

        await new GetProductStockInteractor(gateway, output).Handle([3, 3, 4]);

        Assert.Equal(2, output.Stock.Count);
        Assert.Equal(new ProductStockDto(3, true, 0m), output.Stock.Single(s => s.Id == 3));
        Assert.Equal(new ProductStockDto(4, false, null), output.Stock.Single(s => s.Id == 4));
    }

    [Fact]
    public async Task Rechaza_lista_vacia_demasiados_ids_o_ids_invalidos()
    {
        var interactor = new GetProductStockInteractor(new FakePosErpGateway(), new StockOutput());

        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(null));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle([]));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(Enumerable.Range(1, 101).ToList()));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle([3, 0]));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle([-1]));
    }
}
