using System.Collections.Immutable;
using Cashier.Core;
using Cashier.Infrastructure;
using Cashier.MongoIntegration;
using Manager.Core;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Manager.Infrastructure;

public sealed class MongoTransactionReader : ITransactionReader
{
    private readonly IMongoCollection<BsonDocument> _orders;
    private readonly IGroupOrderMapper _mapper;

    // Khởi tạo bộ đọc giao dịch từ MongoDB dùng cho quản lý.
    public MongoTransactionReader(IMongoDatabase database, IGroupOrderMapper mapper)
    {
        _orders = database.GetCollection<BsonDocument>("orders");
        _mapper = mapper;
    }

    // Đọc tập hóa đơn dùng cho lịch sử, đối soát và báo cáo.
    public async Task<ImmutableArray<Receipt>> ReadAllReceiptsAsync(CancellationToken token = default)
    {
        var documents = await _orders.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync(token);
        return documents.Select(_mapper.FromDocument)
            .Where(receipt =>
            {
                CartRules.ValidateReceipt(receipt);
                return true;
            })
            .OrderByDescending(receipt => receipt.PaidAt)
            .ToImmutableArray();
    }
}

// Khởi tạo bộ đọc kết hợp hóa đơn MongoDB và hóa đơn JSON cũ.
public sealed class CombinedTransactionReader(
    ITransactionReader mongoReader,
    ITransactionReader legacyJsonReader) : ITransactionReader
{
    // Gộp hóa đơn từ MongoDB và kho JSON cũ, rồi loại giao dịch trùng.
    public async Task<ImmutableArray<Receipt>> ReadAllReceiptsAsync(CancellationToken token = default)
    {
        var mongoReceipts = await mongoReader.ReadAllReceiptsAsync(token);
        var legacyReceipts = await legacyJsonReader.ReadAllReceiptsAsync(token);
        return mongoReceipts.Concat(legacyReceipts)
            .GroupBy(receipt => receipt.OrderId)
            .Select(group => group.First())
            .OrderByDescending(receipt => receipt.PaidAt)
            .ToImmutableArray();
    }
}

// Khởi tạo nguồn để quầy lấy thực đơn, khuyến mãi và phiên từ phân hệ quản lý.
public sealed class ManagerCashierDataSource(
    ManagerController manager,
    ICashierSessionProvider sessions) : ICashierDataSource
{
    // Lấy thực đơn, khuyến mãi và phiên hiện tại để đưa sang quầy.
    public async Task<SalesData> ReadAsync(CancellationToken token = default) => new(
        await manager.GetMenuAsync(token),
        await manager.GetPromotionsAsync(token),
        await sessions.GetCurrentAsync(token));
}
