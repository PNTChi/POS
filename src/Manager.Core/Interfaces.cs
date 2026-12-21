using System.Collections.Immutable;
using Cashier.Core;

namespace Manager.Core;

public interface ICatalogStore
{
    // Đọc danh sách món và cấu hình tùy chọn từ kho thực đơn.
    Task<ImmutableArray<MenuItem>> GetMenuAsync(CancellationToken token = default);
    // Lưu danh sách món và cấu hình tùy chọn vào kho thực đơn.
    Task SaveMenuAsync(ImmutableArray<MenuItem> menu, CancellationToken token = default);
    // Xóa món theo mã trong kho thực đơn.
    Task DeleteMenuItemAsync(string itemId, CancellationToken token = default);
    // Lấy danh sách danh mục dùng để phân loại món.
    Task<ImmutableArray<string>> GetCategoriesAsync(CancellationToken token = default);
    // Tạo một danh mục mới.
    Task CreateCategoryAsync(string category, CancellationToken token = default);
    // Đổi tên danh mục theo tên hiện tại và tên mới.
    Task RenameCategoryAsync(string oldName, string newName, CancellationToken token = default);
    // Xóa danh mục theo tên.
    Task DeleteCategoryAsync(string category, CancellationToken token = default);

    // Đọc danh sách khuyến mãi đã cấu hình.
    Task<ImmutableArray<Promotion>> GetPromotionsAsync(CancellationToken token = default);
    // Lưu danh sách cấu hình khuyến mãi.
    Task SavePromotionsAsync(ImmutableArray<Promotion> promotions, CancellationToken token = default);
    // Xóa khuyến mãi theo mã.
    Task DeletePromotionAsync(string promoCode, CancellationToken token = default);
}

public interface IAccountStore
{
    // Lấy danh sách tài khoản nhân viên từ kho tài khoản.
    Task<ImmutableArray<StaffAccount>> GetAccountsAsync(CancellationToken token = default);
    // Ghi thông tin tài khoản, vai trò và quyền được cấp vào kho.
    Task SaveAccountsAsync(ImmutableArray<StaffAccount> accounts, CancellationToken token = default);
}

public interface IShiftStore
{
    // Đọc danh sách ca làm việc từ kho ca.
    Task<ImmutableArray<ShiftRecord>> GetShiftsAsync(CancellationToken token = default);
    // Lấy ca đang mở nếu hệ thống có ca hoạt động.
    Task<ShiftRecord?> GetCurrentOpenShiftAsync(CancellationToken token = default);
    // Ghi trạng thái và số liệu mới của ca vào kho.
    Task SaveShiftAsync(ShiftRecord shift, CancellationToken token = default);
    // Lưu ca mới với mã ca riêng.
    Task CreateShiftAsync(ShiftRecord shift, CancellationToken token = default);
}

public interface ITransactionReader
{
    // Đọc tập hóa đơn dùng cho lịch sử, đối soát và báo cáo.
    Task<ImmutableArray<Receipt>> ReadAllReceiptsAsync(CancellationToken token = default);
}

