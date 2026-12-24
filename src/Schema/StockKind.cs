namespace RealismCommonLib.Schema
{
    // The values are what the server sends as RealismStockKind, so never renumber them.
    public enum StockKind
    {
        None,
        Stock,
        BufferStock,
        StockAdapter,
        Buffer,
        BufferAdapter,
        VanillaStock
    }

    public static class StockKinds
    {
        // The vanilla "Stock" item class
        public const string VanillaStockClassId = "55818a594bdc2db9688b456a";

        public static StockKind FromModType(string? modType) => modType switch
        {
            "StockR" or "StockF" or "StockN" or "Stock" => StockKind.Stock,
            "buffer_stock" => StockKind.BufferStock,
            "stock_adapter" => StockKind.StockAdapter,
            "buffer" => StockKind.Buffer,
            "buffer_adapter" => StockKind.BufferAdapter,
            _ => StockKind.None,
        };

        public static bool IsShoulderStock(this StockKind kind) =>
            kind is StockKind.Stock or StockKind.BufferStock or StockKind.VanillaStock;
    }
}
