using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Gateways;
using PosOdoo.Application.UseCases.GetProductCategories;
using PosOdoo.Application.UseCases.SearchProducts;
using PosOdoo.Application.UseCases.SearchSales;
using PosOdoo.Domain.Products;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Filtros segmentados y búsqueda al tipear: validación de entradas y lo que llega al gateway.</summary>
public class FilterTests
{
    class ProductsOutput : ISearchProductsOutputPort
    {
        public IReadOnlyList<ProductDto> Products { get; private set; } = [];
        public Task Handle(IEnumerable<CatalogProduct> products)
        {
            Products = products.Select(p => new ProductDto(p.Id, p.Name, p.Code, p.Barcode, p.UnitPrice, p.TaxRatePercent, p.UnitPrice, null)).ToList();
            return Task.CompletedTask;
        }
    }

    class SalesOutput : ISearchSalesOutputPort
    {
        public PagedResultDto<SaleSummaryDto>? Result { get; private set; }
        public int Count { get; private set; }
        public Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount, bool totalIsCapped = false)
        {
            Count = totalCount;
            return Task.CompletedTask;
        }
    }

    class CategoriesOutput : IGetProductCategoriesOutputPort
    {
        public IReadOnlyList<ProductCategoryDto> Categories { get; private set; } = [];
        public Task Handle(IEnumerable<PosCategoryInfo> categories)
        {
            Categories = categories.Select(c => new ProductCategoryDto(c.Id, c.Name)).ToList();
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Catalogo_envia_texto_y_categoria_al_gateway()
    {
        var gateway = new FakePosErpGateway();
        await new SearchProductsInteractor(gateway, new ProductsOutput()).Handle("  cuad ", categoryId: 2);

        Assert.Equal(new ProductQuery("cuad", 2), gateway.LastProductQuery);
    }

    [Fact]
    public async Task Catalogo_rechaza_categoria_invalida_y_texto_largo()
    {
        var interactor = new SearchProductsInteractor(new FakePosErpGateway(), new ProductsOutput());

        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(null, categoryId: 0));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(new string('a', 61)));
    }

    [Fact]
    public async Task Categorias_del_POS_salen_de_Odoo()
    {
        var output = new CategoriesOutput();
        await new GetProductCategoriesInteractor(new FakePosErpGateway(), output).Handle();

        Assert.Equal(["Cuadernos", "Escritura"], output.Categories.Select(c => c.Name));
    }

    [Fact]
    public async Task Historial_combina_estado_periodo_y_texto()
    {
        var gateway = new FakePosErpGateway();
        var from = new DateTime(2026, 11, 23, 5, 0, 0, DateTimeKind.Utc);

        await new SearchSalesInteractor(gateway, FakeCurrentUser.Manager(), new SalesOutput())
            .Handle(new SalesSearchDto(1, 10, CashierId: 7, State: "PAID", From: from,
                Number: " CM/001 ", Customer: "María López", Identification: "1710034065"));

        Assert.Equal(new SalesQuery(7, "paid", from, "CM/001", "María López", "1710034065"), gateway.LastSalesQuery);
    }

    [Fact]
    public async Task Historial_rechaza_estado_desconocido_y_texto_largo()
    {
        var interactor = new SearchSalesInteractor(new FakePosErpGateway(), FakeCurrentUser.Manager(), new SalesOutput());

        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(new SalesSearchDto(State: "borrado")));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(new SalesSearchDto(Customer: new string('x', 61))));
        await Assert.ThrowsAsync<ValidationException>(() => interactor.Handle(new SalesSearchDto(Number: new string('1', 31))));
    }

    [Fact]
    public async Task Historial_rechaza_caracteres_no_permitidos_en_cada_filtro()
    {
        var interactor = new SearchSalesInteractor(new FakePosErpGateway(), FakeCurrentUser.Manager(), new SalesOutput());

        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            interactor.Handle(new SalesSearchDto(Number: "CM<001>", Customer: "Ana;drop", Identification: "17-100")));

        Assert.Equal(["number", "customer", "identification"], error.Errors.Select(e => e.PropertyName));
        Assert.All(error.Errors, e => Assert.Contains("solo admite", e.Message));
    }

    [Fact]
    public async Task Cajero_con_filtros_sigue_viendo_solo_sus_ventas()
    {
        var gateway = new FakePosErpGateway();
        await new SearchSalesInteractor(gateway, FakeCurrentUser.Cashier(7), new SalesOutput())
            .Handle(new SalesSearchDto(CashierId: 9, State: "cancel"));

        Assert.Equal(7, gateway.LastSalesQuery!.CashierUserId);
        Assert.Equal("cancel", gateway.LastSalesQuery.State);
    }
}
