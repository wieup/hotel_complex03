using Npgsql;

namespace HotelComplexApp.Data;

// Пункт меню вместе с правами текущего пользователя (таблицы menu и user_rights)
public record MenuItemInfo(
    int Id,
    int? ParentId,
    string Name,
    string? DllName,
    string? FuncName,
    string? FuncParam,
    int SortOrder,
    bool CanRead,
    bool CanWrite,
    bool CanEdit,
    bool CanDelete)
{
    // Пункт с именем «-» рисуется как разделитель
    public bool IsSeparator => Name == "-";

    // Операции над таблицей в прежнем формате: R - просмотр, C - добавление, U - изменение, D - удаление
    public string TableOps => CanRead
        ? "R" + (CanWrite ? "C" : "") + (CanEdit ? "U" : "") + (CanDelete ? "D" : "")
        : "";
}

public static class MenuRepository
{
    public static List<MenuItemInfo> LoadForUser(int userId)
    {
        var items = new List<MenuItemInfo>();

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand(
            @"SELECT m.id_menu, m.id_parent, m.name, m.dll_name, m.func_name, m.func_param, m.sort_order,
                     COALESCE(r.r, false), COALESCE(r.w, false), COALESCE(r.e, false), COALESCE(r.d, false)
              FROM menu m
              LEFT JOIN user_rights r ON r.id_menu = m.id_menu AND r.id_user = @user
              ORDER BY m.sort_order, m.id_menu", conn);
        cmd.Parameters.AddWithValue("user", userId);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new MenuItemInfo(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetInt32(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt32(6),
                reader.GetBoolean(7),
                reader.GetBoolean(8),
                reader.GetBoolean(9),
                reader.GetBoolean(10)));
        }

        return items;
    }
}
