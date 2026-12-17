using TireCo.Core.Entities;
using TireCo.Core.Enums;
using TireCo.Core.Exceptions;

namespace TireCo.Tests;

public class ProductTests
{
    [Theory]
    [InlineData(0, 5, StockStatus.OutOfStock)]
    [InlineData(0, 0, StockStatus.OutOfStock)]
    [InlineData(4, 5, StockStatus.LowStock)]
    [InlineData(5, 5, StockStatus.InStock)]
    [InlineData(1, 0, StockStatus.InStock)]
    public void GetStockStatus_edge_cases(int quantity, int minimum, StockStatus expected) =>
        Assert.Equal(expected, new Product { QuantityOnHand = quantity, MinimumStockLevel = minimum }.GetStockStatus());

    [Fact]
    public void ApplyMovement_adds_signed_quantity()
    {
        var product = new Product { QuantityOnHand = 10 };
        product.ApplyMovement(new StockMovement { Quantity = -4 });
        Assert.Equal(6, product.QuantityOnHand);
    }

    [Fact]
    public void ApplyMovement_refuses_negative_result_and_keeps_quantity()
    {
        var product = new Product { QuantityOnHand = 3 };
        Assert.Throws<BusinessRuleException>(() => product.ApplyMovement(new StockMovement { Quantity = -4 }));
        Assert.Equal(3, product.QuantityOnHand);
    }
}
