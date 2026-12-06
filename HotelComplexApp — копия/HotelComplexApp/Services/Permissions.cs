using HotelComplexApp.Data;

namespace HotelComplexApp.Services;

// Роли и права доступа. Сами права хранятся в БД (таблицы menu и user_rights)
// и загружаются при входе пользователя.
public static class Permissions
{
    public const string DirectorComplex = "director_complex";
    public const string DirectorHotel = "director_hotel";
    public const string Commandant = "commandant";
    public const string BookingManager = "booking_manager";
    public const string Administrator = "administrator";

    public static string RoleTitle(string role) => role switch
    {
        DirectorComplex => "Директор комплекса",
        DirectorHotel => "Директор гостиницы",
        Commandant => "Комендант гостиницы",
        BookingManager => "Менеджер по бронированию",
        Administrator => "Администратор",
        _ => role
    };

    private static Dictionary<string, string> _tableOps = new();

    // Вызывается после загрузки меню текущего пользователя
    public static void Init(IEnumerable<MenuItemInfo> items)
    {
        _tableOps = items
            .Where(m => m.FuncName == "OpenTable" && !string.IsNullOrEmpty(m.FuncParam))
            .GroupBy(m => m.FuncParam!)
            .ToDictionary(g => g.Key, g => string.Concat(g.SelectMany(m => m.TableOps).Distinct()));
    }

    // Что можно делать с таблицей: R - просмотр, C - добавление, U - изменение, D - удаление
    public static string TableOps(string table)
        => _tableOps.TryGetValue(table, out var ops) ? ops : "";
}
