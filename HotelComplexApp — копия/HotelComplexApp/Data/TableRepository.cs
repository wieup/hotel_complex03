using System.Data;
using HotelComplexApp.Models;
using HotelComplexApp.Services;
using Npgsql;
using NpgsqlTypes;

namespace HotelComplexApp.Data;


public static class TableRepository
{
 
    private static string Q(string ident) => "\"" + ident.Replace("\"", "\"\"") + "\"";

    // Проверка прав перед любой операцией (R - просмотр, C - добавление, U - изменение, D - удаление)
    private static void Require(TableDef def, char op)
    {
        if (!Permissions.TableOps(def.Table).Contains(op))
            throw new UnauthorizedAccessException(
                $"Недостаточно прав для этой операции над таблицей «{def.Title}».");
    }

    // Директор гостиницы работает только с данными своей гостиницы
    private static int? ScopedHotel()
    {
        var user = Session.Current;
        return user != null && user.Role == Permissions.DirectorHotel ? user.HotelId : null;
    }

    // Условие отбора строк своей гостиницы (null - таблица не привязана к гостинице)
    private static string? HotelScope(string table)
    {
        const string ByReservation =
            "EXISTS (SELECT 1 FROM reservation_room rr JOIN room x ON x.id_room = rr.id_room " +
            "WHERE rr.id_reservation = t.id_reservation AND x.id_hotel = @hotel)";

        return table switch
        {
            "hotel" or "room" or "hotel_services" or "staff" => "t.id_hotel = @hotel",
            "reservation_room" => "EXISTS (SELECT 1 FROM room x WHERE x.id_room = t.id_room AND x.id_hotel = @hotel)",
            "reservation" or "reservation_guest" or "contract_reservation" => ByReservation,
            "complaint" => "EXISTS (SELECT 1 FROM room x WHERE x.id_room = t.id_room AND x.id_hotel = @hotel)",
            "employment_record" => "EXISTS (SELECT 1 FROM staff s WHERE s.id_staff = t.id_staff AND s.id_hotel = @hotel)",
            _ => null
        };
    }

    
    private static string ReadExpr(ColumnDef c) => c.Type switch
    {
        ColType.Enum => $"t.{Q(c.Name)}::text",
        ColType.Date => $"t.{Q(c.Name)}::timestamp",
        _ => $"t.{Q(c.Name)}"
    };

  
    public static DataTable Load(TableDef def)
    {
        Require(def, 'R');
        var parts = new List<string>();

        for (int i = 0; i < def.Pk.Length; i++)
            parts.Add($"t.{Q(def.Pk[i])} AS {Q("__pk" + i)}");

        foreach (var c in def.Columns)
            parts.Add($"{ReadExpr(c)} AS {Q("__c_" + c.Name)}");

        foreach (var c in def.Columns)
        {
            string shown = c.Type == ColType.Lookup
                ? $"(SELECT {c.LookupDisplay} FROM {Q(c.LookupTable!)} l " +
                  $"WHERE l.{Q(c.LookupKey!)} = t.{Q(c.Name)})"
                : ReadExpr(c);
            parts.Add($"{shown} AS {Q(c.Title)}");
        }

        int? hotel = ScopedHotel();
        string? scope = hotel != null ? HotelScope(def.Table) : null;
        string where = scope != null ? $"WHERE {scope} " : "";

        string sql = $"SELECT {string.Join(", ", parts)} FROM {Q(def.Table)} t " +
                     $"{where}ORDER BY t.{Q(def.Pk[0])}";

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        if (scope != null) cmd.Parameters.AddWithValue("hotel", hotel!.Value);
        using var adapter = new NpgsqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    // Элементы выпадающего списка 
    public static List<LookupItem> LoadLookup(ColumnDef c)
    {
        var list = new List<LookupItem>();

        // Директор гостиницы выбирает только свою гостиницу и её номера
        int? hotel = ScopedHotel();
        bool scoped = hotel != null && (c.LookupTable == "hotel" || c.LookupTable == "room");
        string where = scoped ? "WHERE l.id_hotel = @hotel " : "";

        string sql = $"SELECT l.{Q(c.LookupKey!)}, {c.LookupDisplay} " +
                     $"FROM {Q(c.LookupTable!)} l {where}ORDER BY 2";

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        if (scoped) cmd.Parameters.AddWithValue("hotel", hotel!.Value);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new LookupItem(r.GetInt32(0), r.IsDBNull(1) ? "" : r.GetString(1)));
        return list;
    }

    public static void Insert(TableDef def, Dictionary<string, object?> values)
    {
        Require(def, 'C');
        var cols = def.Columns;
        string names = string.Join(", ", cols.Select(c => Q(c.Name)));
        string vals = string.Join(", ", cols.Select((c, i) => Placeholder(c, i)));

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand(
            $"INSERT INTO {Q(def.Table)} ({names}) VALUES ({vals})", conn);
        for (int i = 0; i < cols.Count; i++)
            cmd.Parameters.Add(MakeParam($"p{i}", cols[i], values[cols[i].Name]));
        cmd.ExecuteNonQuery();
    }

    public static void Update(TableDef def, object?[] oldPk, Dictionary<string, object?> values)
    {
        Require(def, 'U');
        var cols = def.Columns;
        string sets = string.Join(", ", cols.Select((c, i) => $"{Q(c.Name)} = {Placeholder(c, i)}"));
        string where = string.Join(" AND ", def.Pk.Select((k, i) => $"{Q(k)} = @k{i}"));

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand(
            $"UPDATE {Q(def.Table)} SET {sets} WHERE {where}", conn);
        for (int i = 0; i < cols.Count; i++)
            cmd.Parameters.Add(MakeParam($"p{i}", cols[i], values[cols[i].Name]));
        for (int i = 0; i < def.Pk.Length; i++)
            cmd.Parameters.Add(new NpgsqlParameter($"k{i}", oldPk[i] ?? DBNull.Value));
        cmd.ExecuteNonQuery();
    }

    public static void Delete(TableDef def, object?[] pk)
    {
        Require(def, 'D');
        string where = string.Join(" AND ", def.Pk.Select((k, i) => $"{Q(k)} = @k{i}"));

        using var conn = Db.Open();
        using var cmd = new NpgsqlCommand($"DELETE FROM {Q(def.Table)} WHERE {where}", conn);
        for (int i = 0; i < def.Pk.Length; i++)
            cmd.Parameters.Add(new NpgsqlParameter($"k{i}", pk[i] ?? DBNull.Value));
        cmd.ExecuteNonQuery();
    }

       private static string Placeholder(ColumnDef c, int i)
            => c.Type == ColType.Enum
            ? $"@p{i}::{c.EnumType}"
            : $"@p{i}";


    private static NpgsqlParameter MakeParam(string name, ColumnDef c, object? value)
    {
        var p = new NpgsqlParameter { ParameterName = name };
        p.NpgsqlDbType = c.Type switch
        {
            ColType.Int or ColType.Lookup => NpgsqlDbType.Integer,
            ColType.Decimal => NpgsqlDbType.Numeric,
            ColType.Date => NpgsqlDbType.Date,
            _ => NpgsqlDbType.Text
        };
        p.Value = value ?? DBNull.Value;
        return p;
    }
}