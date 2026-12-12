using Pakt.Engine;

namespace Pakt.Planning.Tests;

public class OrderHistoryReaderTests
{
    [Fact]
    public void Csv_rows_with_the_same_order_id_form_one_order_in_first_seen_order()
    {
        const string csv = """
            order_id,product,length_mm,width_mm,height_mm,weight_g,quantity
            1001,Mug,120,90,100,350,2
            1002,Book,240,170,30,500,1
            1001,Candle,80,80,100,200,1
            """;

        var orders = OrderHistoryReader.Parse(csv);

        Assert.Equal(["1001", "1002"], orders.Select(o => o.OrderId));
        Assert.Equal(["Mug", "Candle"], orders[0].Items.Select(i => i.Id));
        Assert.Equal(new Item("Mug", "Mug", new Size(120, 90, 100), 350, 2), orders[0].Items[0]);
        Assert.Equal(3, orders[0].UnitCount);
    }

    [Fact]
    public void Csv_reads_semicolons_quotes_upright_flags_and_any_column_order()
    {
        const string csv = "﻿WEIGHT_G;product;order_id;length_mm;width_mm;height_mm;keep_upright\r\n" +
            "900;\"Vase; tall\";A-1;100;100;300;true\r\n" +
            "\r\n" +
            "150;\"Say \"\"hi\"\" card\";A-1;150;100;5;\r\n";

        var orders = OrderHistoryReader.Parse(csv);

        var order = Assert.Single(orders);
        Assert.Equal("Vase; tall", order.Items[0].Name);
        Assert.Equal(Orientation.KeepUpright, order.Items[0].Orientation);
        Assert.Equal("Say \"hi\" card", order.Items[1].Name);
        Assert.Equal(Orientation.Any, order.Items[1].Orientation);
        Assert.Equal(1, order.Items[1].Quantity);
    }

    [Fact]
    public void Repeated_product_in_one_order_gets_a_distinct_item_id()
    {
        const string csv = """
            order_id,product,length_mm,width_mm,height_mm,weight_g
            7,Mug,120,90,100,350
            7,Mug,120,90,100,350
            """;

        var order = Assert.Single(OrderHistoryReader.Parse(csv));

        Assert.Equal(["Mug", "Mug (2)"], order.Items.Select(i => i.Id));
    }

    [Fact]
    public void Json_accepts_flat_rows_and_grouped_orders()
    {
        const string flat = """
            [ { "order_id": "1", "product": "Mug", "length_mm": 120, "width_mm": 90, "height_mm": 100, "weight_g": 350, "quantity": 2 } ]
            """;
        const string grouped = """
            [ { "order_id": 1, "items": [ { "product": "Mug", "length_mm": "120", "width_mm": 90, "height_mm": 100, "weight_g": 350, "quantity": 2 } ] } ]
            """;

        var a = Assert.Single(OrderHistoryReader.Parse(flat));
        var b = Assert.Single(OrderHistoryReader.Parse(grouped));

        Assert.Equal(a.OrderId, b.OrderId);
        Assert.Equal(a.Items, b.Items);
    }

    [Theory]
    [InlineData("order_id,product,length_mm,width_mm,height_mm\n1,a,1,1,1", "missing: weight_g")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g\n1,a,12.5,1,1,1", "line 2: length_mm is \"12.5\" but must be a whole number (millimetres; multiply centimetres by 10)")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g\n1,a,1,1,1,0", "line 2: weight_g is 0 but must be greater than 0 (grams per unit; multiply kilograms by 1000)")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g\n,a,1,1,1,1", "line 2: order_id is empty")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g\n1,\"a,1,1,1,1", "line 2: a quoted field is not closed")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g,keep_upright\n1,a,1,1,1,1,maybe", "keep_upright is \"maybe\"")]
    [InlineData("order_id,product,length_mm,width_mm,height_mm,weight_g\n", "no rows")]
    [InlineData("   ", "empty")]
    [InlineData("[{\"order_id\": 1}]", "element [0]: product is empty")]
    [InlineData("{\"orders\": []}", "must be an array")]
    [InlineData("[1,", "not valid JSON")]
    public void Errors_say_where_and_how_to_fix(string text, string expected)
    {
        var ex = Assert.Throws<OrderHistoryFormatException>(() => OrderHistoryReader.Parse(text));

        Assert.Contains(expected, ex.Message, StringComparison.Ordinal);
    }
}
